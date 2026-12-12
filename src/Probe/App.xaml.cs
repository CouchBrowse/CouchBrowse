using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CouchBrowse.Core;
using Microsoft.Web.WebView2.Core;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Gaming.Input;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using WebView2 = Microsoft.UI.Xaml.Controls.WebView2;

namespace CouchBrowse.Probe
{
    sealed partial class App : Application
    {
        const string Root = "https://stream.example/";
        const string Home = Root + "index.html";
        const string Child = Root + "child.html";
        readonly Tabs tabs = new Tabs(2);
        readonly Controller input = new Controller();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Dictionary<int, WebView2> views = new Dictionary<int, WebView2>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        readonly Grid panel = new Grid();
        readonly TextBlock report = new TextBlock { FontSize = 18, TextWrapping = TextWrapping.Wrap };
        Gamepad pad;
        string runtime;
        int blocked, filtered, downloads, fullscreenChanges, shortcuts;
        bool opening, cancelOpening, active;

        public App()
        {
            InitializeComponent();
            timer.Tick += Poll;
            Suspending += (s, e) => input.Reset();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            var window = Window.Current;
            if (window.Content != null) { window.Activate(); return; }
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(panel, 1);
            layout.Children.Add(report);
            layout.Children.Add(panel);
            window.Content = layout;
            window.Activated += (s, e) =>
            {
                input.Reset();
                active = e.WindowActivationState != CoreWindowActivationState.Deactivated;
                if (!active)
                {
                    cancelOpening = true;
                    timer.Stop();
                }
                else if (views.ContainsKey(Tabs.Stream)) timer.Start();
            };
            report.Text = "This probe uses Microsoft Edge WebView2, which collects required diagnostic data. " +
                "Microsoft Defender SmartScreen collects and sends user information to Microsoft. " +
                "See privacy.microsoft.com/privacystatement and the SmartScreen section in User data and privacy in Microsoft Edge.";
            var start = new Button { Content = "Start local tests", HorizontalAlignment = HorizontalAlignment.Center };
            start.Click += (s, e) =>
            {
                start.IsEnabled = false;
                panel.Children.Remove(start);
                StartProbe();
            };
            panel.Children.Add(start);
            window.Activate();
            start.Focus(FocusState.Programmatic);
        }

        async void StartProbe()
        {
            Status("Initializing");
            try
            {
                var view = await CreateView(true);
                views.Add(Tabs.Stream, view);
                tabs.Protect(new Uri(Home));
                view.CoreWebView2.Navigate(Home);
                Show();
                if (active) timer.Start();
            }
            catch (Exception ex) { Status($"Initialization failed 0x{ex.HResult:X8}"); }
        }

        void Status(string label)
        {
            report.Text = $"WebView2 {runtime} | {MemoryManager.AppMemoryUsage >> 20}/{MemoryManager.AppMemoryUsageLimit >> 20} MiB | " +
                $"Tab {tabs.Active} | Blocked {blocked} | Filters {filtered} | Downloads stopped {downloads} | Fullscreen events {fullscreenChanges} | Shortcuts {shortcuts} | {label}";
        }

        async Task<WebView2> CreateView(bool stream)
        {
            var view = new WebView2();
            panel.Children.Add(view);
            try
            {
                await view.EnsureCoreWebView2Async();
                var web = view.CoreWebView2;
                runtime = web.Environment.BrowserVersionString;
                var settings = web.Settings;
                settings.AreHostObjectsAllowed = false;
                settings.IsWebMessageEnabled = false;
                settings.AreDevToolsEnabled = false;
                settings.AreDefaultContextMenusEnabled = false;
                settings.AreBrowserAcceleratorKeysEnabled = false;
                settings.IsPasswordAutosaveEnabled = false;
                settings.IsGeneralAutofillEnabled = false;
                web.PermissionRequested += (s, e) => e.State = CoreWebView2PermissionState.Deny;
                web.LaunchingExternalUriScheme += (s, e) => e.Cancel = true;
                web.DownloadStarting += (s, e) =>
                {
                    e.Cancel = true;
                    e.Handled = true;
                    downloads++;
                    Status("Download cancelled");
                };
                web.NavigationStarting += (s, e) =>
                {
                    if (stream ? e.Uri == Home || e.Uri == Root + "detour.html" : e.Uri == Child) return;
                    e.Cancel = true;
                    blocked++;
                    Status("Navigation cancelled");
                };
                web.NavigationCompleted += (s, e) =>
                {
                    if (stream && e.IsSuccess) tabs.Committed(Tabs.Stream, new Uri(s.Source));
                    Status(e.IsSuccess ? "Loaded" : e.WebErrorStatus.ToString());
                };
                web.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    if (stream && e.Uri == Child && e.IsUserInitiated && !opening && tabs.Count == 1)
                    {
                        opening = true;
                        cancelOpening = false;
                        var queued = panel.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, OpenChild);
                    }
                    else { blocked++; Status("Popup cancelled"); }
                };
                web.ContainsFullScreenElementChanged += (s, e) =>
                {
                    fullscreenChanges++;
                    LayoutFullscreen();
                    Status("Fullscreen changed");
                };
                web.ProcessFailed += (s, e) => Status("Web process failure");
                web.AddWebResourceRequestedFilter("https://filter.invalid/*", CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
                web.WebResourceRequested += (s, e) =>
                {
                    e.Response = s.Environment.CreateWebResourceResponse(null, 403, "Blocked",
                        "Access-Control-Allow-Origin: https://stream.example\r\n");
                    filtered++;
                    Status("Synthetic request blocked");
                };
                var path = Path.Combine(Package.Current.InstalledLocation.Path, "fixtures");
                foreach (string host in new[] { "stream.example", "frame.example" })
                    web.SetVirtualHostNameToFolderMapping(host, path, CoreWebView2HostResourceAccessKind.DenyCors);
                return view;
            }
            catch
            {
                panel.Children.Remove(view);
                view.Close();
                throw;
            }
        }

        async void OpenChild()
        {
            try
            {
                if (cancelOpening) return;
                var child = await CreateView(false);
                // A return command may have arrived while the second runtime was starting.
                if (cancelOpening || views[Tabs.Stream].CoreWebView2.Source != Home)
                {
                    panel.Children.Remove(child);
                    child.Close();
                    Show();
                    return;
                }
                int id = tabs.Open(Tabs.Stream, false).Value;
                views.Add(id, child);
                try
                {
                    child.CoreWebView2.Navigate(Child);
                    Show();
                }
                catch
                {
                    tabs.Close(id);
                    Show();
                    throw;
                }
            }
            catch (Exception ex) { Status($"Child failed 0x{ex.HResult:X8}"); }
            finally { opening = false; }
        }

        void LayoutFullscreen()
        {
            if (!views.ContainsKey(tabs.Active)) return;
            report.Visibility = views[tabs.Active].CoreWebView2.ContainsFullScreenElement
                ? Visibility.Collapsed : Visibility.Visible;
        }

        void Show()
        {
            foreach (var pair in views.ToArray())
            {
                if (!tabs.Contains(pair.Key))
                {
                    views.Remove(pair.Key);
                    panel.Children.Remove(pair.Value);
                    pair.Value.Close();
                }
                else pair.Value.Visibility = pair.Key == tabs.Active ? Visibility.Visible : Visibility.Collapsed;
            }
            LayoutFullscreen();
            Status(views[tabs.Active].Focus(FocusState.Programmatic) ? "Focus requested" : "Focus failed");
        }

        async void Poll(object sender, object args)
        {
            try
            {
                var current = Gamepad.Gamepads.FirstOrDefault();
                if (current != pad) { pad = current; input.Reset(); }
                if (pad == null) return;
                var raw = pad.GetCurrentReading().Buttons;
                Buttons down = Buttons.None;
                if ((raw & GamepadButtons.Y) != 0) down |= Buttons.Y;
                if ((raw & GamepadButtons.X) != 0) down |= Buttons.X;
                if ((raw & GamepadButtons.LeftShoulder) != 0) down |= Buttons.LB;
                if ((raw & GamepadButtons.RightShoulder) != 0) down |= Buttons.RB;
                var command = input.Read(down, clock.ElapsedMilliseconds, tabs.Active);
                if (command == Command.None) return;
                shortcuts++;
                Status(command.ToString());
                switch (command)
                {
                    case Command.Return:
                    case Command.ReturnAll:
                        cancelOpening = true;
                        var restore = tabs.Return(command == Command.ReturnAll);
                        Show();
                        if (restore != null) views[Tabs.Stream].CoreWebView2.Navigate(restore.AbsoluteUri);
                        break;
                    case Command.Next:
                    case Command.Previous:
                        tabs.Cycle(command == Command.Next);
                        Show();
                        break;
                    case Command.TogglePlayback:
                        var web = views[tabs.Active].CoreWebView2;
                        if (web.Source == Home)
                            await web.ExecuteScriptAsync("document.getElementById('toggle')?.click()");
                        break;
                }
            }
            catch (Exception ex) { input.Reset(); Status($"Input failed 0x{ex.HResult:X8}"); }
        }
    }
}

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
        readonly ProbeSession session = new ProbeSession();
        Tabs tabs => session.Tabs;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Dictionary<int, WebView2> views = new Dictionary<int, WebView2>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        readonly Grid panel = new Grid();
        readonly TextBlock report = new TextBlock { FontSize = 18, TextWrapping = TextWrapping.Wrap };
        Gamepad pad;
        readonly Button start = new Button { Content = "Start local tests", HorizontalAlignment = HorizontalAlignment.Center };
        string runtime = "unknown";
        string stage;
        bool suspended, windowActive;
        bool Active => windowActive && !suspended;
        Command lastShortcut;
        int blocked, filtered, downloads, fullscreenChanges, shortcuts;

        public App()
        {
            InitializeComponent();
            timer.Tick += Poll;
            Suspending += (s, e) => { suspended = true; UpdateActivation(); };
            Resuming += (s, e) => { suspended = false; UpdateActivation(); };
        }

        void UpdateActivation()
        {
            session.Activate(Active);
            if (!Active) timer.Stop();
            else if (views.ContainsKey(Tabs.Stream)) timer.Start();
        }

        void CheckMemory()
        {
            var level = MemoryManager.AppMemoryUsageLevel;
            if (session.SetPressure(level == AppMemoryUsageLevel.High || level == AppMemoryUsageLevel.OverLimit))
            {
                Show();
                Status("Secondary closed for memory pressure");
            }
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
                windowActive = e.WindowActivationState != CoreWindowActivationState.Deactivated;
                UpdateActivation();
            };
            var dispatcher = panel.Dispatcher;
            MemoryManager.AppMemoryUsageIncreased += (s, e) =>
            {
                var queued = dispatcher.RunAsync(CoreDispatcherPriority.High, CheckMemory);
            };
            report.Text = "This probe uses Microsoft Edge WebView2, which collects required diagnostic data. " +
                "Microsoft Defender SmartScreen collects and sends user information to Microsoft. " +
                "See privacy.microsoft.com/privacystatement and the SmartScreen section in User data and privacy in Microsoft Edge.";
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
                stage = "initial navigation";
                view.CoreWebView2.Navigate(ProbeSession.Home);
                Show();
                if (Active) timer.Start();
            }
            catch (Exception ex)
            {
                timer.Stop();
                if (views.TryGetValue(Tabs.Stream, out var failed))
                {
                    views.Remove(Tabs.Stream);
                    panel.Children.Remove(failed);
                    failed.Close();
                }
                report.Visibility = Visibility.Visible;
                Status($"Initialization failed at {stage} 0x{ex.HResult:X8}");
                start.Content = "Retry local tests";
                start.IsEnabled = true;
                panel.Children.Add(start);
                start.Focus(FocusState.Programmatic);
            }
        }

        void Status(string label)
        {
            report.Text = $"WebView2 {runtime} | {MemoryManager.AppMemoryUsage >> 20}/{MemoryManager.AppMemoryUsageLimit >> 20} MiB | " +
                $"Tab {tabs.Active} | Blocked {blocked} | Filters {filtered} | Downloads stopped {downloads} | Fullscreen events {fullscreenChanges} | Shortcuts {shortcuts} ({lastShortcut}) | {label}";
        }

        async Task<WebView2> CreateView(bool stream)
        {
            stage = "control creation";
            var view = new WebView2();
            panel.Children.Add(view);
            try
            {
                stage = "runtime startup";
                await view.EnsureCoreWebView2Async();
                var web = view.CoreWebView2;
                stage = "runtime version";
                runtime = web.Environment.BrowserVersionString;
                if (string.IsNullOrWhiteSpace(runtime)) throw new InvalidOperationException();
                stage = "security settings";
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
                stage = "download guards";
                web.SaveAsUIShowing += (s, e) =>
                {
                    e.Cancel = true;
                    e.SuppressDefaultDialog = true;
                    downloads++;
                    Status("Save As cancelled");
                };
                web.DownloadStarting += (s, e) =>
                {
                    e.Cancel = true;
                    e.Handled = true;
                    downloads++;
                    Status("Download cancelled");
                };
                stage = "navigation guards";
                web.FrameNavigationStarting += (s, e) =>
                {
                    if (stream && ProbeSession.AllowFrame(e.Uri)) return;
                    e.Cancel = true;
                    blocked++;
                    Status("Frame cancelled");
                };
                web.NavigationStarting += (s, e) =>
                {
                    if (ProbeSession.AllowNavigation(stream, e.Uri))
                    {
                        if (stream) session.Starting(e.Uri, e.NavigationId);
                        return;
                    }
                    e.Cancel = true;
                    blocked++;
                    Status("Navigation cancelled");
                };
                web.SourceChanged += (s, e) =>
                {
                    if (stream && Uri.TryCreate(s.Source, UriKind.Absolute, out var address))
                        tabs.Committed(Tabs.Stream, address);
                };
                web.NavigationCompleted += (s, e) =>
                {
                    if (stream) session.Completed(e.NavigationId);
                    Status(e.IsSuccess ? "Loaded" : e.WebErrorStatus.ToString());
                };
                web.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    if (stream && tabs.Count == 1) CheckMemory();
                    if (stream && session.BeginChild(s.Source, e.Uri, e.IsUserInitiated))
                    {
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
                stage = "request filter";
                web.AddWebResourceRequestedFilter("https://filter.invalid/*", CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
                web.WebResourceRequested += (s, e) =>
                {
                    e.Response = s.Environment.CreateWebResourceResponse(null, 403, "Blocked",
                        "Access-Control-Allow-Origin: https://stream.example\r\n");
                    filtered++;
                    Status("Synthetic request blocked");
                };
                stage = "fixture mapping";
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
                CheckMemory();
                if (!session.CanAllocate) return;
                var child = await CreateView(false);
                int? allocated = null;
                try
                {
                    CheckMemory();
                    allocated = session.AttachChild(views[Tabs.Stream].CoreWebView2.Source);
                    if (!allocated.HasValue) return;
                }
                finally
                {
                    if (!allocated.HasValue)
                    {
                        panel.Children.Remove(child);
                        child.Close();
                        Show();
                    }
                }
                int id = allocated.Value;
                views.Add(id, child);
                try
                {
                    stage = "child navigation";
                    child.CoreWebView2.Navigate(ProbeSession.Child);
                    Show();
                }
                catch
                {
                    tabs.Close(id);
                    Show();
                    throw;
                }
            }
            catch (Exception ex) { Status($"Child failed at {stage} 0x{ex.HResult:X8}"); }
            finally { session.EndChildRequest(); }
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
                if (current != pad) { pad = current; session.ResetInput(); }
                if (pad == null || !Active) return;
                var raw = pad.GetCurrentReading().Buttons;
                Buttons down = Buttons.None;
                if ((raw & GamepadButtons.Y) != 0) down |= Buttons.Y;
                if ((raw & GamepadButtons.X) != 0) down |= Buttons.X;
                if ((raw & GamepadButtons.LeftShoulder) != 0) down |= Buttons.LB;
                if ((raw & GamepadButtons.RightShoulder) != 0) down |= Buttons.RB;
                var command = session.Read(down, clock.ElapsedMilliseconds);
                if (command == Command.None) return;
                lastShortcut = command;
                shortcuts++;
                Status(command.ToString());
                switch (command)
                {
                    case Command.Return:
                    case Command.ReturnAll:
                        var restore = session.Recover(command == Command.ReturnAll);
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
                        if (web.Source == ProbeSession.Home)
                            await web.ExecuteScriptAsync("document.getElementById('toggle')?.click()");
                        break;
                }
            }
            catch (Exception ex) { session.ResetInput(); Status($"Input failed 0x{ex.HResult:X8}"); }
        }
    }
}

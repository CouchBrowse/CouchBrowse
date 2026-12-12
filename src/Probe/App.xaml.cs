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
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Automation.Peers;
using Windows.Foundation;
using WebView2 = Microsoft.UI.Xaml.Controls.WebView2;

namespace CouchBrowse.Probe
{
    sealed partial class App : Application
    {
        readonly PlaybackRun run = new PlaybackRun();
        ProbeSession session = new ProbeSession();
        Tabs tabs => session.Tabs;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Dictionary<int, WebView2> views = new Dictionary<int, WebView2>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        readonly Grid panel = new Grid();
        readonly StackPanel chrome = new StackPanel { Spacing = 8, Margin = new Thickness(48, 16, 48, 24) };
        readonly TextBlock report = new TextBlock { FontSize = 16, TextWrapping = TextWrapping.Wrap };
        readonly TextBlock outcome = new TextBlock { FontSize = 20, TextWrapping = TextWrapping.Wrap };
        readonly StackPanel actions = new StackPanel { Spacing = 8 };
        readonly Button start = MakeButton("Start playback test");
        readonly Button play = MakeButton("Play / pause (X)");
        readonly Button expand = MakeButton("Fullscreen");
        readonly Button exit = MakeButton("Exit fullscreen (B)");
        readonly Button notice = MakeButton("Privacy and source");
        readonly Button closeNotice = MakeButton("Close notice (B)");
        ScrollViewer notices;
        Grid layout;
        Gamepad pad;
        string runtime = "unknown";
        string startupStage;
        bool suspended, windowActive, immersive, childPending;
        bool Active => windowActive && !suspended;
        int? runId;
        Command lastShortcut;
        int blocked, filtered, downloads, fullscreenChanges, shortcuts;
        bool noticeOpen;
        bool Ready => run.State == PlaybackState.Ready;

        public App()
        {
            InitializeComponent();
            timer.Tick += Poll;
            Suspending += (s, e) => { suspended = true; UpdateActivation(); };
            Resuming += (s, e) => { suspended = false; UpdateActivation(); };
        }

        static Button MakeButton(string label)
        {
            return new Button
            {
                Content = label, FontSize = 19, MinHeight = 46, UseSystemFocusVisuals = true,
                FocusVisualPrimaryThickness = new Thickness(4),
                FocusVisualSecondaryThickness = new Thickness(2)
            };
        }

        void UpdateActivation()
        {
            session.Activate(Active);
            if (!Active) timer.Stop();
            else timer.Start();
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
            layout = new Grid { Background = new Windows.UI.Xaml.Media.SolidColorBrush(
                Windows.UI.Color.FromArgb(255, 11, 21, 34)) };
            layout.RequestedTheme = ElementTheme.Dark;
            layout.RowDefinitions.Add(new RowDefinition());
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.Margin = new Thickness(48, 24, 48, 0);
            layout.Children.Add(panel);

            var title = new TextBlock { Text = "CouchBrowse", FontSize = 32 };
            AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level1);
            chrome.Children.Add(title);
            chrome.Children.Add(outcome);
            chrome.Children.Add(actions);
            chrome.Children.Add(report);
            Grid.SetRow(chrome, 1);
            layout.Children.Add(chrome);

            start.Click += async (s, e) => await StartPlayback();
            play.Click += async (s, e) => await TogglePlayback();
            expand.Click += (s, e) => Fullscreen(true);
            exit.Click += (s, e) => Fullscreen(false);
            exit.HorizontalAlignment = HorizontalAlignment.Right;
            exit.VerticalAlignment = VerticalAlignment.Bottom;
            exit.Margin = new Thickness(32);
            exit.Visibility = Visibility.Collapsed;
            layout.Children.Add(exit);

            notice.Click += (s, e) => OpenNotices(true);
            closeNotice.Click += (s, e) => OpenNotices(false);
            var intro = Row(start, notice);
            chrome.Children.Insert(2, intro);
            var child = MakeButton("Open secondary");
            child.Click += (s, e) => RequestChild();
            var popups = MakeButton("Block pop-ups");
            popups.Click += async (s, e) => await Script("window.couchBrowse.popups()", "Pop-up requests issued");
            var detour = MakeButton("Try a detour");
            detour.Click += (s, e) => Navigate(ProbeSession.Detour);
            var frames = MakeButton("Embedded video");
            frames.Click += async (s, e) => await Script("window.couchBrowse.frames()");
            var sample = MakeButton("Check position");
            sample.Click += async (s, e) => await Script("window.couchBrowse.sample()");
            var end = MakeButton("End test");
            end.Click += (s, e) => StopRun("Session ended");
            actions.Children.Add(Row(play, expand, child, popups));
            actions.Children.Add(Row(detour, frames, sample, end));

            var noticeContents = new StackPanel { Spacing = 14, Padding = new Thickness(48, 24, 48, 24) };
            noticeContents.Background = layout.Background;
            noticeContents.Children.Add(new TextBlock { Text = "Privacy and open source", FontSize = 30 });
            noticeContents.Children.Add(new TextBlock
            {
                FontSize = 21, TextWrapping = TextWrapping.Wrap,
                Text = "CouchBrowse uses packaged pages and video. It has no advertisements, tracking, analytics, developer diagnostics uploads or app account. Test results stay on this screen. Microsoft operates Xbox, the Store and WebView2. WebView2 collects required diagnostics. This software includes Microsoft Defender SmartScreen, which collects and sends user information to Microsoft for safety checks. Microsoft may process platform diagnostics and crash information. See privacy.microsoft.com/privacystatement.\n\n" +
                "CouchBrowse source is available under GNU AGPL v3. Read LICENSE.txt in the package or visit github.com/CouchBrowse/CouchBrowse for source and build instructions. Microsoft dependencies have separate terms."
            });
            noticeContents.Children.Add(closeNotice);
            notices = new ScrollViewer { Content = noticeContents, Background = layout.Background,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRowSpan(notices, 2);
            layout.Children.Add(notices);
            notices.Visibility = Visibility.Collapsed;

            window.Content = layout;
            window.Activated += (s, e) =>
            {
                windowActive = e.WindowActivationState != CoreWindowActivationState.Deactivated;
                UpdateActivation();
            };
            window.CoreWindow.KeyDown += (s, e) =>
            {
                if (e.VirtualKey != VirtualKey.Escape) return;
                e.Handled = true;
                var pending = Back();
            };
            SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) =>
            {
                if (!immersive && !noticeOpen && !Ready) return;
                e.Handled = true;
                // The gamepad path handles B. Avoid applying Back twice to the same press.
                if (Gamepad.Gamepads.Count == 0)
                {
                    var pending = Back();
                }
            };
            var dispatcher = panel.Dispatcher;
            MemoryManager.AppMemoryUsageIncreased += (s, e) =>
            {
                var queued = dispatcher.RunAsync(CoreDispatcherPriority.Normal, CheckMemory);
            };
            Refresh();
            Status("Play a silent loop and try recovery. X plays or pauses. Tap Y to return, hold Y to clear the secondary, and use LB or RB to switch views.");
            window.Activate();
            OpenNotices(true);
        }

        static StackPanel Row(params Button[] buttons)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            foreach (var button in buttons) row.Children.Add(button);
            return row;
        }

        void OpenNotices(bool open)
        {
            noticeOpen = open;
            Refresh();
            if (open) closeNotice.Focus(FocusState.Programmatic);
            else if (Ready) notice.Focus(FocusState.Programmatic);
            else start.Focus(FocusState.Programmatic);
        }

        void Refresh()
        {
            notices.Visibility = noticeOpen ? Visibility.Visible : Visibility.Collapsed;
            chrome.Visibility = immersive || noticeOpen ? Visibility.Collapsed : Visibility.Visible;
            exit.Visibility = immersive ? Visibility.Visible : Visibility.Collapsed;
            panel.Margin = immersive ? new Thickness(0) : new Thickness(48, 24, 48, 0);
            actions.Visibility = Ready ? Visibility.Visible : Visibility.Collapsed;
            start.Visibility = Ready ? Visibility.Collapsed : Visibility.Visible;
            start.IsEnabled = run.CanStart && !childPending;
            start.Content = run.State == PlaybackState.Failed ? "Retry playback test" : "Start playback test";
        }

        void Fullscreen(bool enable)
        {
            if (!Ready || noticeOpen || immersive == enable) return;
            immersive = enable;
            fullscreenChanges++;
            Refresh();
            (enable ? exit : expand).Focus(FocusState.Programmatic);
            Status(enable ? "Fullscreen" : "Exited fullscreen");
        }

        async Task StartPlayback()
        {
            if (childPending) return;
            var attempt = run.Start();
            if (!attempt.HasValue) return;
            runId = attempt;
            session = new ProbeSession();
            blocked = filtered = downloads = fullscreenChanges = shortcuts = 0;
            lastShortcut = Command.None;
            runtime = "unknown";
            Refresh();
            Status("Starting WebView2…");
            WebView2 view = null;
            try
            {
                view = await CreateView(true, attempt.Value);
                if (!run.Accepts(attempt.Value)) return;
                startupStage = "local playback navigation";
                var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                TypedEventHandler<CoreWebView2, CoreWebView2NavigationCompletedEventArgs> completed =
                    (s, e) => loaded.TrySetResult(e.IsSuccess && s.Source == ProbeSession.Home);
                var web = view.CoreWebView2;
                web.NavigationCompleted += completed;
                try
                {
                    web.Navigate(ProbeSession.Home);
                    if (await Task.WhenAny(loaded.Task, Task.Delay(20000)) != loaded.Task || !await loaded.Task)
                        throw new InvalidOperationException("Playback page did not load");
                }
                finally { web.NavigationCompleted -= completed; }

                if (!run.Finish(attempt.Value, true)) return;
                views.Add(Tabs.Stream, view);
                view = null;
                Show();
                UpdateActivation();
                play.Focus(FocusState.Programmatic);
                Status("Ready. Press X or select Play / pause.");
            }
            catch (Exception ex)
            {
                if (run.State == PlaybackState.Ready && run.Accepts(attempt.Value))
                    StopRun($"Startup failed at {startupStage} (0x{ex.HResult:X8}). Select Retry.", true);
                else if (run.Finish(attempt.Value, false))
                    Status($"Startup failed at {startupStage} (0x{ex.HResult:X8}). Select Retry.");
            }
            finally
            {
                run.Finish(attempt.Value, false);
                if (view != null) Release(view);
                Refresh();
                if (run.State == PlaybackState.Failed) start.Focus(FocusState.Programmatic);
            }
        }

        void StopRun(string message, bool failed = false)
        {
            run.Invalidate(failed);
            runId = null;
            session.Activate(false);
            timer.Stop();
            immersive = false;
            foreach (var view in views.Values.ToArray()) Release(view);
            views.Clear();
            Refresh();
            if (!noticeOpen) start.Focus(FocusState.Programmatic);
            Status(message);
        }

        void Release(WebView2 view)
        {
            panel.Children.Remove(view);
            view.Close();
        }

        void Status(string label)
        {
            outcome.Text = label;
            report.Text = $"WebView2 {runtime}   ·   {MemoryManager.AppMemoryUsage >> 20}/{MemoryManager.AppMemoryUsageLimit >> 20} MiB   ·   " +
                $"Views {views.Count}/2   ·   Blocked {blocked}   ·   Filtered {filtered}   ·   Saves stopped {downloads}   ·   " +
                $"Fullscreen changes {fullscreenChanges}   ·   Shortcuts {shortcuts} ({lastShortcut})";
        }

        async Task<WebView2> CreateView(bool stream, int attempt)
        {
            var owner = session;
            if (stream) startupStage = "control creation";
            var view = new WebView2 { IsHitTestVisible = false, IsTabStop = false, Opacity = 0 };
            panel.Children.Add(view);
            try
            {
                if (stream) startupStage = "runtime startup";
                await view.EnsureCoreWebView2Async();
                if (!run.Accepts(attempt)) throw new OperationCanceledException();
                var web = view.CoreWebView2;
                if (stream) startupStage = "runtime version";
                runtime = web.Environment.BrowserVersionString;
                if (string.IsNullOrWhiteSpace(runtime)) throw new InvalidOperationException();
                if (stream) startupStage = "security settings";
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
                if (stream) startupStage = "download guards";
                web.SaveAsUIShowing += (s, e) =>
                {
                    e.Cancel = true;
                    e.SuppressDefaultDialog = true;
                    if (!run.Accepts(attempt)) return;
                    downloads++;
                    Status("Save As cancelled");
                };
                web.DownloadStarting += (s, e) =>
                {
                    e.Cancel = true;
                    e.Handled = true;
                    if (!run.Accepts(attempt)) return;
                    downloads++;
                    Status("Download cancelled");
                };
                if (stream) startupStage = "navigation guards";
                web.FrameNavigationStarting += (s, e) =>
                {
                    if (run.Accepts(attempt) && stream && ProbeSession.AllowFrame(e.Uri)) return;
                    e.Cancel = true;
                    if (!run.Accepts(attempt)) return;
                    blocked++;
                    Status("Frame cancelled");
                };
                web.NavigationStarting += (s, e) =>
                {
                    if (run.Accepts(attempt) && ProbeSession.AllowNavigation(stream, e.Uri))
                    {
                        if (stream) owner.Starting(e.Uri, e.NavigationId);
                        return;
                    }
                    e.Cancel = true;
                    if (!run.Accepts(attempt)) return;
                    blocked++;
                    Status("Navigation cancelled");
                };
                web.SourceChanged += (s, e) =>
                {
                    if (run.Accepts(attempt) && stream && Uri.TryCreate(s.Source, UriKind.Absolute, out var address))
                        owner.Tabs.Committed(Tabs.Stream, address);
                };
                web.NavigationCompleted += (s, e) =>
                {
                    if (!run.Accepts(attempt)) return;
                    if (stream) owner.Completed(e.NavigationId);
                    if (!e.IsSuccess) Status(e.IsSuccess ? "Loaded" : e.WebErrorStatus.ToString());
                };
                web.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    if (!run.Accepts(attempt)) return;
                    blocked++;
                    Status("Pop-up blocked");
                };
                web.ContainsFullScreenElementChanged += (s, e) =>
                {
                    if (!run.Accepts(attempt)) return;
                    fullscreenChanges++;
                    Status("Web fullscreen changed");
                };
                web.ProcessFailed += (s, e) =>
                {
                    // Leave the browser callback before closing any control.
                    var queued = panel.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        if (!run.Accepts(attempt)) return;
                        if (stream && Ready && views.ContainsValue(view))
                            StopRun("Playback process stopped. Select Retry.", true);
                        else if (!stream && Ready && views.ContainsValue(view))
                        {
                            ShowAfterChildFailure(view);
                        }
                    });
                };
#if DEVELOPMENT_HARNESS
                view.IsTabStop = true;
                view.IsHitTestVisible = true;
                if (stream) startupStage = "request filter";
                web.AddWebResourceRequestedFilter("https://filter.invalid/*", CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
                web.WebResourceRequested += (s, e) =>
                {
                    e.Response = s.Environment.CreateWebResourceResponse(null, 403, "Blocked",
                        "Access-Control-Allow-Origin: https://stream.example\r\n");
                    filtered++;
                    Status("Synthetic request blocked");
                };
#endif
                if (stream)
                {
                    startupStage = "reset local browser profile";
                    await web.Profile.ClearBrowsingDataAsync();
                }
                if (stream) startupStage = "fixture mapping";
                var path = Path.Combine(Package.Current.InstalledLocation.Path, "fixtures");
                foreach (string host in new[] { "stream.example", "frame.example" })
                    web.SetVirtualHostNameToFolderMapping(host, path, CoreWebView2HostResourceAccessKind.DenyCors);
                return view;
            }
            catch
            {
                Release(view);
                throw;
            }
        }

        void ShowAfterChildFailure(WebView2 child)
        {
            int id = views.First(pair => pair.Value == child).Key;
            tabs.Close(id);
            Show();
            Status("Secondary process stopped. Main video kept open.");
        }

        void RequestChild()
        {
            if (!Ready || childPending) return;
            CheckMemory();
            if (!session.BeginChild(views[Tabs.Stream].CoreWebView2.Source, ProbeSession.Child, true))
            {
                Status("Secondary unavailable. Return to the video or close the existing secondary.");
                return;
            }
            childPending = true;
            var pending = OpenChild(runId.Value, session);
        }

        async Task OpenChild(int attempt, ProbeSession owner)
        {
            WebView2 child = null;
            try
            {
                if (!owner.CanAllocate || !run.Accepts(attempt)) return;
                child = await CreateView(false, attempt);
                if (!run.Accepts(attempt)) return;
                CheckMemory();
                var allocated = owner.AttachChild(views[Tabs.Stream].CoreWebView2.Source);
                if (!allocated.HasValue) return;
                int id = allocated.Value;
                views.Add(id, child);
                child = null; // The live-view dictionary now owns it.
                try
                {
                    views[id].CoreWebView2.Navigate(ProbeSession.Child);
                    Show();
                    Status("Secondary open. Tap Y to return to the same player.");
                }
                catch
                {
                    tabs.Close(id);
                    Show();
                    throw;
                }
            }
            catch (Exception ex)
            {
                if (run.Accepts(attempt)) Status($"Secondary unavailable (0x{ex.HResult:X8})");
            }
            finally
            {
                if (child != null) Release(child);
                owner.EndChildRequest();
                childPending = false;
                Refresh();
            }
        }

        void Show()
        {
            foreach (var pair in views.ToArray())
            {
                if (!tabs.Contains(pair.Key))
                {
                    views.Remove(pair.Key);
                    Release(pair.Value);
                }
                else
                {
                    // Keep the player alive behind the opaque secondary view.
                    pair.Value.Opacity = pair.Key == tabs.Active ? 1 : 0;
                }
            }
            Refresh();
        }

        void Navigate(string address)
        {
            if (!Ready) return;
            try
            {
                if (address == ProbeSession.Detour && tabs.Active != Tabs.Stream)
                {
                    Status("Switch to the main video before starting a detour.");
                    return;
                }
                views[Tabs.Stream].CoreWebView2.Navigate(address);
            }
            catch (Exception ex) { Status($"Navigation failed (0x{ex.HResult:X8})"); }
        }

        async Task Script(string script, string label = null)
        {
            if (!Ready || tabs.Active != Tabs.Stream || views[Tabs.Stream].CoreWebView2.Source != ProbeSession.Home)
            {
                Status("Return to the main video first.");
                return;
            }

            int attempt = runId.Value;
            var web = views[Tabs.Stream].CoreWebView2;
            try
            {
                var result = await web.ExecuteScriptAsync(script);
                if (run.Accepts(attempt) && tabs.Active == Tabs.Stream && web.Source == ProbeSession.Home)
                    Status(label ?? (result == "null" ? "Playback command unavailable" : result.Trim('"')));
            }
            catch (Exception ex)
            {
                if (run.Accepts(attempt)) Status($"Playback command failed (0x{ex.HResult:X8})");
            }
        }

        Task TogglePlayback()
        {
#if DEVELOPMENT_HARNESS
            return Script("document.getElementById('toggle')?.click()", "Playback toggle sent");
#else
            return Script("window.couchBrowse.toggle()");
#endif
        }

        void Recover(bool all)
        {
            var restore = session.Recover(all);
            Show();
            Status(restore == null ? "Returned to playback" : "Reloading the playback page");
            if (restore != null) Navigate(restore.AbsoluteUri);
        }

        async Task Back()
        {
            switch (PlaybackRun.Back(immersive, noticeOpen, Ready))
            {
                case BackAction.ExitFullscreen: Fullscreen(false); break;
                case BackAction.CloseNotice: OpenNotices(false); break;
                case BackAction.ReturnToStream:
#if DEVELOPMENT_HARNESS
                    var view = views[tabs.Active].CoreWebView2;
                    if (view.ContainsFullScreenElement && view.Source == ProbeSession.Home)
                    {
                        await Script("document.fullscreenElement && document.exitFullscreen()");
                        return;
                    }
#endif
                    Recover(false);
                    break;
            }
            await Task.CompletedTask;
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
                if ((raw & GamepadButtons.B) != 0) down |= Buttons.B;
                if ((raw & GamepadButtons.Y) != 0) down |= Buttons.Y;
                if ((raw & GamepadButtons.X) != 0) down |= Buttons.X;
                if ((raw & GamepadButtons.LeftShoulder) != 0) down |= Buttons.LB;
                if ((raw & GamepadButtons.RightShoulder) != 0) down |= Buttons.RB;
                var command = session.Read(down, clock.ElapsedMilliseconds);
                if (command == Command.None || ((!Ready || noticeOpen) && command != Command.Back)) return;
                lastShortcut = command;
                shortcuts++;
                Status(command.ToString());
                switch (command)
                {
                    case Command.Back: await Back(); break;
                    case Command.Return:
                    case Command.ReturnAll: Recover(command == Command.ReturnAll); break;
                    case Command.Next:
                    case Command.Previous:
                        tabs.Cycle(command == Command.Next);
                        Show();
                        Status(tabs.Active == Tabs.Stream ? "Main video" : "Secondary view");
                        break;
                    case Command.TogglePlayback: await TogglePlayback(); break;
                }
            }
            catch (Exception ex) { session.ResetInput(); Status($"Input failed (0x{ex.HResult:X8})"); }
        }
    }
}

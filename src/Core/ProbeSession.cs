using System;

namespace CouchBrowse.Core
{
    // Serializes input, navigation and asynchronous child creation on the UI thread.
    public sealed class ProbeSession
    {
        public const string Root = "https://stream.example/";
        public const string Home = Root + "index.html";
        public const string Child = Root + "child.html";
        public const string Detour = Root + "detour.html";
        public const string Frame = "https://frame.example/player.html";

        public Tabs Tabs { get; } = new Tabs(2);
        private readonly Controller input = new Controller();
        private bool active, opening, cancelled, yDown, pressure;
        private ulong? detourId;

        public ProbeSession()
        {
            Tabs.Protect(new Uri(Home));
        }

        public static bool AllowNavigation(bool stream, string uri)
            => stream ? uri == Home || uri == Detour : uri == Child;

        public static bool AllowFrame(string uri)
            => uri == Root + "player.html" || uri == Frame;

        public void Activate(bool value)
        {
            if (active == value) return;
            active = value;
            if (!value) cancelled = true;
            ResetInput();
        }

        public void ResetInput()
        {
            yDown = false;
            input.Reset();
        }

        public Command Read(Buttons down, long now)
        {
            if (!active) return Command.None;
            yDown = (down & Buttons.Y) != 0;
            // Invalidate a pending allocation on press, before it can steal the release.
            if (yDown) cancelled = true;
            return input.Read(down, now, Tabs.Active);
        }

        public bool BeginChild(string source, string target, bool userInitiated)
        {
            if (opening || !active || pressure || yDown || detourId.HasValue || Tabs.Count != 1 ||
                source != Home || target != Child || !userInitiated) return false;
            opening = true;
            cancelled = false;
            return true;
        }

        public bool CanAllocate => opening && !cancelled && !pressure && active && Tabs.Count == 1;

        public int? AttachChild(string source)
        {
            if (!CanAllocate || source != Home) return null;
            return Tabs.Open(Tabs.Stream, false);
        }

        public void EndChildRequest() => opening = false;

        public bool SetPressure(bool high)
        {
            pressure = high;
            if (!high) return false;
            cancelled = true;
            if (Tabs.Count == 1) return false;
            // The probe's only additional view is disposable. Never reload the stream here.
            Tabs.Return(true);
            return true;
        }

        public void Starting(string uri, ulong id)
        {
            if (uri == Detour)
            {
                cancelled = true;
                detourId = id;
            }
            else detourId = null;
        }

        public void Completed(ulong id)
        {
            if (detourId == id) detourId = null;
        }

        public Uri Recover(bool all)
        {
            cancelled = true;
            var restore = Tabs.Return(all);
            // Y can arrive between NavigationStarting and a change of document.
            return detourId.HasValue && Tabs.Active == Tabs.Stream ? new Uri(Home) : restore;
        }
    }
}

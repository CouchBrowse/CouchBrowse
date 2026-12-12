using System;
using CouchBrowse.Core;

static class Program
{
    static int passed;
    static void Check(bool condition)
    {
        if (!condition) throw new Exception("Assertion failed");
    }

    static void Test(string name, Action body)
    {
        body();
        Console.WriteLine("PASS " + name);
        passed++;
    }

    static ProbeSession Ready()
    {
        var session = new ProbeSession();
        session.Activate(true);
        session.Read(0, 0);
        return session;
    }

    static void Main()
    {
        var home = new Uri("https://stream.example/watch");
        var other = new Uri("https://elsewhere.example/");
        Test("stream survives every close path", () =>
        {
            var t = new Tabs(1);
            Check(!t.Close(1) && t.Open(1, false) == null);
            Check(t.Return(false) == null && t.Return(true) == null);
            Check(t.Active == 1 && t.Count == 1);
        });
        Test("nested popups return to their own opener without navigation", () =>
        {
            var t = new Tabs(3);
            t.Protect(home);
            int a = t.Open(1, false).Value;
            int b = t.Open(a, false).Value;
            t.Committed(b, other);
            Check(t.Return(false) == null && t.Active == a && !t.Contains(b));
            Check(t.Return(false) == null && t.Active == 1 && t.Count == 1);
        });
        Test("siblings return to opener, independent of creation order", () =>
        {
            var t = new Tabs(3);
            int a = t.Open(1, false).Value;
            t.Cycle(false);
            int b = t.Open(1, false).Value;
            t.Cycle(false);
            Check(t.Active == a);
            t.Return(false);
            Check(t.Active == 1 && t.Contains(b));
        });
        Test("closed parents splice to live ancestors", () =>
        {
            var t = new Tabs(3);
            int first = t.Open(1, true).Value;
            int second = t.Open(first, false).Value;
            Check(t.Close(first) && t.Active == second && !t.Close(first));
            t.Return(false);
            Check(t.Active == 1);
        });
        Test("purge preserves deliberate children of secondaries", () =>
        {
            var t = new Tabs(4);
            int a = t.Open(1, false).Value;
            int keep = t.Open(a, true).Value;
            t.Open(keep, false);
            t.Return(true);
            Check(t.Active == 1 && t.Count == 2 && t.Contains(keep));
            t.Cycle(false);
            Check(t.Active == keep);
            t.Return(false);
            Check(t.Active == 1);
        });
        Test("reject flood and late opener, never reuse IDs", () =>
        {
            var t = new Tabs(2);
            int old = t.Open(1, false).Value;
            Check(!t.Open(old, false).HasValue);
            t.Return(false);
            Check(!t.Open(old, false).HasValue && t.Open(1, false) > old);
        });
        Test("redirect chain cannot overwrite stream checkpoint", () =>
        {
            var t = new Tabs(3);
            t.Protect(home);
            t.Committed(1, other);
            t.Committed(1, new Uri(other, "again"));
            t.Open(1, false);
            Check(t.Return(false) == home);
            t.Committed(1, home);
            Check(t.Return(false) == null);
            t.Committed(1, new Uri(home, "#detour"));
            Check(t.Return(false) == home);
            t.Protect(other);
            t.Committed(1, home);
            Check(t.Return(true) == other);
        });
        Test("reject unsafe checkpoints", () =>
        {
            foreach (var value in new[] { "file:///test", "https://user@host/", "http://host/" })
            {
                try { new Tabs(2).Protect(new Uri(value)); }
                catch (ArgumentException) { continue; }
                throw new Exception(value);
            }
        });
        Test("short Y fires once on release", () =>
        {
            var c = new Controller();
            c.Read(0, 0, 2);
            Check(c.Read(Buttons.Y, 1, 2) == Command.None);
            Check(c.Read(0, 650, 2) == Command.Return);
            Check(c.Read(0, 651, 1) == Command.None);
        });
        Test("held Y fires once at threshold, no trailing close", () =>
        {
            var c = new Controller();
            c.Read(0, 0, 2);
            c.Read(Buttons.Y, 1, 2);
            Check(c.Read(Buttons.Y, 651, 2) == Command.ReturnAll);
            Check(c.Read(Buttons.Y, 900, 1) == Command.None && c.Read(0, 901, 1) == Command.None);
        });
        Test("cancel across focus changes and reconnect until neutral", () =>
        {
            var c = new Controller();
            c.Read(0, 0, 1);
            c.Read(Buttons.Y, 1, 1);
            Check(c.Read(0, 3, 2) == Command.None);
            c.Reset();
            Check(c.Read(Buttons.Y, 4, 2) == Command.None && c.Read(0, 900, 2) == Command.None);
        });
        Test("button edges do not repeat", () =>
        {
            var c = new Controller();
            foreach (var b in new[] {Buttons.A, Buttons.B, Buttons.X, Buttons.LB, Buttons.RB, Buttons.Menu, Buttons.View})
            {
                c.Read(0, 0, 1);
                Check(c.Read(b, 1, 1) != Command.None && c.Read(b, 2, 1) == Command.None);
            }
        });
        Test("a second active notification cannot swallow Y while focus stays in the app", () =>
        {
            var s = Ready();
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(s.AttachChild(ProbeSession.Home).HasValue);
            s.EndChildRequest();
            s.Read(Buttons.Y, 20);
            s.Activate(true);
            Check(s.Read(0, 60) == Command.Return);
            Check(s.Recover(false) == null && s.Tabs.Active == Tabs.Stream);
        });
        Test("delayed release sample cannot turn a tap into a purge", () =>
        {
            var c = new Controller();
            c.Read(0, 0, 2);
            c.Read(Buttons.Y, 10, 2);
            Check(c.Read(0, 900, 2) == Command.Return);
        });
        Test("Y down cancels slow child before release and blocks new requests until up", () =>
        {
            var s = Ready();
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(s.Read(Buttons.Y, 1) == Command.None);
            Check(!s.AttachChild(ProbeSession.Home).HasValue);
            s.EndChildRequest();
            Check(!s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(s.Read(0, 100) == Command.Return && s.Recover(false) == null);
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
        });
        Test("suspended allocations cannot revive on activation or held input", () =>
        {
            var s = Ready();
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            s.Activate(false);
            Check(s.Read(Buttons.Y, 10) == Command.None);
            s.Activate(true);
            Check(!s.CanAllocate && !s.AttachChild(ProbeSession.Home).HasValue);
            Check(s.Read(Buttons.Y, 900) == Command.None && s.Read(0, 920) == Command.None);
        });
        Test("single tap takes live child back without a reload", () =>
        {
            var s = Ready();
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(!s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(s.AttachChild(ProbeSession.Home).HasValue);
            s.EndChildRequest();
            s.Read(Buttons.Y | Buttons.RB, 10);
            Check(s.Read(0, 20) == Command.Return);
            Check(s.Recover(false) == null && s.Tabs.Count == 1 && s.Tabs.Active == Tabs.Stream);
        });
        Test("pressure rejects and invalidates allocations, then reclaims a background child", () =>
        {
            var s = Ready();
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(!s.SetPressure(true) && !s.CanAllocate);
            s.EndChildRequest();
            Check(!s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            s.SetPressure(false);
            Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(s.AttachChild(ProbeSession.Home).HasValue);
            s.EndChildRequest();
            s.Tabs.Cycle(false);
            Check(s.SetPressure(true) && s.Tabs.Count == 1 && s.Tabs.Active == Tabs.Stream);
            Check(!s.SetPressure(true) && s.Recover(true) == null);
        });
        Test("in-flight detour recovery ignores stale completions", () =>
        {
            var s = Ready();
            s.Starting(ProbeSession.Detour, 2);
            s.Completed(1);
            Check(s.Recover(false).AbsoluteUri == ProbeSession.Home);
            s.Starting(ProbeSession.Home, 3);
            s.Completed(2);
            Check(s.Recover(false) == null);
            s.Starting(ProbeSession.Detour, 4);
            s.Tabs.Committed(Tabs.Stream, new Uri(ProbeSession.Detour));
            s.Completed(4);
            Check(s.Recover(true).AbsoluteUri == ProbeSession.Home);
        });
        Test("only the two embedded fixtures and approved top-level paths are allowed", () =>
        {
            var s = Ready();
            Check(ProbeSession.AllowFrame(ProbeSession.Frame) && ProbeSession.AllowFrame(ProbeSession.Root + "player.html"));
            Check(ProbeSession.AllowNavigation(true, ProbeSession.Home) && ProbeSession.AllowNavigation(false, ProbeSession.Child));
            Check(!ProbeSession.AllowNavigation(false, ProbeSession.Home) && !ProbeSession.AllowNavigation(true, ProbeSession.Child));
            Check(!s.BeginChild(ProbeSession.Home, ProbeSession.Child, false));
            foreach (string uri in new[] { "file:///test", "blob:https://stream.example/1", "data:text/plain,test",
                "https://stream.example.invalid/index.html", ProbeSession.Home + "?test", ProbeSession.Root + "popup.html" })
            {
                Check(!ProbeSession.AllowFrame(uri) && !ProbeSession.AllowNavigation(true, uri));
                Check(!ProbeSession.AllowNavigation(false, uri) && !s.BeginChild(ProbeSession.Home, uri, true));
            }
        });
        Test("initialization is single flight and retry follows failure", () =>
        {
            var run = new PlaybackRun();
            int first = run.Start().Value;
            Check(!run.CanStart && run.Start() == null);
            Check(run.Finish(first, false) && run.State == PlaybackState.Failed);
            int second = run.Start().Value;
            Check(!run.Finish(first, true) && !run.Accepts(first));
            Check(run.Finish(second, true) && run.State == PlaybackState.Ready && !run.CanStart);
        });
        Test("ended startup holds its resource slot until the old attempt drains", () =>
        {
            var run = new PlaybackRun();
            int old = run.Start().Value;
            run.Invalidate();
            Check(!run.Accepts(old) && run.State == PlaybackState.Idle);
            Check(!run.CanStart && run.Start() == null);
            Check(!run.Finish(old, true) && run.CanStart);
            int next = run.Start().Value;
            Check(!run.Finish(old, true) && run.Accepts(next) && run.Finish(next, true));
        });
        Test("a fresh run starts with a fresh stream and unarmed input", () =>
        {
            var old = Ready();
            Check(old.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            Check(old.AttachChild(ProbeSession.Home).HasValue);
            old.Activate(false);
            var next = new ProbeSession();
            next.Activate(true);
            Check(next.Tabs.Count == 1 && next.Tabs.Active == Tabs.Stream);
            Check(next.Read(Buttons.Y, 900) == Command.None && next.Read(0, 1600) == Command.None);
            Check(next.Recover(false) == null);
        });
        Test("B exits fullscreen before closing the live secondary", () =>
        {
            var session = Ready();
            Check(session.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
            int child = session.AttachChild(ProbeSession.Home).Value;
            session.EndChildRequest();
            Check(session.Read(Buttons.B, 10) == Command.Back);
            Check(PlaybackRun.Back(true, false, true) == BackAction.ExitFullscreen);
            Check(session.Tabs.Active == child && session.Read(Buttons.B, 1000) == Command.None);
            Check(PlaybackRun.Back(false, true, true) == BackAction.CloseNotice);
            Check(PlaybackRun.Back(false, false, false) == BackAction.None);
            Check(PlaybackRun.Back(false, false, true) == BackAction.ReturnToStream);
            Check(session.Recover(false) == null && session.Tabs.Active == Tabs.Stream);
        });
        Test("rapid opens cannot exceed two views or retarget the protected stream", () =>
        {
            var s = Ready();
            for (int i = 0; i < 100; i++)
            {
                Check(s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
                Check(!s.BeginChild(ProbeSession.Home, ProbeSession.Child, true));
                Check(s.AttachChild(ProbeSession.Home).HasValue && s.Tabs.Count == 2);
                Check(!s.AttachChild(ProbeSession.Home).HasValue);
                s.EndChildRequest();
                Check(s.Recover(false) == null && s.Tabs.Count == 1);
            }
        });
        Test("10000 seeded operations retain bounded, reachable root", () =>
        {
            var t = new Tabs(8);
            var random = new Random(101);
            for (int i = 0; i < 10000; i++)
            {
                switch (random.Next(6))
                {
                    case 0: case 1: t.Open(t.Active, random.Next(2) == 1); break;
                    case 2: t.Cycle(false); break;
                    case 3: t.Return(false); break;
                    case 4: t.Cycle(true); break;
                    case 5: t.Return(true); break;
                }
                Check(t.Contains(1) && t.Contains(t.Active) && t.Count <= 8);
            }
            for (int i = 0; i < 8; i++) t.Return(false);
            Check(t.Active == 1);
        });
        Console.WriteLine($"{passed} tests passed");
    }
}

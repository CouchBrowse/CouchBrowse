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

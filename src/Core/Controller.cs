using System;

namespace CouchBrowse.Core
{
    [Flags]
    public enum Buttons
    {
        None = 0, A = 1, B = 2, X = 4, Y = 8, LB = 16, RB = 32, Menu = 64, View = 128
    }

    public enum Command
    {
        None, Select, Back, TogglePlayback, Return, ReturnAll, Previous, Next, Controls, ToggleMode
    }

    // Feed monotonic milliseconds. Reset on suspension, disconnect or loss of activation.
    public sealed class Controller
    {
        public const long HoldMs = 650;
        private Buttons previous;
        private long started;
        private int? target;
        private bool armed;

        public void Reset()
        {
            armed = false;
            target = null;
            previous = Buttons.None;
        }

        public Command Read(Buttons down, long now, int active)
        {
            if (!armed)
            {
                armed = down == Buttons.None;
                return Command.None;
            }
            Buttons pressed = down & ~previous;
            previous = down;
            if ((pressed & Buttons.Y) != 0)
            {
                target = active;
                started = now;
            }
            if (target.HasValue)
            {
                if (target != active || now < started) target = null;
                // Require positive evidence of a hold. A late release sample can follow a UI stall.
                else if ((down & Buttons.Y) != 0 && now - started >= HoldMs)
                {
                    target = null;
                    return Command.ReturnAll;
                }
                else if ((down & Buttons.Y) == 0)
                {
                    target = null;
                    return Command.Return;
                }
                return Command.None;
            }
            if ((down & Buttons.Y) != 0) return Command.None;
            if ((pressed & Buttons.Menu) != 0) return Command.Controls;
            if ((pressed & Buttons.B) != 0) return Command.Back;
            if ((pressed & Buttons.X) != 0) return Command.TogglePlayback;
            if ((pressed & Buttons.LB) != 0) return Command.Previous;
            if ((pressed & Buttons.RB) != 0) return Command.Next;
            if ((pressed & Buttons.View) != 0) return Command.ToggleMode;
            if ((pressed & Buttons.A) != 0) return Command.Select;
            return Command.None;
        }
    }
}

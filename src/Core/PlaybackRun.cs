namespace CouchBrowse.Core
{
    public enum PlaybackState { Idle, Starting, Ready, Failed }

    public enum BackAction { ExitFullscreen, CloseNotice, ReturnToStream, None }

    // Used on the UI thread. An invalidated attempt still owns its allocation slot until it finishes.
    public sealed class PlaybackRun
    {
        private int generation;
        private int? pending;
        public PlaybackState State { get; private set; }

        public int? Start()
        {
            if (pending.HasValue || State == PlaybackState.Ready) return null;
            State = PlaybackState.Starting;
            pending = ++generation;
            return pending;
        }

        public bool Accepts(int attempt) => generation == attempt;

        public bool Finish(int attempt, bool success)
        {
            if (pending != attempt) return false;
            pending = null;
            if (!Accepts(attempt)) return false;
            State = success ? PlaybackState.Ready : PlaybackState.Failed;
            return true;
        }

        public void Invalidate(bool failed = false)
        {
            generation++;
            State = failed ? PlaybackState.Failed : PlaybackState.Idle;
        }

        public bool CanStart => !pending.HasValue && State != PlaybackState.Ready;

        public static BackAction Back(bool fullscreen, bool notice, bool ready)
        {
            if (fullscreen) return BackAction.ExitFullscreen;
            if (notice) return BackAction.CloseNotice;
            return ready ? BackAction.ReturnToStream : BackAction.None;
        }
    }
}

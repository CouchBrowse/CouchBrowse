using System;
using System.Collections.Generic;

namespace CouchBrowse.Core
{
    // Owned by the host UI thread. Never use a URL or a page-supplied name as identity.
    public sealed class Tabs
    {
        public const int Stream = 1;
        private readonly int capacity;
        private readonly List<int> order = new List<int> { Stream };
        private readonly Dictionary<int, int> opener = new Dictionary<int, int>();
        private readonly HashSet<int> secondary = new HashSet<int>();
        private int lastId = Stream;
        private Uri checkpoint;
        private bool displaced;

        public Tabs(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
        }

        public int Active { get; private set; } = Stream;
        public int Count => order.Count;
        public bool Contains(int id) => order.Contains(id);

        // Call after host approval and allocation. Reject stale callbacks without stealing focus.
        public int? Open(int from, bool intentional)
        {
            if (from != Active || Count == capacity) return null;
            int id = checked(++lastId);
            order.Add(id);
            opener.Add(id, from);
            if (!intentional) secondary.Add(id);
            Active = id;
            return id;
        }

        public void Cycle(bool next)
        {
            int offset = next ? 1 : Count - 1;
            Active = order[(order.IndexOf(Active) + offset) % Count];
        }

        public bool Close(int id)
        {
            int parent;
            if (!opener.TryGetValue(id, out parent)) return false;
            order.Remove(id);
            opener.Remove(id);
            secondary.Remove(id);
            foreach (int child in order)
                if (child != Stream && opener[child] == id) opener[child] = parent;
            if (Active == id) Active = parent;
            return true;
        }

        // Only a trusted host selection of a committed GET may replace this in-memory checkpoint.
        public void Protect(Uri address)
        {
            if (Active != Stream || address == null || !address.IsAbsoluteUri ||
                address.Scheme != Uri.UriSchemeHttps || address.UserInfo.Length != 0)
                throw new ArgumentException("Expected a trusted HTTPS stream.", nameof(address));
            checkpoint = address;
            displaced = false;
        }

        public void Committed(int id, Uri address)
        {
            // Uri.Equals ignores the fragment, which may select an entirely different player.
            if (id == Stream && checkpoint != null)
                displaced = !string.Equals(checkpoint.AbsoluteUri, address?.AbsoluteUri, StringComparison.Ordinal);
        }

        // Host reconciles live views against Contains(), then focuses Active without reloading.
        // Only an already displaced stream can require a replacement navigation.
        public Uri Return(bool all)
        {
            if (all)
            {
                foreach (int id in order.ToArray())
                    if (secondary.Contains(id)) Close(id);
                Active = Stream;
            }
            else Close(Active);
            return Active == Stream && displaced ? checkpoint : null;
        }
    }
}

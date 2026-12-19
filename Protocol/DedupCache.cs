using System;
using System.Collections.Concurrent;
using System.Linq;

namespace BluetoothChat
{
    /// <summary>
    /// Bounded, time-limited set of message ids. Stops broadcast loops in the mesh
    /// and prevents a message being shown twice when it arrives over two paths.
    /// </summary>
    public sealed class DedupCache
    {
        private readonly ConcurrentDictionary<string, long> _seen =
            new ConcurrentDictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        private readonly int _maxEntries;
        private readonly TimeSpan _ttl;

        public DedupCache(int maxEntries, TimeSpan ttl)
        {
            _maxEntries = Math.Max(16, maxEntries);
            _ttl = ttl;
        }

        /// <summary>True when this id is new; false when it was already seen.</summary>
        public bool TryAdd(string messageId)
        {
            if (string.IsNullOrEmpty(messageId)) return true;   // cannot dedup, treat as new
            PruneIfNeeded();
            return _seen.TryAdd(messageId, DateTime.UtcNow.Ticks);
        }

        public bool Contains(string messageId)
        {
            return !string.IsNullOrEmpty(messageId) && _seen.ContainsKey(messageId);
        }

        private void PruneIfNeeded()
        {
            if (_seen.Count < _maxEntries) return;

            long cutoff = DateTime.UtcNow.Ticks - _ttl.Ticks;
            foreach (var pair in _seen)
            {
                if (pair.Value < cutoff) _seen.TryRemove(pair.Key, out _);
            }

            if (_seen.Count < _maxEntries) return;

            // Still full: drop the oldest half.
            foreach (var pair in _seen.OrderBy(p => p.Value).Take(_seen.Count / 2))
            {
                _seen.TryRemove(pair.Key, out _);
            }
        }
    }
}

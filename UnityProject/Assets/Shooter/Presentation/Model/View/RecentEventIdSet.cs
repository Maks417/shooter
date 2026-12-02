#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>
    /// Once-only guard for combat events presented across frames. Before, each consumer kept a string key per event
    /// ("session:tick:entity:ordinal") in a set cleared only at session end: several string allocations per event
    /// and a set that grew for the whole match. Events reach presentation within a few ticks of their own tick
    /// (the session lease drains them), so ids older than <see cref="RetainTicks"/> behind the newest one are pruned.
    /// </summary>
    public sealed class RecentEventIdSet
    {
        /// <summary>Ten seconds at 60 Hz: far longer than any re-delivery of a completed tick's events.</summary>
        public const uint RetainTicks = 600;

        private readonly HashSet<EventId> ids = new HashSet<EventId>(Comparer.Instance);
        private readonly Predicate<EventId> expired;
        private uint newestTick;
        private uint lastPruneTick;
        private uint pruneBefore;

        public RecentEventIdSet()
        {
            expired = id => id.Tick < pruneBefore;
        }

        public int Count => ids.Count;

        /// <summary>True the first time this id is seen (within the retention window).</summary>
        public bool Add(EventId id)
        {
            if (id.Tick > newestTick) newestTick = id.Tick;
            if (newestTick - lastPruneTick >= RetainTicks && newestTick > RetainTicks)
            {
                lastPruneTick = newestTick;
                pruneBefore = newestTick - RetainTicks;
                ids.RemoveWhere(expired);
            }
            // An id older than the window would otherwise be re-accepted after its entry was pruned.
            if (newestTick > RetainTicks && id.Tick < newestTick - RetainTicks) return false;
            return ids.Add(id);
        }

        public void Clear()
        {
            ids.Clear();
            newestTick = 0;
            lastPruneTick = 0;
            pruneBefore = 0;
        }

        /// <summary>Mixed hash: the contract's XOR hash collides for events that differ only in tick and ordinal.</summary>
        private sealed class Comparer : IEqualityComparer<EventId>
        {
            public static readonly Comparer Instance = new Comparer();
            public bool Equals(EventId a, EventId b) => a.Equals(b);
            public int GetHashCode(EventId id)
            {
                unchecked
                {
                    ulong h = id.AuthoritySessionId * 0x9E3779B97F4A7C15UL;
                    h = (h ^ id.Tick) * 0xBF58476D1CE4E5B9UL;
                    h = (h ^ id.EntityId.Value) * 0x94D049BB133111EBUL;
                    h ^= id.Ordinal;
                    return (int)(h ^ (h >> 32));
                }
            }
        }
    }
}

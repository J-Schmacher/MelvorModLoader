using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.Trackers;
using GamesByMalcs.Melvor2.Entities;

namespace ActionQueue;

/// <summary>
/// Keeps the game's rate trackers small. A skill's tracker writes a marker into the save each time an action starts and
/// keeps those of its last 24 hours, so a queue with short steps leaves thousands of them and the save grows too big for
/// the cloud. The game only looks up the latest run of each action: the markers no lookup can reach are removed.
/// </summary>
public static class TrackerMarkers
{
    /// <summary>A tracker with fewer markers than this is left as it is.</summary>
    const int Enough = 200;

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_markers")]
    static extern ref List<TrackerMarker> Markers(TrackerComponent tracker);

    /// <summary>Trims every skill's tracker and returns how many markers were removed. Main thread only.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Trim(Game game)
    {
        int removed = 0;
        foreach (GameEntity entity in game.Entities.GetAllObjects())
            foreach (TrackerComponent tracker in entity.Components.Values.OfType<TrackerComponent>())
                removed += Trim(tracker);
        return removed;
    }

    /// <summary>Trims one tracker. The combat tracker has a second list that runs along with its markers: it is skipped.</summary>
    public static int Trim(TrackerComponent tracker)
    {
        if (tracker.GetType() != typeof(TrackerComponent)) return 0;
        List<TrackerMarker> markers = Markers(tracker);
        int before = markers.Count;
        if (before < Enough) return 0;

        // A run of the same action counts from its first marker.
        var runs = new List<TrackerMarker>();
        foreach (TrackerMarker marker in markers)
            if (runs.Count == 0 || !ReferenceEquals(runs[^1].Description, marker.Description)) runs.Add(marker);

        // Each action's latest run needs its own marker, the one that ends it, and the one before it as a boundary.
        var latest = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < runs.Count; i++) latest[runs[i].Description] = i;
        var keep = new bool[runs.Count];
        foreach (int i in latest.Values)
            for (int k = Math.Max(0, i - 1); k <= Math.Min(runs.Count - 1, i + 1); k++) keep[k] = true;

        markers.Clear();
        markers.AddRange(runs.Where((_, i) => keep[i]));
        return before - markers.Count;
    }
}

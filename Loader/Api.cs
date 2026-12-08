using System;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2.GameMenus;
using Godot;

namespace MelvorModLoader;

/// <summary>Every mod has one public class implementing this.</summary>
public interface IMod
{
    void OnLoad(ModContext ctx);
}

/// <summary>What the loader hands to a mod.</summary>
public sealed class ModContext
{
    public string Name { get; }
    /// <summary>Folder the mod DLL was loaded from.</summary>
    public string Directory { get; }
    public SceneTree Tree { get; }

    internal ModContext(string name, string directory, SceneTree tree)
    {
        Name = name; Directory = directory; Tree = tree;
    }

    public void Log(string message) => MelvorModLoader.Log.Write($"[{Name}] {message}");

    /// <summary>
    /// Lists a window of this mod in the loader's Mods menu (top-bar "Mods" button, F1) and opens or closes it with
    /// <paramref name="toggle"/> when its key is pressed. The player can change or switch off the key there; the
    /// choice is kept in mods\hotkeys.json. Leave <paramref name="defaultKey"/> at Key.None for a window without a
    /// key of its own (it still opens from the menu): the F keys are crowded. Show <see cref="ModWindow.KeyLabel"/>
    /// rather than a fixed key name. Added in loader 0.2.0.
    /// </summary>
    public ModWindow AddWindow(string title, Action toggle, Key defaultKey = Key.None) =>
        Hotkeys.Add(Name, title, toggle, new KeyChord(defaultKey));

    /// <summary>
    /// Raised once per rendered frame. A handler that throws is removed.
    /// Not raised while the game is computing offline progress (see <see cref="GameAccess.IsComputingOffline"/>).
    /// </summary>
    public event Action Frame
    {
        add => Loader.AddFrameHandler(this, value);
        remove => Loader.RemoveFrameHandler(value);
    }
}

/// <summary>Shortcuts into the running game. Returns null when no save is loaded.</summary>
public static class GameAccess
{
    /// <summary>
    /// The first node of type T in the tree (or under <paramref name="root"/>), depth first, or null.
    /// Since 0.3.1 a search of the whole tree is kept: the node found is handed out again while it is still in the
    /// tree, and a type that is not there is answered at once until a node of it enters the tree (or ten seconds
    /// have passed). Walking the whole tree takes 20-30 ms on a busy page, longer than a frame at 60 FPS, and some
    /// mods look for a page's part twice a second while another page is open (Nexus: "Lag spikes intermittently").
    /// </summary>
    public static T? FindNode<T>(Node? root = null) where T : Node
    {
        if (root != null) return Walk<T>(root);
        Node top = ((SceneTree)Engine.GetMainLoop()).Root;
        // (only on the main thread, where nodes enter the tree: elsewhere a search is not kept)
        if (!s_watching || OS.GetThreadCallerId() != OS.GetMainThreadId()) return Walk<T>(top);
        Type type = typeof(T);
        long now = System.Environment.TickCount64;
        lock (s_gate)
        {
            if (s_found.TryGetValue(type, out Node? kept))
            {
                if (GodotObject.IsInstanceValid(kept) && kept.IsInsideTree()) return (T)kept;
                s_found.Remove(type);
            }
            if (s_missing.TryGetValue(type, out long until) && now < until) return null;
            s_missing.Remove(type);
        }
        T? hit = Walk<T>(top);
        lock (s_gate)
        {
            if (hit != null) s_found[type] = hit;
            else s_missing[type] = now + MissKeptMs;
        }
        return hit;
    }

    /// <summary>How long "not in the tree" is believed without a node of that type entering it.</summary>
    const long MissKeptMs = 10_000;
    static readonly object s_gate = new();
    static readonly System.Collections.Generic.Dictionary<Type, Node> s_found = new();
    static readonly System.Collections.Generic.Dictionary<Type, long> s_missing = new();
    static bool s_watching;

    /// <summary>Depth first, children in order (internal ones too), without an array per node (GetChildren made one).</summary>
    static T? Walk<T>(Node root) where T : Node
    {
        var stack = new System.Collections.Generic.Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            Node n = stack.Pop();
            if (n is T hit) return hit;
            for (int i = n.GetChildCount(includeInternal: true) - 1; i >= 0; i--) stack.Push(n.GetChild(i, includeInternal: true));
        }
        return null;
    }

    /// <summary>The loader's one look at every node entering the tree (made before the mods load).</summary>
    internal static void Watch()
    {
        if (s_watching) return;
        try
        {
            ((SceneTree)Engine.GetMainLoop()).NodeAdded += Added;
            s_watching = true;
        }
        catch (Exception e) { MelvorModLoader.Log.Write("Loader: the scene tree cannot be watched, searches are not kept: " + e.Message); }
    }

    static void Added(Node node)
    {
        if (s_missing.Count > 0 || s_found.Count > 0)
        {
            Type type = node.GetType();
            lock (s_gate)
            {
                // a type that was not there may be now, and a second node of a kept type may come first in the
                // tree: either way the next search for that type walks again, so it answers as a fresh search would
                System.Collections.Generic.List<Type>? back = null;
                foreach (Type missing in s_missing.Keys)
                    if (missing.IsAssignableFrom(type)) (back ??= new()).Add(missing);
                if (back != null) { foreach (Type missing in back) s_missing.Remove(missing); back.Clear(); }
                foreach (Type kept in s_found.Keys)
                    if (kept.IsAssignableFrom(type)) (back ??= new()).Add(kept);
                if (back != null) foreach (Type kept in back) s_found.Remove(kept);
            }
        }
        Rescue.Added(node);
    }

    /// <summary>
    /// True while the game is computing offline progress ("Loading Offline Progress..."). During that time the
    /// game runs on a thread of its own: do not read or change it from the main thread (timers, signals, input).
    /// Game events you subscribed to are still raised then, on the game's thread, so keep those handlers free of
    /// user-interface calls.
    /// </summary>
    public static bool IsComputingOffline => ((SceneTree)Engine.GetMainLoop()).Paused;

    /// <summary>The in-game screen; exists only while a save is open.</summary>
    public static GameView? FindGameView() => FindNode<GameView>();

    // GameView keeps the loaded game in a private property; this is a direct, typed accessor for it.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Game")]
    static extern GamesByMalcs.Melvor2.Game? GetGame(GameView view);

    /// <summary>The game a view shows (for the loader itself, which keeps the view it found).</summary>
    internal static GamesByMalcs.Melvor2.Game? GameOf(GameView view) => GetGame(view);

    /// <summary>The loaded game (bank, skills, entities...), or null on the main menu.</summary>
    public static GamesByMalcs.Melvor2.Game? CurrentGame
    {
        get
        {
            GameView? view = FindGameView();
            return view == null ? null : GetGame(view);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text.RegularExpressions;

namespace MelvorModLoader;

/// <summary>Plain text log, rewritten on every game start: "MelvorModLoader.log" in the game folder.</summary>
public static class Log
{
    static readonly object Gate = new();
    public static string FilePath { get; private set; } = Path.Combine(Path.GetTempPath(), "MelvorModLoader.log");

    internal static void StartNewSession(string gameRoot)
    {
        // The game folder is the natural place; fall back to the temp folder if it is read-only.
        foreach (string dir in new[] { gameRoot, Path.GetTempPath() })
        {
            try
            {
                string path = Path.Combine(dir, "MelvorModLoader.log");
                File.WriteAllText(path, "");
                FilePath = path;
                return;
            }
            catch { }
        }
    }

    static readonly Regex? Home = HomePattern();

    static Regex? HomePattern()
    {
        string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(path) || Path.GetPathRoot(path) == path) return null;

        // Godot also uses forward slashes on Windows.
        path = Path.TrimEndingDirectorySeparator(path);
        string prefix = OperatingSystem.IsWindows()
            ? Regex.Escape(path.Replace('\\', '/')).Replace("/", @"[\\/]")
            : Regex.Escape(path);

        // Match a whole folder name, including a quoted path or one at the end of a sentence.
        const string boundary = @"(?=$|[\\/\s'""),;:\]]|\.(?=\s|$))";
        var options = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? RegexOptions.IgnoreCase | RegexOptions.CultureInvariant : RegexOptions.None;
        return new Regex(prefix + boundary, options);
    }

    public static void Write(string msg)
    {
        try
        {
            if (Home != null) msg = Home.Replace(msg, OperatingSystem.IsWindows() ? "%USERPROFILE%" : "~");
            lock (Gate) File.AppendAllText(FilePath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n");
        }
        catch { }
    }
}

/// <summary>Starts the game exactly as its own entry point would, then starts the mod loader.</summary>
internal static class Bootstrap
{
    const string GameAssemblyName = "GamesByMalcs.Melvor2";

    public static string LoaderDir = "", GameRoot = "", GameDataDir = "", ModsDir = "";
    public static AssemblyLoadContext Alc = null!;
    static readonly List<string> ProbeDirs = new();

    public static string Version =>
        typeof(Bootstrap).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    // No Godot or game types in this method: they cannot be found until the resolver below is installed.
    public static void Run(nint godotDllHandle, nint outManagedCallbacks, nint unmanagedCallbacks, int unmanagedCallbacksSize)
    {
        Assembly self = typeof(Bootstrap).Assembly;
        LoaderDir = Path.GetDirectoryName(Path.GetFullPath(self.Location))!;
        GameRoot = Path.GetDirectoryName(LoaderDir)!;
        ModsDir = Path.Combine(GameRoot, "mods");
        Log.StartNewSession(GameRoot);
        Log.Write($"Melvor Mod Loader {Version} starting (.NET {System.Environment.Version})");

        GameDataDir = FindGameDataDir();
        Log.Write($"Game data folder: {GameDataDir}");

        Alc = AssemblyLoadContext.GetLoadContext(self)!;
        AddProbeDir(GameDataDir);
        Alc.Resolving += Resolve;

        StartGame(godotDllHandle, outManagedCallbacks, unmanagedCallbacks, unmanagedCallbacksSize);
        Log.Write("Game started");
        StartLoader();
    }

    // The same steps, in the same order, Godot generates as the entry point of every C# game (GodotPlugins.Game.Main),
    // with the game's own assembly registered as the one that holds the game scripts. Godot 4.8 added
    // Marshaling.Initialize: it reads the engine's String/Array memory layout, and without it every string the engine
    // hands to C# is read at the wrong offsets (the game aborts right after the splash screen).
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void StartGame(nint godotDllHandle, nint outManagedCallbacks, nint unmanagedCallbacks, int unmanagedCallbacksSize)
    {
        Godot.NativeInterop.NativeFuncs.Initialize(unmanagedCallbacks, unmanagedCallbacksSize);
        Godot.NativeInterop.Marshaling.Initialize();
        DllImportResolver resolver = new Godot.NativeInterop.GodotDllImportResolver(godotDllHandle).OnResolveDllImport;
        NativeLibrary.SetDllImportResolver(typeof(Godot.GodotObject).Assembly, resolver);
        Godot.Bridge.ManagedCallbacks.Create(outManagedCallbacks);
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(typeof(GamesByMalcs.Melvor2.Game).Assembly);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void StartLoader() => Loader.ScheduleStart();

    static string FindGameDataDir()
    {
        string expected = Path.Combine(GameRoot, "data_GamesByMalcs.Melvor2_windows_x86_64");
        if (File.Exists(Path.Combine(expected, GameAssemblyName + ".dll")))
            return expected;
        foreach (string dir in Directory.GetDirectories(GameRoot, "data_*"))
            if (File.Exists(Path.Combine(dir, GameAssemblyName + ".dll")))
                return dir;
        throw new DirectoryNotFoundException($"The game's data folder was not found ({GameAssemblyName}.dll). The mod loader must be installed into the game folder.");
    }

    public static void AddProbeDir(string dir)
    {
        if (!ProbeDirs.Contains(dir)) ProbeDirs.Add(dir);
    }

    // Called for every assembly our own runtime folder does not contain: the game's libraries and mod dependencies.
    static Assembly? Resolve(AssemblyLoadContext ctx, AssemblyName name)
    {
        foreach (string dir in ProbeDirs)
        {
            string path = Path.Combine(dir, name.Name + ".dll");
            if (File.Exists(path))
                return ctx.LoadFromAssemblyPath(path);
        }
        return null;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
        try
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(path) || Path.GetPathRoot(path) == path) return null;

            path = Path.TrimEndingDirectorySeparator(path);
            var options = OperatingSystem.IsLinux()
                ? RegexOptions.None
                : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            const string boundary = @"(?=$|[\\/\s'""),;:\]]|\.(?=\s|$))";
            if (!OperatingSystem.IsWindows()) return new Regex(Regex.Escape(path) + boundary, options);

            // Proton maps Linux homes to drive paths. Allow spaces in the user name when
            // a separator follows it. Otherwise stop at whitespace to preserve the rest of the message.
            const string protonRoot = @"(?<!\w)[a-z]:[\\/]home[\\/]";
            const string nameInPath = @"[^\\/:""\r\n'(),;\[\]]+(?:'\w+)*(?<!\s)(?=[\\/])";
            const string bareName = @"[^\\/\s:'""),;\]]+(?:'\w+)*";
            const string protonHome = $"{protonRoot}(?:{nameInPath}|{bareName})";

            // Godot also uses forward slashes on Windows.
            string prefix = Regex.Escape(path.Replace('\\', '/')).Replace("/", @"[\\/]");
            return new Regex($"(?<windowsHome>{prefix}){boundary}|{protonHome}", options);
        }
        catch { return null; }
    }

    static string MaskHome(Match match) => match.Groups["windowsHome"].Success ? "%USERPROFILE%" : "~";

    public static void Write(string msg)
    {
        try
        {
            msg ??= "";
            if (Home != null) msg = Home.Replace(msg, MaskHome);
            lock (Gate) File.AppendAllText(FilePath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n");
        }
        catch { }
    }
}

/// <summary>Shared paths, logging, assembly resolution and loader scheduling for platform entry points.</summary>
internal static partial class Bootstrap
{
    const string GameAssemblyName = "GamesByMalcs.Melvor2";

    public static string LoaderDir = "", GameRoot = "", GameDataDir = "", ModsDir = "";
    public static AssemblyLoadContext Alc = null!;
    static readonly List<string> ProbeDirs = new();
    static bool ReuseLoadedAssemblies;

    public static string Version =>
        typeof(Bootstrap).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    // No Godot or game references here: Windows installs its resolver before game initialization.
    static void InitializePaths(string relativeGameRoot)
    {
        LoaderDir = Path.GetDirectoryName(Path.GetFullPath(typeof(Bootstrap).Assembly.Location))!;
        GameRoot = Path.GetFullPath(Path.Combine(LoaderDir, relativeGameRoot));
        ModsDir = Path.Combine(GameRoot, "mods");
        Log.StartNewSession(GameRoot);
        Log.Write($"Melvor Mod Loader {Version} starting (.NET {System.Environment.Version})");
    }

    static void ConfigureGameAssemblies(string gameDataDir, bool reuseLoadedAssemblies = false)
    {
        GameDataDir = gameDataDir;
        Log.Write($"Game data folder: {GameDataDir}");
        Alc = AssemblyLoadContext.GetLoadContext(typeof(Bootstrap).Assembly)!;
        ReuseLoadedAssemblies = reuseLoadedAssemblies;
        AddProbeDir(GameDataDir);
        Alc.Resolving += Resolve;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void StartLoader() => Loader.ScheduleStart();

    public static void AddProbeDir(string dir)
    {
        if (!ProbeDirs.Contains(dir)) ProbeDirs.Add(dir);
    }

    // Called for every assembly our own runtime folder does not contain: the game's libraries and mod dependencies.
    static Assembly? Resolve(AssemblyLoadContext ctx, AssemblyName name)
    {
        // External startup joins an existing game context; reuse its already loaded libraries.
        if (ReuseLoadedAssemblies)
        {
            var shared = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(assembly => AssemblyName.ReferenceMatchesDefinition(name, assembly.GetName()));
            if (shared != null) return shared;
        }
        foreach (string dir in ProbeDirs)
        {
            string path = Path.Combine(dir, name.Name + ".dll");
            if (File.Exists(path))
                return ctx.LoadFromAssemblyPath(path);
        }
        return null;
    }
}

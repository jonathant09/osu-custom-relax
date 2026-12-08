// Checks that a ruleset DLL works in a given osu!lazer version. It loads the DLL the way lazer does (RulesetStore,
// RealmRulesetStore), then JIT-compiles every method in it against that version: a method that uses something this
// version doesn't have fails here, the same way it would fail or crash in lazer.
//
//   dotnet run -c Release --project tools/CompatCheck -p:OsuVersion=2026.1124.0 -- path/to/ruleset.dll
//   dotnet run -c Release --project tools/CompatCheck -p:LazerDir="$env:LOCALAPPDATA\osulazer\current" -- path/to/ruleset.dll
//
// OsuVersion is a version of the osu! packages on NuGet (default in CompatCheck.csproj). LazerDir checks against an
// installed lazer instead, since not every lazer version is on NuGet: its osu! DLLs replace the NuGet ones.

using System.Reflection;
using System.Runtime.CompilerServices;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: CompatCheck <path to ruleset dll>");
    return 2;
}

// lazer's resolver for ruleset dependencies: any loaded assembly whose name appears in the requested name.
AppDomain.CurrentDomain.AssemblyResolve += (_, e) => AppDomain.CurrentDomain.GetAssemblies()
                                                              .Where(a => a.GetName().Name is string name && e.Name!.Contains(name, StringComparison.Ordinal))
                                                              .MaxBy(a => a.GetName().Version);

var problems = new List<string>();
string osuVersion = typeof(Ruleset).Assembly.GetName().Version!.ToString();
// Make sure the bundled rulesets are loaded, as they are in lazer before user rulesets.
_ = typeof(osu.Game.Rulesets.Osu.OsuRuleset);
_ = typeof(osu.Game.Rulesets.Mania.ManiaRuleset);

var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
Console.WriteLine($"{assembly.GetName().Name} on osu! {osuVersion} ({System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription})");

Type[] types;

try
{
    types = assembly.GetTypes();
}
catch (ReflectionTypeLoadException e)
{
    foreach (var ex in e.LoaderExceptions)
        Console.WriteLine($"  FAIL type load: {ex?.Message}");
    return 1;
}

try
{
    var rulesetType = types.First(t => t.IsPublic && t.IsSubclassOf(typeof(Ruleset)));
    var ruleset = (Ruleset)Activator.CreateInstance(rulesetType)!;

    // RealmRulesetStore adds a legacy ruleset only if no ruleset in lazer's database has its online ID yet. Every
    // custom ruleset has -1, so any other custom ruleset already there would keep this one out, without an error.
    if (ruleset is ILegacyRuleset)
        problems.Add("lazer sees it as a legacy ruleset (ILegacyRuleset, e.g. from inheriting OsuRuleset): it won't be added if any other custom ruleset is already in lazer's database");

    string api = ruleset.RulesetAPIVersionSupported;
    if (api != "" && api != Ruleset.CURRENT_RULESET_API_VERSION)
        problems.Add($"RulesetAPIVersionSupported is {api}, this osu! wants {Ruleset.CURRENT_RULESET_API_VERSION}");

    // RealmRulesetStore.testRulesetCompatibility
    ruleset.CreateAllMods().ToList();
    ruleset.CreateIcon();
    ruleset.CreateResourceStore();
    var converter = ruleset.CreateBeatmapConverter(new Beatmap());
    ruleset.CreateBeatmapProcessor(converter.Convert());

    // Things lazer calls once it's running.
    ruleset.CreateSettings();
    ruleset.CreateConfig(null);
    foreach (var mod in ruleset.CreateAllMods())
        osu.Game.Configuration.SettingSourceExtensions.CreateSettingsControls(mod).ToList();
}
catch (Exception e)
{
    problems.Add($"loading like lazer: {e.GetType().Name}: {e.Message}");
}

int compiled = 0, skipped = 0;

foreach (var type in types)
{
    if (type.ContainsGenericParameters)
        continue;

    MethodBase[] methods;

    try
    {
        methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                      .Cast<MethodBase>()
                      .Concat(type.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                      .ToArray();
    }
    catch (Exception e)
    {
        problems.Add($"{type.FullName}: can't list methods: {e.Message}");
        continue;
    }

    foreach (var method in methods)
    {
        if (method.IsAbstract || method.ContainsGenericParameters)
            continue;

        // An override of something this osu! version doesn't have is never called by it.
        if (method is MethodInfo mi && mi.IsVirtual && !mi.Attributes.HasFlag(MethodAttributes.NewSlot) && mi.GetBaseDefinition() == mi)
        {
            skipped++;
            continue;
        }

        try
        {
            RuntimeHelpers.PrepareMethod(method.MethodHandle);
            compiled++;
        }
        catch (Exception e)
        {
            problems.Add($"{type.FullName}.{method.Name}: {e.GetType().Name}: {e.Message}");
        }
    }
}

foreach (string p in problems)
    Console.WriteLine($"  FAIL {p}");

Console.WriteLine(problems.Count == 0
    ? $"  OK: loads, and all {compiled} methods compile{(skipped > 0 ? $" ({skipped} overrides of newer osu! APIs skipped)" : "")}"
    : $"  {problems.Count} problem(s)");

return problems.Count == 0 ? 0 : 1;

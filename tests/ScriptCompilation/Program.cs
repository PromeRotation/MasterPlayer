using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

if (args.Length == 3 && args[0] == "--thundergod-arena")
{
    NativeDungeonArenaExport.RunThunderGod(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--xun-arena")
{
    NativeDungeonArenaExport.RunXun(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--heavy-flight-arena")
{
    NativeDungeonArenaExport.RunHeavyFlight(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--superior-flight-arenas")
{
    NativeDungeonArenaExport.RunSuperiorFlight(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--aegis-arena")
{
    NativeDungeonArenaExport.RunAegis(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--rhalgr-destroyer-arena")
{
    NativeDungeonArenaExport.RunRhalgrDestroyer(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--naldthal-arena")
{
    NativeDungeonArenaExport.RunNaldthal(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--thaliak-data")
{
    NativeDungeonArenaExport.RunThaliak(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--halone-arenas")
{
    NativeDungeonArenaExport.RunHalone(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--azeyma-arenas")
{
    NativeDungeonArenaExport.RunAzeyma(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--arachne-arenas")
{
    NativeDungeonArenaExport.RunArachne(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--irminsul-arenas")
{
    NativeDungeonArenaExport.RunIrminsul(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--ozma-arenas")
{
    NativeDungeonArenaExport.RunOzma(args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--dalriada-spirals")
{
    NativeDungeonArenaExport.RunDalriadaSpirals(args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--criterion-trash-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "criterion-trash");
    return;
}
if (args.Length == 3 && args[0] == "--alliance-standard-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "alliance-standard");
    return;
}
if (args.Length == 3 && args[0] == "--alliance-artillery-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "alliance-artillery");
    return;
}
if (args.Length == 3 && args[0] == "--alliance-next-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "alliance-next");
    return;
}

if (args.Length == 3 && args[0] == "--alliance-trash-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "alliance-trash");
    return;
}

if (args.Length == 3 && args[0] == "--baldesion-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "baldesion");
    return;
}
if (args.Length == 3 && args[0] == "--castrum-lacus-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "castrum-lacus");
    return;
}

if (args.Length == 3 && args[0] == "--dalriada-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "dalriada");
    return;
}

if (args.Length == 3 && args[0] == "--thordan-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "thordan");
    return;
}

if (args.Length == 3 && args[0] == "--quantum-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "quantum");
    return;
}

if (args.Length == 3 && args[0] == "--eureka-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "eureka");
    return;
}

if (args.Length == 3 && args[0] == "--hoh-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "hoh");
    return;
}

if (args.Length == 3 && args[0] == "--carnivale-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "carnivale");
    return;
}

if (args.Length == 3 && args[0] == "--ttokrrone-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "ttokrrone");
    return;
}

if (args.Length == 3 && args[0] == "--treasure-cenote-rooms-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "treasure-cenote-rooms");
    return;
}

if (args.Length == 3 && args[0] == "--treasure-canals-lucky-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "treasure-canals-lucky");
    return;
}

if (args.Length == 3 && args[0] == "--endwalker-quest-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "endwalker-quest");
    return;
}

if (args.Length == 3 && args[0] == "--heavensward-quest-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "heavensward-quest");
    return;
}

if (args.Length == 3 && args[0] == "--labyrinth-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "labyrinth");
    return;
}

if (args.Length == 3 && args[0] == "--doomtrain-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "doomtrain");
    return;
}
if (args.Length == 3 && args[0] == "--four-lords-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "four-lords");
    return;
}
if (args.Length == 3 && args[0] == "--malboro-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "malboro");
    return;
}
if (args.Length == 3 && args[0] == "--mistwake-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "mistwake");
    return;
}
if (args.Length == 3 && args[0] == "--meso-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "meso");
    return;
}
if (args.Length == 3 && args[0] == "--underkeep-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "underkeep");
    return;
}
if (args.Length == 3 && args[0] == "--yuweyawata-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "yuweyawata");
    return;
}
if (args.Length == 3 && args[0] == "--strayborough-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "strayborough");
    return;
}
if (args.Length == 3 && args[0] == "--tender-valley-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "tender-valley");
    return;
}
if (args.Length == 3 && args[0] == "--origenics-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "origenics");
    return;
}
if (args.Length == 3 && args[0] == "--vanguard-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "vanguard");
    return;
}
if (args.Length == 3 && args[0] == "--skydeep-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "skydeep");
    return;
}
if (args.Length == 3 && args[0] == "--worqor-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "worqor");
    return;
}
if (args.Length == 3 && args[0] == "--ihuykatumu-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "ihuykatumu");
    return;
}
if (args.Length == 3 && args[0] == "--aetherfont-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "aetherfont");
    return;
}
if (args.Length == 3 && args[0] == "--lapis-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "lapis");
    return;
}
if (args.Length == 3 && args[0] == "--troia-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "troia");
    return;
}
if (args.Length == 3 && args[0] == "--alzadaal-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "alzadaal");
    return;
}
if (args.Length == 3 && args[0] == "--deadends-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "deadends");
    return;
}
if (args.Length == 3 && args[0] == "--aitiascope-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "aitiascope");
    return;
}
if (args.Length == 3 && args[0] == "--ktisis-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "ktisis");
    return;
}
if (args.Length == 3 && args[0] == "--vanaspati-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "vanaspati");
    return;
}
if (args.Length == 3 && args[0] == "--babil-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "babil");
    return;
}
if (args.Length == 3 && args[0] == "--zot-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "zot");
    return;
}
if (args.Length == 3 && args[0] == "--paglthan-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "paglthan");
    return;
}
if (args.Length == 3 && args[0] == "--heroes-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "heroes");
    return;
}
if (args.Length == 3 && args[0] == "--anamnesis-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "anamnesis");
    return;
}
if (args.Length == 3 && args[0] == "--anyder-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "anyder");
    return;
}
if (args.Length == 3 && args[0] == "--twinning-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "twinning");
    return;
}
if (args.Length == 3 && args[0] == "--amaurot-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "amaurot");
    return;
}
if (args.Length == 3 && args[0] == "--mt-gulg-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "mt-gulg");
    return;
}
if (args.Length == 3 && args[0] == "--malikah-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "malikah");
    return;
}
if (args.Length == 3 && args[0] == "--qitana-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "qitana");
    return;
}
if (args.Length == 3 && args[0] == "--dohn-mheg-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "dohn-mheg");
    return;
}
if (args.Length == 3 && args[0] == "--holminster-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "holminster");
    return;
}
if (args.Length == 3 && args[0] == "--ghimlyt-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "ghimlyt");
    return;
}
if (args.Length == 3 && args[0] is "--castrum-arenas" or "--praetorium-arenas" or "--pharos-arenas" or "--snowcloak-arenas" or "--keeper-arenas" or "--sohm-al-arenas" or "--aery-arenas" or "--vault-arenas" or "--gubal-arenas" or "--arf-arenas" or "--arf-trash-arenas" or "--fractal-arenas" or "--arboretum-arenas" or "--antitower-arenas" or "--sohr-khai-arenas" or "--xelphatol-arenas" or "--baelsar-arenas" or "--sirensong-arenas" or "--shisui-arenas" or "--bardam-arenas" or "--abania-arenas" or "--ala-mhigo-arenas" or "--burn-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], args[0][2..^7]);
    return;
}
if (args.Length == 3 && args[0] == "--brayflox-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--stonevigil-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "stonevigil");
    return;
}
if (args.Length == 3 && args[0] == "--dzemael-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "dzemael");
    return;
}
if (args.Length == 3 && args[0] == "--aurum-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "aurum");
    return;
}

if (args.Length == 3 && args[0] == "--delubrum-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "delubrum");
    return;
}
if (args.Length == 3 && args[0] == "--bmr-inventory")
{
    BmrSourceInventory.Run(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--bmr-arenas")
{
    BmrSourceInventory.ExportArenas(args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--queen-arenas")
{
    NativeDungeonArenaExport.Run(args[1], args[2], "queen");
    return;
}
if (args.Length != 2 && !(args.Length == 3 && (args[2] is "--scripts-only" or "--pt99-targeting" or "--palace" or "--native-dungeons" or "--catalog-replay" or "--pilgrims-replay"
    || args[2].StartsWith("--native-replay="))))
    throw new ArgumentException("Usage: <MasterPlayer repository> <compiled MasterPlayer.dll> [--scripts-only|--pt99-targeting|--palace|--native-dungeons|--catalog-replay|--pilgrims-replay|--native-replay=Name1,Name2]");
var pt99Only = args.Length == 3 && args[2] == "--pt99-targeting";
var palaceOnly = args.Length == 3 && args[2] == "--palace";
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Append(Path.GetFullPath(args[1])).Distinct(StringComparer.OrdinalIgnoreCase)
    .Select(p => MetadataReference.CreateFromFile(p)).ToArray();
var count = 0;
// Built-in entries live in each preset area: Presets/<area>/Entries.
var nativeReplayOnly = args.Any(a => a.StartsWith("--native-replay="));
var skipCompilation = nativeReplayOnly || args.Contains("--catalog-replay") || args.Contains("--pilgrims-replay");
foreach (var file in Directory.EnumerateDirectories(Path.Combine(args[0], "Presets"), "Entries", SearchOption.AllDirectories)
    .SelectMany(d => Directory.EnumerateFiles(d, "*.cs"))
    .Where(f => !skipCompilation && (!pt99Only || Path.GetFileName(f) == "PilgrimsTraverse99.cs")
        && (!palaceOnly || Path.GetFileName(f) == "Palace151To200.cs")))
{
    var compilation = CSharpCompilation.Create($"ScriptSmoke{++count}",
        [CSharpSyntaxTree.ParseText(File.ReadAllText(file), new(LanguageVersion.Latest), file)], references,
        new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));
    using var stream = new MemoryStream();
    var result = compilation.Emit(stream);
    if (!result.Success) throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    Console.WriteLine($"PASS independent script compilation: {Path.GetRelativePath(args[0], file)}");
}
var expectedCount = ScriptCatalogRegression.BUILT_IN_COUNT;
if (pt99Only || palaceOnly) expectedCount = 1;
if (skipCompilation) expectedCount = 0;
if (count != expectedCount) throw new InvalidOperationException($"Unexpected built-in script count: {count}.");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1]))!, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
if (palaceOnly) PalaceScriptRegression.Run(args[1]);
else if (pt99Only) Pt99TargetControlRegression.Run(args[1]);
else ScriptCatalogRegression.Run(args[1], references, args.Length == 3,
    args.Contains("--native-dungeons") || nativeReplayOnly);

using System.Numerics;
using System.Reflection;
using BossMod.RebornUI;

// Actual shipped RebornMaterial DLL, pure color-role calculation. No game or
// Dalamud state, no plugin activation or simulated rendering.
if (args.Length is not (1 or 3))
    throw new ArgumentException("Pass built RebornMaterial DLL; optionally built BMR DLL and Dalamud dependency folder for the actual configuration roundtrip.");
var asm = Assembly.LoadFrom(Path.GetFullPath(args[0]));
var math = asm.GetType("RebornMaterial.M3ColorMath", true)!;
var scheme = asm.GetType("RebornMaterial.M3Scheme", true)!;
var fromRgb = math.GetMethod("FromRgb", [typeof(uint)])!;
var fromSeed = scheme.GetMethod("FromSeed", [typeof(Vector4), typeof(bool), typeof(float)])!;
var contrastRatio = math.GetMethod("ContrastRatio", [typeof(Vector4), typeof(Vector4)])!;
var pairs = new (string Fore, string Back)[]
{
    ("OnSurface", "SurfaceContainerHighest"), ("OnSurfaceVariant", "SurfaceContainerHighest"),
    ("Primary", "SurfaceContainerHighest"), ("OnPrimary", "Primary"),
    ("OnSecondaryContainer", "SecondaryContainer"), ("Tertiary", "SurfaceContainerHighest"),
    ("OnTertiary", "Tertiary"), ("Error", "SurfaceContainerHighest"),
};
var seeds = new (string Name, uint Seed)[]
{
    ("Default", 0x5BA7B7), ("Ocean", 0x2F6DB5), ("Teal", 0x00897B), ("Forest", 0x3E8E41),
    ("Amber", 0xC98A00), ("Violet", 0x7E57C2), ("Crimson", 0xB0201F), ("Graphite", 0x474A51),
    ("IceCrystal", IceCrystalTheme.SeedRgb),
};
var count=0;
var overallMin=float.MaxValue;
foreach (var entry in seeds)
foreach (var light in new[]{false,true})
foreach (var contrast in new[]{0f, .1f, 1f})
{
    var seed = (Vector4)fromRgb.Invoke(null, [entry.Seed])!;
    var palette = fromSeed.Invoke(null, [seed, light, contrast])!;
    Vector4 Role(string role) => (Vector4)scheme.GetProperty(role)!.GetValue(palette)!;
    float min = float.MaxValue;
    foreach (var pair in pairs)
    {
        var ratio=(float)contrastRatio.Invoke(null,[Role(pair.Fore),Role(pair.Back)])!;
        if (!float.IsFinite(ratio) || ratio < 4.5f)
            throw new Exception($"{entry.Name}/{light}/{contrast} {pair.Fore}/{pair.Back} contrast {ratio:F2}");
        min=Math.Min(min,ratio);
        overallMin=Math.Min(overallMin,ratio);
        ++count;
    }
    if(entry.Name=="IceCrystal")
        Console.WriteLine($"{entry.Name}/{(light ? "light" : "dark")}/{contrast:F1} minimum contrast {min:F2}:1; primary {Role("Primary")} tertiary {Role("Tertiary")}");
}
Console.WriteLine($"PASS: {count} actual Material DLL color-role contrast ratios, 9 seeds x 2 modes x 3 contrast settings x 8 pairs, minimum {overallMin:F2}:1. Opaque color roles only; custom transparent backgrounds not guaranteed.");


// Actual BMR configuration loader and serializer, no game state and no user's
// files. The default field applies only where the old JSON omitted AccentColor;
// the existing native stored-field mechanism preserves explicit values.
if (args.Length == 3)
{
    var roots = new[] { Path.GetDirectoryName(Path.GetFullPath(args[1]))!, Path.GetFullPath(args[2]) };
    System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (_, name) =>
    {
        foreach (var dir in roots)
        {
            var file = Path.Combine(dir, name.Name + ".dll");
            if (File.Exists(file))
                return System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
        }
        return null;
    };
    var bmr = Assembly.LoadFrom(Path.GetFullPath(args[1]));
    var cfgType = bmr.GetType("BossMod.RebornUI.InterfaceConfig", true)!;
    var rootType = bmr.GetType("BossMod.ConfigRoot", true)!;
    var configField = cfgType.GetField("AccentColor")!;
    var colorType = configField.FieldType;
    const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    var register = rootType.GetMethod("RegisterNode", privateInstance)!;
    var load = rootType.GetMethod("LoadStandard", privateInstance)!;
    var save = rootType.GetMethod("Save", privateInstance)!;
    var serialize = rootType.GetMethod("Serialize", privateInstance)!;
    string Json(string fields) => "{\"Format\":1,\"Nodes\":{\"interface\":{\"Version\":1,\"Values\":{" + fields + "}}},\"Profiles\":{}}";
    (object Root, object Node) Build(string json)
    {
        var root = Activator.CreateInstance(rootType)!;
        var node = Activator.CreateInstance(cfgType)!;
        register.Invoke(root, [cfgType, node, Activator.CreateInstance(cfgType)!]);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var problems = new List<string>();
        load.Invoke(root, [document.RootElement, "synthetic-config-not-a-file", problems]);
        if (problems.Count != 0)
            throw new Exception(string.Join("; ", problems));
        return (root, node);
    }
    uint Rgba(object node) => (uint)colorType.GetMethod("ToRGBA")!.Invoke(configField.GetValue(node), null)!;
    bool Light(object node) => (bool)asm.GetType("RebornMaterial.IM3Settings", true)!.GetProperty("UiLightTheme")!.GetValue(node)!;
    float Text(object node) => (float)cfgType.GetField("TextScale")!.GetValue(node)!;

    var blank = Build(Json(""));
    if (Rgba(blank.Node) != IceCrystalTheme.SeedRgba || Light(blank.Node)) throw new Exception("new/default special dark");
    var legacy = Build(Json("\"TextScale\":1.25"));
    if (Rgba(legacy.Node) != IceCrystalTheme.SeedRgba || Text(legacy.Node) != 1.25f) throw new Exception("untouched legacy theme inherits new default; other value preserved");
    var explicitOld = Build(Json("\"AccentColor\":\"#5BA7B7FF\",\"IceCrystalLight\":true"));
    if (Rgba(explicitOld.Node) != 0x5BA7B7FF || Light(explicitOld.Node)) throw new Exception("explicit old default preserved, special preference remains inactive");
    var custom = Build(Json("\"AccentColor\":\"#112233FF\""));
    if (Rgba(custom.Node) != 0x112233FF) throw new Exception("custom color preserved");
    var specialLight = Build(Json("\"IceCrystalLight\":true"));
    if (!Light(specialLight.Node)) throw new Exception("special light preference preserved");
    configField.SetValue(legacy.Node, colorType.GetMethod("FromRGBA")!.Invoke(null, [0x5BA7B7FFu]));
    rootType.GetMethod("MarkChanged")!.Invoke(legacy.Root, [legacy.Node]);
    save.Invoke(legacy.Root, null);
    var persisted = (byte[])serialize.Invoke(legacy.Root, null)!;
    var reopened = Build(System.Text.Encoding.UTF8.GetString(persisted));
    if (Rgba(reopened.Node) != 0x5BA7B7FF || Text(reopened.Node) != 1.25f) throw new Exception("user choice survives actual config save/reload");
    Console.WriteLine("PASS: actual BMR ConfigRoot six synthetic default/migration/explicit-custom/light/save-reopen cases. No on-disk user settings accessed.");
}

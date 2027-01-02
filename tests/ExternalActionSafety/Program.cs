using System.Text.Json.Nodes;
using System.Text.Json;
using System.Text;
using BossMod;
using BossMod.AI;

var count = 0;
void Check<T>(T expected, T actual, string name)
{
    ++count;
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{name}: expected {expected}, got {actual}");
}

Check(true, ExternalActionGuard.IsOwnActor(7, 7, false), "own living actor");
Check(false, ExternalActionGuard.IsOwnActor(0, 0, false), "zero actor");
Check(false, ExternalActionGuard.IsOwnActor(7, 0, false), "missing own actor");
Check(false, ExternalActionGuard.IsOwnActor(8, 7, false), "different actor");
Check(false, ExternalActionGuard.IsOwnActor(7, 7, true), "dead actor");
for (int i = 0; i < 8; ++i)
{
    bool enabled = (i & 1) != 0, avoid = (i & 2) != 0, ai = (i & 4) != 0;
    Check(ai || (enabled && avoid), ExternalActionGuard.GazeEnabled(enabled, avoid, ai), $"gaze gates {i}");
}

Check(0, ExternalActionGuard.Evaluate(false,false,false,0,0,false,false), "no veto");
Check(1, ExternalActionGuard.Evaluate(true,true,true,2,1,true,true), "gaze first");
Check(2, ExternalActionGuard.Evaluate(false,true,true,2,1,true,true), "pyretic second");
Check(3, ExternalActionGuard.Evaluate(false,false,true,2,10,true,true), "cast hold third");
Check(3, ExternalActionGuard.Evaluate(false,false,false,2,1,true,true), "cast too long");
Check(4, ExternalActionGuard.Evaluate(false,false,true,0,1,true,true), "forbidden target fourth");
Check(5, ExternalActionGuard.Evaluate(false,false,false,1,2,false,true), "action predicate fifth");
Check(0, ExternalActionGuard.Evaluate(false,false,true,0,0,false,false), "instant not cast hold");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,1,false,false), "equal duration");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,float.PositiveInfinity,false,false), "unlimited duration");
Check(0, ExternalActionGuard.Evaluate(false,false,true,float.NaN,0,false,false), "unknown duration");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,-1,false,false), "invalid limit");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,float.NaN,false,false), "unknown limit");
Console.WriteLine($"Passed {count} isolated read-only action safety checks.");

var eligible = new ExternalMovementEligibility(true,true,true,true,true,true,true,true,true);
Check(true, eligible.Allowed, "all gate conditions");
Check(false, default(ExternalMovementEligibility).Allowed, "unknown state");
Check(false, (eligible with { FrameworkThread = false }).Allowed, "wrong thread");
Check(false, (eligible with { WorldAllowed = false }).Allowed, "world restriction");
Check(false, (eligible with { NativePreferenceIdle = false }).Allowed, "native or external mode change");
Check(false, (eligible with { ExternalPathInactive = false }).Allowed, "external navigation");
Check(false, (eligible with { ManualInputIdle = false }).Allowed, "manual input");
Check(false, (eligible with { NoPreset = false }).Allowed, "preset takeover");
Check(false, (eligible with { NoCompetingHint = false }).Allowed, "competing plan/preset hint");
Check(false, (eligible with { ValidActorAndTerritory = false }).Allowed, "invalid actor/world");
Check(false, (eligible with { IdentityAndModeMatch = false }).Allowed, "identity or mode change");
var lease = new ExternalMovementLease();
var owner = Guid.NewGuid();
var stranger = Guid.NewGuid();
Check(false, lease.TryClaim(Guid.Empty, 1000), "empty claim");
Check(true, lease.TryClaim(owner, 1000), "first claim");
Check(false, lease.TryClaim(stranger, 1000), "second claimant");
Check(false, lease.OwnedBy(stranger), "foreign stop denied");
Check(false, lease.Refresh(stranger, 1200), "foreign heartbeat");
Check(true, lease.Live(2499), "strict TTL before boundary");
Check(false, lease.Live(2500), "strict TTL boundary");
Check(true, lease.Refresh(owner, 2499), "owner refresh");
Check(true, lease.Live(3998), "updated TTL");
Check(false, lease.Refresh(owner, 3999), "expired refresh denied");
Check(false, lease.TryClaim(stranger, 4000), "expired behavior must be released first");
lease.Clear();
Check(false, lease.OwnedBy(owner), "release invalidates owner");
Check(true, lease.TryClaim(stranger, 4100), "new claimant after release");
Check(false, lease.Refresh(owner, 4500), "stale claimant");
Check(false, lease.Live(4099), "backwards clock denied");
Console.WriteLine($"Passed {count} combined action and lease policy checks.");

// Exercise both configuration IPC paths against one tracked native-field backend.
var nativeValues = new Dictionary<string,bool>(StringComparer.Ordinal) { ["AllowActions"] = false, ["ManualTarget2"] = true, ["UseObstacleMaps"] = true };
var persisted = new Dictionary<string,bool>(nativeValues, StringComparer.Ordinal);
var temporary = new Dictionary<string,(bool original, bool value)>(StringComparer.Ordinal);
var calls = 0;
var invokedField = "";
List<string> Native(List<string> requestArgs, bool save, bool transient)
{
    ++calls;
    invokedField = requestArgs.Count > 1 ? requestArgs[1] : "";
    if (requestArgs.Count < 2 || requestArgs[0] != "AIConfig" || !nativeValues.TryGetValue(requestArgs[1], out var current)) return ["unknown"];
    if (requestArgs.Count == 2) return transient ? ["missing value"] : [current.ToString()];
    if (requestArgs.Count != 3 || !bool.TryParse(requestArgs[2], out var value)) return ["invalid"];
    if (transient)
    {
        var original = temporary.TryGetValue(requestArgs[1], out var previous) ? previous.original : current;
        temporary[requestArgs[1]] = (original, value);
    }
    else
    {
        temporary.Remove(requestArgs[1]);
        if (save) persisted[requestArgs[1]] = value;
    }
    nativeValues[requestArgs[1]] = value;
    return [];
}
List<string> Query(List<string> requestArgs, bool save = false, bool transient = false) =>
    LegacyAiConfigurationAliases.Invoke(requestArgs, transient, mapped => Native(mapped, save, transient));
string Read(string field) => Query(["AIConfig", field])[0];
Check("True", Read("ForbidActions"), "alias inverse read defaults to no actions");
Check("AllowActions", invokedField, "maps the exact legacy field");
Check("True", Read("ManualTarget"), "alias direct manual target");
Check("False", Read("DisableObstacleMaps"), "alias inverse obstacle maps");
var request = new List<string> { "AIConfig", "ForbidActions", "False" };
Check(0, Query(request, save:true).Count, "write legacy false");
Check("ForbidActions", request[1], "does not mutate caller arguments");
Check("False", request[2], "does not mutate caller value");
Check(true, persisted["AllowActions"], "persistent native write reverses");
Check("False", Read("ForbidActions"), "legacy write reflected");
Check("True", Read("AllowActions"), "native field reflects legacy write");
Check(0, Query(["AIConfig","ForbidActions","True"], transient:true).Count, "transient inverse write");
Check(false, nativeValues["AllowActions"], "transient guard disables actions");
Check(true, persisted["AllowActions"], "transient does not persist");
Check(0, Query(["AIConfig","AllowActions","True"], transient:true).Count, "native and legacy share same transient field");
Check((true,true), temporary["AllowActions"], "retains original native value across aliases");
Check(0, Query(["AIConfig","ManualTarget","False"], save:true).Count, "direct alias native write");
Check(false, persisted["ManualTarget2"], "manual target same polarity");
Check(0, Query(["AIConfig","DisableObstacleMaps","True"], transient:true).Count, "obstacle maps transient inverted");
Check(false, nativeValues["UseObstacleMaps"], "obstacle maps live value");
Check(true, persisted["UseObstacleMaps"], "obstacle maps persistent state unchanged");
Check(0, Query(["AIConfig","UseObstacleMaps","True"], save:true).Count, "user native write wins over alias temporary");
Check(false, temporary.ContainsKey("UseObstacleMaps"), "native write releases temporary receipt");
var before = calls;
Check(true, Query(["AIConfig","ForbidActions","garbage"], transient:true).Count > 0, "invalid alias value fails closed");
Check(before, calls, "bad value never reaches native setter");
Check(true, Query(["AIConfig","ManualTarget"], transient:true).Count > 0, "missing transient value rejected");
Check(before, calls, "missing value never reaches native setter");
Check(true, Query(["AIConfig","MinDistance","3"], save:true).Count > 0, "legacy min range cannot overwrite per-role distances");
Check(true, Query(["AIConfig","MaxDistanceToTarget","3"], transient:true).Count > 0, "legacy max range cannot overwrite per-role distances");
Check(before, calls, "legacy distances never reach native setter");
Check("unknown", Query(["AIConfig","ForbidAction"])[0], "similar unknown field not aliased");
Check("ForbidAction", invokedField, "exact-only legacy mapping");
Check("unknown", Query(["OtherConfig","ForbidActions"])[0], "same field outside AIConfig passes through");
Check("unknown", LegacyAiConfigurationAliases.Invoke(["AIConfig","ForbidActions"],false,_ => ["unknown"])[0], "native read failure preserved");
Check(true, LegacyAiConfigurationAliases.Invoke(["AIConfig","ForbidActions"],false,_ => []).Count > 0, "empty native read cannot fake success");
Console.WriteLine($"Passed {count} combined action, lease and config-alias checks.");


// .35 canonical API returns lowercase; only legacy exact typed fields are
// normalized. Alias reads still invert the actual returned value.
foreach (var field in new[] { "DrawUI", "ShowDTR", "EchoToChat", "ForbidMovement", "ForbidAIMovementMounted", "FollowDuringCombat", "FollowDuringActiveBossModule", "FollowOutOfCombat", "FocusTargetMaster", "FollowTarget", "FollowRSRDesiredPositional", "UseObstacleMaps", "UseNavReborn", "BroadcastToSlaves", "AllowActions", "ManualTarget2", "AutoAFK" })
{
    Check("True", LegacyAiConfigurationAliases.Invoke(["AIConfig",field],false,_ => ["true"])[0], field + " uppercase read");
    Check("False", LegacyAiConfigurationAliases.Invoke(["AIConfig",field],false,_ => ["false"])[0], field + " lowercase false");
    Check("unknown", LegacyAiConfigurationAliases.Invoke(["AIConfig",field],false,_ => ["unknown"])[0], field + " error untouched");
}
Check("true", LegacyAiConfigurationAliases.Invoke(["AIConfig","PresetName"],false,_ => ["true"])[0], "string field not coerced");
Check("false", LegacyAiConfigurationAliases.Invoke(["OtherConfig","ForbidMovement"],false,_ => ["false"])[0], "other config not changed");
Check("False", LegacyAiConfigurationAliases.Invoke(["AIConfig","ForbidActions"],false,_ => ["true"])[0], "inverse lower-case actual read");
Check(0, LegacyAiConfigurationAliases.Invoke(["AIConfig","ForbidMovement","True"],true,_ => []).Count, "transient success preserved");

JsonObject Adapt(string text)
{
    var payload = JsonNode.Parse("{\"BossMod.AI.AIConfig\":" + text + ",\"BossMod.Unrelated\":{\"Keep\":true}}")!;
    LegacyAiConfigImport.Adapt(payload);
    Check(true, payload["BossMod.Unrelated"]!["Keep"]!.GetValue<bool>(), "unrelated node unchanged");
    return payload[LegacyAiConfigImport.Node]!.AsObject();
}
foreach (var forbid in new[] { "true", "false", "null", "\"invalid\"" })
    Check(false, Adapt("{\"ForbidActions\":" + forbid + "}")["AllowActions"]!.GetValue<bool>(), "old fork action permission fail closed " + forbid);
Check(true, Adapt("""{"AllowActions":true,"ForbidActions":true}""")["AllowActions"]!.GetValue<bool>(), "explicit modern permission retained");
Check(false, Adapt("""{"AllowActions":false,"ForbidActions":false}""")["AllowActions"]!.GetValue<bool>(), "explicit modern block retained");
Check(false, Adapt("""{"ManualTarget":false}""")["ManualTarget2"]!.GetValue<bool>(), "explicit legacy manual target false");
Check(true, Adapt("""{"ManualTarget":true}""")["ManualTarget2"]!.GetValue<bool>(), "explicit legacy manual target true");
Check(true, Adapt("""{"ManualTarget":false,"ManualTarget2":true}""")["ManualTarget2"]!.GetValue<bool>(), "modern target wins");
Check(false, Adapt("""{"DisableObstacleMaps":true}""")["UseObstacleMaps"]!.GetValue<bool>(), "legacy obstacle inversion");
Check(true, Adapt("""{"DisableObstacleMaps":false}""")["UseObstacleMaps"]!.GetValue<bool>(), "legacy obstacle enable");
Check(false, Adapt("""{"DisableObstacleMaps":false,"UseObstacleMaps":false}""")["UseObstacleMaps"]!.GetValue<bool>(), "modern obstacle wins");
Check(false, Adapt("""{"ManualTarget":"true"}""").ContainsKey("ManualTarget2"), "invalid legacy manual remains default");
Check(false, Adapt("""{"DistanceThresholds":{"Tank":{"Minimum":1,"Maximum":3}}}""").ContainsKey("AllowActions"), "absent old field leaves new default");
var distance = Adapt("""{"ForbidActions":false,"DistanceThresholds":{"Tank":{"Minimum":1,"Maximum":3},"Ranged":{"Minimum":4,"Maximum":15}},"MinDistance":1.5,"MaxDistanceToTarget":2.6}""");
Check(15, distance["DistanceThresholds"]!["Ranged"]!["Maximum"]!.GetValue<int>(), "explicit per-role distance retained");
Check(2.6, distance["MaxDistanceToTarget"]!.GetValue<double>(), "legacy distance retained for native importer");

var originalPayload = """{"Version":11,"Payload":{"BossMod.AI.AIConfig":{"ForbidActions":false,"ManualTarget":true,"MinDistance":1,"MaxDistanceToTarget":2.6}}}""";
var oldFile = Encoding.UTF8.GetBytes(originalPayload);
var rootNode = JsonNode.Parse(originalPayload)!;
LegacyAiConfigImport.Adapt(rootNode["Payload"]!);
var adapted = rootNode["Payload"]![LegacyAiConfigImport.Node]!;
var standardFixture = new JsonObject { ["Format"] = 1, ["Nodes"] = new JsonObject {
    ["ai"] = new JsonObject { ["Version"] = 1, ["Values"] = new JsonObject {
        ["AllowActions"] = adapted["AllowActions"]!.DeepClone(),
        ["ManualTarget2"] = adapted["ManualTarget2"]!.DeepClone()
    } } }, ["Profiles"] = new JsonObject() };
var directory = Path.Combine(Path.GetTempPath(), "bmr35-synthetic-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
try
{
    var path = Path.Combine(directory, "settings.json");
    File.WriteAllBytes(path, oldFile);
    ConfigFiles.KeepPreStandardCopy(path);
    Check(true, File.ReadAllBytes(ConfigFiles.PreStandardPath(path)).SequenceEqual(oldFile), "pre-standard copy exact legacy bytes");
    var standardFile = Encoding.UTF8.GetBytes(standardFixture.ToJsonString());
    ConfigFiles.WriteAtomic(path, standardFile);
    Check(true, File.ReadAllBytes(path).SequenceEqual(standardFile), "synthetic standard export bytes");
    Check(true, File.ReadAllBytes(ConfigFiles.BackupPath(path)).SequenceEqual(oldFile), "atomic backup exact legacy bytes");
    Check(true, File.ReadAllBytes(ConfigFiles.StandardCopyPath(path)).SequenceEqual(standardFile), "standard copy exact bytes");
    var reload = JsonNode.Parse(File.ReadAllText(path))!;
    Check(false, reload["Nodes"]!["ai"]!["Values"]!["AllowActions"]!.GetValue<bool>(), "standard reimport explicit fail-closed action value");
    Check(true, reload["Nodes"]!["ai"]!["Values"]!["ManualTarget2"]!.GetValue<bool>(), "standard reimport explicit manual value");
    File.WriteAllBytes(path, oldFile);
    var downgraded = ConfigFiles.RecoverFromDowngrade(path, text => JsonNode.Parse(text)!["Format"] is not null);
    Check(true, downgraded != null && File.ReadAllBytes(downgraded).SequenceEqual(oldFile), "downgrade recovery saves older source");
    Check(true, File.ReadAllBytes(path).SequenceEqual(standardFile), "downgrade recovery restores last standard copy");
    Check(true, File.ReadAllBytes(ConfigFiles.PreStandardPath(path)).SequenceEqual(oldFile), "original pre-standard copy remains unchanged");
}
finally
{
    Directory.Delete(directory, recursive: true);
}
Console.WriteLine($"Passed {count} combined action, lease, config alias, legacy migration and synthetic file roundtrip checks.");

Check(true, IndependentIdentity.Conflicts(["BossModReborn"]), "stock installed disabled or loaded");
Check(true, IndependentIdentity.Conflicts(["bossmodreborn", "XaiverBossModReborn"]), "both installed regardless load order");
Check(true, IndependentIdentity.Conflicts(null), "missing list fails closed");
Check(false, IndependentIdentity.Conflicts(["XaiverBossModReborn", "Other"]), "independent alone");
Check("XaiverBossModReborn.AI.ExternalMovement.Version", IndependentIdentity.Ipc("AI.ExternalMovement.Version"), "separate IPC");
var migrationRoot = Path.Combine(Path.GetTempPath(), "xbmr-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(migrationRoot);
try
{
    var oldConfig = Path.Combine(migrationRoot, "BossModReborn.json");
    var oldDir = Path.Combine(migrationRoot, "BossModReborn");
    var forkConfig = Path.Combine(migrationRoot, "XaiverBossModReborn.json");
    var forkDir = Path.Combine(migrationRoot, "XaiverBossModReborn");
    Check(false, IndependentConfigMigration.CopyIfAbsent(forkConfig, forkDir), "clean install no source");
    Directory.CreateDirectory(Path.Combine(oldDir, "autorot", "presets"));
    Directory.CreateDirectory(Path.Combine(oldDir, "autorot", "plans"));
    Directory.CreateDirectory(Path.Combine(oldDir, "replays"));
    File.WriteAllText(Path.Combine(oldDir, "autorot", "presets", "named.json"), "preset");
    File.WriteAllText(Path.Combine(oldDir, "autorot", "plans", "named.json"), "plan");
    File.WriteAllText(Path.Combine(oldDir, "replays", "private.log"), "not migrated");
    File.WriteAllText(oldConfig, "[broken");
    try { IndependentConfigMigration.CopyIfAbsent(forkConfig, forkDir); Check(false,true,"reject invalid JSON"); }
    catch (JsonException) { Check(false, File.Exists(forkConfig), "invalid source does not create target"); }
    File.WriteAllText(oldConfig, """{"Payload":{"Keep":true}}""");
    var oldBytes = File.ReadAllBytes(oldConfig);
    Check(true, IndependentConfigMigration.CopyIfAbsent(forkConfig, forkDir), "copy once");
    Check(true, oldBytes.SequenceEqual(File.ReadAllBytes(forkConfig)), "fork exact bytes");
    Check(true, oldBytes.SequenceEqual(File.ReadAllBytes(oldConfig)), "stock exact untouched bytes");
    Check("preset", File.ReadAllText(Path.Combine(forkDir, "autorot", "presets", "named.json")), "preset copied");
    Check("plan", File.ReadAllText(Path.Combine(forkDir, "autorot", "plans", "named.json")), "plan copied");
    Check(false, Directory.Exists(Path.Combine(forkDir, "replays")), "private replay excluded");
    File.WriteAllText(forkConfig, """{"Fork":true}""");
    File.WriteAllText(oldConfig, """{"Stock":true}""");
    File.WriteAllText(Path.Combine(forkDir, "autorot", "plans", "named.json"), "fork plan");
    Check(false, IndependentConfigMigration.CopyIfAbsent(forkConfig, forkDir), "existing fork never overwritten");
    Check("""{"Fork":true}""", File.ReadAllText(forkConfig), "fork config remains");
    Check("""{"Stock":true}""", File.ReadAllText(oldConfig), "stock remains");
    Check("fork plan", File.ReadAllText(Path.Combine(forkDir, "autorot", "plans", "named.json")), "fork plan remains");
    try { IndependentConfigMigration.CopyIfAbsent(oldConfig, oldDir); Check(false,true,"reject stock destination"); }
    catch (InvalidOperationException) { Check(true, File.Exists(oldConfig), "stock destination rejected"); }
}
finally { Directory.Delete(migrationRoot, true); }
Console.WriteLine($"Passed {count} combined checks including independent identity, conflict and copy-only migration.");

var fontGate = new ChineseFontWarmup();
fontGate.Begin(1, 17, 1, 1, 100);
Check(false, fontGate.CanDraw, "Chinese UI waits for prewarm");
fontGate.Observe(false, 120);
Check(false, fontGate.CanDraw, "nearest/incorrect glyph font not displayed");
fontGate.Observe(true, 130);
Check(false, fontGate.CanDraw, "first exact frame not sufficient");
fontGate.Observe(false, 140);
fontGate.Observe(true, 150);
Check(false, fontGate.CanDraw, "unstable exact frame resets readiness");
fontGate.Observe(true, 160);
Check(true, fontGate.Stable, "two exact frames ready");
fontGate.Begin(1, 17, 1, 1, 200);
Check(true, fontGate.CanDraw, "same settings do not rewarm on each window opening");
fontGate.Begin(1, 17, 1, 1.25f, 210);
Check(false, fontGate.CanDraw, "DPI changes legitimately rewarm");
fontGate.Observe(false, 5209);
Check(false, fontGate.CanDraw, "bounded timeout not early");
fontGate.Observe(false, 5210);
Check(false, fontGate.CanDraw, "timeout keeps unstable M3 content offscreen");
Check(true, fontGate.TimedOut, "recovery panel available");
fontGate.AllowManualFallback();
Check(true, fontGate.CanDraw, "explicit temporary fallback preserves accessibility");
Check(true, fontGate.TimedOut, "timeout distinguished from exact readiness");
fontGate.Begin(2, 17, 1, 1.25f, 5300);
Check(false, fontGate.CanDraw, "language generation changes rewarm");
fontGate.Reset();
Check(false, fontGate.CanDraw, "font atlas reset not ready");
fontGate.MarkFailure();
Check(false, fontGate.CanDraw, "failed font preparation does not automatically show resizing content");
fontGate.AllowManualFallback();
Check(true, fontGate.CanDraw, "explicit recovery remains available");
Check(false, fontGate.Stable, "failed preparation is not exact font readiness");
Check(17, ChineseFontWarmup.PixelKey(16.8f), "M3 size rounding");
Check(1, ChineseFontWarmup.PixelKey(float.NaN), "invalid pixel size safe");
Check(256, ChineseFontWarmup.PixelKey(1000), "size clamped to library limit");
Check(21f, ChineseFontWarmup.RolePx(19f, 21f/19f), "effective role size excludes additional DPI");
var warm = new ChineseFontWarmup();
warm.Begin(1,17,1.1f,1.5f,0);warm.Observe(true,1);warm.Observe(true,2);
Check(true,warm.Stable,"correct role keys initially ready");warm.Observe(false,3);
Check(false,warm.CanDraw,"lost atlas role never rendered at nearest size");
warm.Observe(true,4);warm.Observe(true,5);Check(true,warm.Stable,"new atlas generation ready after two exact frames");
foreach(var scale in new[]{.75f,1f,1.25f,1.4f,2f})
{
    var effective=scale*BossMod.RebornUI.CjkLayoutProfile.TextFactor;
    var title=ChineseFontWarmup.PixelKey(19*effective);
    var cardTitle=ChineseFontWarmup.PixelKey(16*effective);
    var detail=ChineseFontWarmup.PixelKey(BossMod.RebornUI.CjkLayoutProfile.HomeDescriptionRole*effective);
    var card=ChineseFontWarmup.PixelKey(BossMod.RebornUI.CjkLayoutProfile.CardDescriptionRole*effective);
    Check(true,detail>ChineseFontWarmup.PixelKey(13.3f*effective),"Traditional Chinese home description larger than previous role");
    Check(true,card>ChineseFontWarmup.PixelKey(12f*effective),"Traditional Chinese card subtitle larger than previous role");
    Check(true,detail<title&&card<cardTitle,"explanations remain below their respective title sizes");
    Check(true,ChineseFontWarmup.RolePx(BossMod.RebornUI.CjkLayoutProfile.HomeDescriptionRole,effective)==15f*effective,"warmup requests exact home role");
    Check(true,ChineseFontWarmup.RolePx(BossMod.RebornUI.CjkLayoutProfile.CardDescriptionRole,effective)==14f*effective,"warmup requests exact card role");
}
Console.WriteLine($"Passed {count} combined checks including Chinese font readiness/timeout/size invariants.");


var cjk = BossMod.RebornUI.CjkLayoutProfile.TextFactor;
Check(true, MathF.Abs(11f * cjk - 12f) < .001f, "Chinese small label targets 12 rather than 11 logical pixels");
Check(1f, BossMod.RebornUI.CjkLayoutProfile.Effective(1f, false, cjk), "other languages unchanged");
foreach (var scale in new[] { .75f, 1f, 1.4f, 2f })
{
    var effective = BossMod.RebornUI.CjkLayoutProfile.Effective(scale, true, cjk);
    Check(true, MathF.Abs(BossMod.RebornUI.CjkLayoutProfile.UserValue(effective, true, cjk)-scale) < .00001f, "Chinese baseline read/write preserves selected scale");
}
Check(true, BossMod.RebornUI.CjkLayoutProfile.StackHero(300, 42, 10, 280, 225), "narrow Chinese title stacks");
Check(false, BossMod.RebornUI.CjkLayoutProfile.StackHero(600, 42, 10, 280, 225), "wide Chinese title stays horizontal");
Check(true, BossMod.RebornUI.CjkLayoutProfile.StackHero(260, 42, 10, 180, 230), "badge row also requires measured width");
Check(true, BossMod.RebornUI.CjkLayoutProfile.StackBadges(180, 240), "narrow badges wrap");
Check(false, BossMod.RebornUI.CjkLayoutProfile.StackBadges(300, 240), "wide badges fit");
Console.WriteLine($"Passed {count} combined checks including Chinese layout profile and responsive title.");


Check("絕 巴哈姆特殲滅戰", OfflineTraditionalDutyNames.Lookup("ContentFinderCondition", 280), "pinned Taiwan duty identity");
Check("絕 究極武器破壞作戰", OfflineTraditionalDutyNames.Lookup("ContentFinderCondition", 539), "pinned extraction corrects older report-index spelling");
Check("禁地優雷卡 恆冰之地", OfflineTraditionalDutyNames.Lookup("ContentFinderCondition", 581), "zone label has pinned data fallback");
Check("榮華神域塔利亞", OfflineTraditionalDutyNames.Lookup("ContentFinderCondition", 962), "alliance duty row");
Check("沙利亞克", OfflineTraditionalDutyNames.Lookup("BNpcName", 11298), "boss name row");
Check(null, OfflineTraditionalDutyNames.Lookup("ContentFinderCondition", 1094), "newer unlocalized duty not invented");
Check(null, OfflineTraditionalDutyNames.Lookup("BNpcName", 13351), "Latin-only extraction not passed as traditional name");
Check("Example〔英文原名〕", OfflineTraditionalDutyNames.MarkOriginal("Example"), "missing locale marked original");
Check("繁體名稱", OfflineTraditionalDutyNames.MarkOriginal("繁體名稱"), "existing translation not marked English");
Check("名稱尚無繁中資料", OfflineTraditionalDutyNames.MarkOriginal(""), "empty source safe");
Check(true, OfflineTraditionalDutyNames.CollectGlyphText().Contains("榮華神域塔利亞"), "offline names included in glyph preparation");
Console.WriteLine($"Passed {count} combined checks including pinned Taiwan duty display fallback.");


Check(true, BossMod.RebornUI.IceCrystalTheme.IsSelected(0x87BCE8FF), "ice theme exact seed");
Check(false, BossMod.RebornUI.IceCrystalTheme.IsSelected(0x5BA7B7FF), "existing default not special");
Check(false, BossMod.RebornUI.IceCrystalTheme.LightMode(0x5BA7B7FF, true), "old scheme remains unchanged if special had light preference");
Check(true, BossMod.RebornUI.IceCrystalTheme.LightMode(0x87BCE8FF, true), "special light mode opt-in");
Check(false, BossMod.RebornUI.IceCrystalTheme.LightMode(0x87BCE8FF, false), "special dark default");
Check(true, BossMod.RebornUI.IceCrystalTheme.MatchesSwatch(new System.Numerics.Vector4(0x87/255f,0xBC/255f,0xE8/255f,1)), "swatch canonical seed avoids byte rounding");
Check(false, BossMod.RebornUI.IceCrystalTheme.MatchesSwatch(new System.Numerics.Vector4(0x86/255f,0xBC/255f,0xE8/255f,1)), "nearby custom color not special");
Console.WriteLine($"Passed {count} combined checks including opt-in ice crystal theme.");

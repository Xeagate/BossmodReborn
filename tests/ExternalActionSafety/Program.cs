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

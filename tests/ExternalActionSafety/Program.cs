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

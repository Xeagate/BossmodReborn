using BossMod;
using BossMod.AI;

static void Require(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
}

Require(ExternalActionGuard.Evaluate(true, false, false, 0, float.MaxValue, false, false) == 1, "gaze protects against new instant auto-facing");
Require(ExternalActionGuard.Evaluate(false, true, false, 0, float.MaxValue, false, false) == 2, "pyretic stops instant submissions");
Require(ExternalActionGuard.Evaluate(false, false, true, 0, 0, false, false) == 0, "cast hold does not disable instant actions");
Require(ExternalActionGuard.Evaluate(false, false, true, 1f, float.MaxValue, false, false) == 3, "cast hold disables new casts");
Require(ExternalActionGuard.Evaluate(false, false, false, 1.1f, 1f, false, false) == 3, "cast that cannot fit is rejected");
Require(ExternalActionGuard.Evaluate(false, false, false, 1f, 1.1f, false, false) == 0, "cast that fits is not rejected");
Require(ExternalActionGuard.Evaluate(false, false, false, 1f, -1f, false, false) == 0, "invalid cast window is ignored");
Require(ExternalActionGuard.Evaluate(false, false, false, 0f, float.MaxValue, true, false) == 4, "forbidden target is rejected");
Require(ExternalActionGuard.Evaluate(false, false, false, 0f, float.MaxValue, false, true) == 5, "provider's action safety rejected request");
Console.WriteLine("PASS: external action gate applies only the indicated mechanic or confirmed per-action veto");

var lease = new ExternalMovementLease();
var caller = Guid.NewGuid();
var stranger = Guid.NewGuid();
Require(!lease.TryClaim(Guid.Empty, 1_000), "empty claim");
Require(lease.TryClaim(caller, 1_000), "first claim");
Require(!lease.TryClaim(stranger, 1_000) && !lease.OwnedBy(stranger), "second caller cannot take ownership");
Require(!lease.Refresh(stranger, 1_200), "unauthorized heartbeat");
Require(lease.Live(2_499) && !lease.Live(2_500), "strict expiry");
Require(lease.Refresh(caller, 2_499) && lease.Live(3_998) && !lease.Live(3_999), "owner can extend only a live lease");
Require(!lease.Refresh(caller, 3_999) && !lease.TryClaim(stranger, 4_000), "expired behavior must be torn down before reacquisition");
lease.Clear();
Require(!lease.OwnedBy(caller) && lease.TryClaim(stranger, 4_100), "cleanup invalidates the old owner");
Require(!lease.Refresh(caller, 4_500) && !lease.Live(4_099), "stale token and backwards clock rejected");
Console.WriteLine("PASS: external movement ownership, expiry, cleanup, and independent requests");

var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root != null && !File.Exists(Path.Combine(root.FullName, "BossMod", "AI", "AIManager.cs"))) root = root.Parent;
if (root == null) throw new InvalidOperationException("run in the BossMod checkout");
string Read(params string[] path) => File.ReadAllText(Path.Combine([root.FullName, .. path]));
string Block(string source, string from, string to) =>
    source.Split(from, 2)[1].Split(to, 2)[0];

var manager = Read("BossMod", "AI", "AIManager.cs");
var behaviour = Read("BossMod", "AI", "AIBehaviour.cs");
var ipc = Read("BossMod", "Framework", "IPCProvider.cs");
var eligibility = Block(manager, "private bool MayRunExternalMovement()", "public bool TryStartExternalMovement");
Require(eligibility.Contains("externalMovementTerritory == Service.ClientState.TerritoryType") &&
    eligibility.Contains("externalMovementPlayer == player.InstanceID") &&
    eligibility.Contains("InCombat: true, IsDead: false") &&
    eligibility.Contains("_config.MovementMode == externalMovementConfigMode"), "world and native preference revocation");
var start = Block(manager, "public bool TryStartExternalMovement", "public bool RefreshExternalMovement");
Require(start.Contains("!Service.Framework.IsInFrameworkUpdateThread || Beh != null") &&
    start.Contains("!externalMovement.TryClaim(claim") &&
    start.Contains("externalMovementOnly: true"), "framework idle claim creates movement-only behavior");
var stop = Block(manager, "public int StopExternalMovement", "private void EndExternalMovement");
Require(stop.Contains("!externalMovement.OwnedBy(claim)") && stop.Contains("EndExternalMovement();"),
    "native stop never stops a foreign claim");
var end = Block(manager, "private void EndExternalMovement", "public void SetAIPreset");
Require(end.Contains("externalMovement.Clear()") && end.Contains("!ReferenceEquals(Beh, ours)") &&
    !end.Contains("Autorot.Preset ="), "cleanup checks the exact behavior, not an unrelated preset");
Require(manager.Contains("!externalMovement.Live(Environment.TickCount64) || !MayRunExternalMovement()") &&
    Block(manager, "public void SwitchToIdle()", "public void SwitchToFollow").Contains("EndExternalMovement()"),
    "frame expiry and native manual mode changes revoke claims");
Require(behaviour.Contains("var forbidTargeting = externalMovementOnly ||") &&
    behaviour.Contains("!forbidTargeting ? hints.ActionsToExecute : null") &&
    behaviour.Contains("queueForSprint?.Push") &&
    behaviour.Contains("externalMovementOnly ? AIMovementMode.Full : _config.MovementMode"),
    "native Full navigation does not pass the action or Sprint queue");
Require(ipc.Contains("Register<Guid, bool>(\"AI.ExternalMovement.TryStart\", ai.TryStartExternalMovement)") &&
    ipc.Contains("Register<Guid, bool>(\"AI.ExternalMovement.Refresh\", ai.RefreshExternalMovement)") &&
    ipc.Contains("Register<Guid, int>(\"AI.ExternalMovement.Stop\", ai.StopExternalMovement)"),
    "runtime IPC resolves exact guarded methods");
Console.WriteLine("PASS: native IPC wiring, scoped mode, action/Sprint isolation, territory, expiry, manual cleanup");

using BossMod.AI;

static void Require(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
}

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

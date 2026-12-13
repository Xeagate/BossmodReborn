namespace BossMod.AI;

// Main/game framework calls serialize this value with creation and destruction of AIBehaviour.
internal struct ExternalMovementLease
{
    private Guid _owner;
    private long _renewedAt;
    internal const long LifetimeMilliseconds = 1_500;

    internal readonly bool OwnedBy(Guid claimant) => claimant != Guid.Empty && _owner == claimant;
    internal readonly bool Live(long now) =>
        _owner != Guid.Empty && now >= _renewedAt && now - _renewedAt < LifetimeMilliseconds;

    internal bool TryClaim(Guid claimant, long now)
    {
        if (claimant == Guid.Empty || _owner != Guid.Empty) return false;
        _owner = claimant;
        _renewedAt = now;
        return true;
    }

    internal bool Refresh(Guid claimant, long now)
    {
        if (!OwnedBy(claimant) || !Live(now)) return false;
        _renewedAt = now;
        return true;
    }

    internal void Clear() => this = default;
}

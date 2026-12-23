namespace BossMod.AI;

// Framework-thread calls serialize the GUID lease with creation and release of its exact behaviour.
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

// Every condition must hold; unknown or invalid state is ineligible for a lease.
internal readonly record struct ExternalMovementEligibility(
    bool FrameworkThread, bool WorldAllowed, bool NativePreferenceIdle, bool ExternalPathInactive,
    bool ManualInputIdle, bool NoPreset, bool NoCompetingHint, bool ValidActorAndTerritory, bool IdentityAndModeMatch)
{
    internal bool Allowed => FrameworkThread && WorldAllowed && NativePreferenceIdle && ExternalPathInactive &&
        ManualInputIdle && NoPreset && NoCompetingHint && ValidActorAndTerritory && IdentityAndModeMatch;
}

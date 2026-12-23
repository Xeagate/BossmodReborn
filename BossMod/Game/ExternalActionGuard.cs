namespace BossMod;

// Stable, read-only integer contract: 0 means no confirmed veto, never authorization.
internal static class ExternalActionGuard
{
    internal static bool IsOwnActor(ulong requested, ulong own, bool dead) => requested != 0 && own != 0 && requested == own && !dead;
    internal static bool GazeEnabled(bool configEnabled, bool avoidGazes, bool aiControlsFacing) =>
        (configEnabled || aiControlsFacing) && (avoidGazes || aiControlsFacing);

    internal static int Evaluate(bool gaze, bool pyretic, bool castHold, float castSeconds,
        float maxCastSeconds, bool forbiddenTarget, bool actionRejected)
    {
        if (gaze) return 1;
        if (pyretic) return 2;
        if (float.IsFinite(castSeconds) && castSeconds > 0 &&
            (castHold || (float.IsFinite(maxCastSeconds) && maxCastSeconds >= 0 && castSeconds > maxCastSeconds)))
            return 3;
        if (forbiddenTarget) return 4;
        return actionRejected ? 5 : 0;
    }
}

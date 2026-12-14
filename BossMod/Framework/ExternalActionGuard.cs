namespace BossMod;

// Stable integer contract for a confirmed BMR action restriction (0 leaves the consumer unchanged).
internal static class ExternalActionGuard
{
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

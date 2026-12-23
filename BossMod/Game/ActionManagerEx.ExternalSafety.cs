namespace BossMod;

public sealed unsafe partial class ActionManagerEx
{
    // No input, movement, target change, configuration mutation or queue entry.
    // Off-thread, invalid actor or unknown action only yields no confirmed veto;
    // this ABI does not grant permission to execute actions.
    private Actor? ExternalSafetyPlayer(ulong actorId)
    {
        if (!Service.Framework.IsInFrameworkUpdateThread)
            return null;
        var player = _ws.Party.Player();
        return ExternalActionGuard.IsOwnActor(actorId, player?.InstanceID ?? 0, player?.IsDeadOrDestroyed ?? true) ? player : null;
    }

    internal bool ShouldHoldExternalActionForGaze(ulong actorId) =>
        ExternalSafetyPlayer(actorId) != null && _smartRotationTweak.HasActiveGazeWindow();

    internal int GetExternalActionBlockReason(ulong actorId, uint actionId, ulong targetId)
    {
        if (actionId == 0 || ExternalSafetyPlayer(actorId) is not { } player)
            return 0;

        // The caller supplies the adjusted action ID. Do not transform it twice.
        var action = new ActionID(ActionType.Spell, actionId);
        var definition = ActionDefinitions.Instance[action];
        if (definition == null)
            return 0;
        var move = _hints.ImminentSpecialMode;
        var pyretic = Config.PyreticThreshold > 0 && move.mode == AIHints.SpecialMode.Pyretic &&
            move.activation != default && (move.finish == default || move.finish >= _ws.CurrentTime) &&
            move.activation <= _ws.FutureTime(Config.PyreticThreshold + ApplicationDelay.Get(action));
        var gaze = _smartRotationTweak.HasActiveGazeWindow();
        var castSeconds = GetAdjustedCastTime(action) * 0.001f;
        var castHold = _hints.HoldCasts || _hints.ForceCancelCastMechanic;
        var target = definition.AllowedTargets == ActionTargets.Self ? player : _ws.Actors.Find(targetId);
        var forbiddenTarget = Config.PreventForbiddenTargets2 &&
            _hints.FindEnemy(target)?.Priority == AIHints.Enemy.PriorityForbidden;

        var early = ExternalActionGuard.Evaluate(gaze, pyretic, castHold, castSeconds, _hints.MaxCastTime, forbiddenTarget, false);
        if (early != 0)
            return early;

        // Existing condition delegates are checks only. Never guess ground
        // coordinates or a missing target, and never enqueue the synthetic entry.
        if (definition.AllowExecute is { } allow && (definition.AllowedTargets & ActionTargets.Area) == 0 && target != null)
        {
            var entry = new ActionQueue.Entry(action, target, 0, float.MaxValue, 0, castSeconds, default, null, false, false);
            if (!allow(_ws, player, entry, _hints))
                return ExternalActionGuard.Evaluate(false, false, false, 0, float.MaxValue, false, true);
        }
        return 0;
    }
}

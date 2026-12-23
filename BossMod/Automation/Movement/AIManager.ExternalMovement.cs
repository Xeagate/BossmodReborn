namespace BossMod.AI;

sealed partial class AIManager
{
    private ExternalMovementLease externalMovement;
    private AIBehaviour? externalMovementBehaviour;
    private AIMovementMode? externalMovementConfigMode;
    private bool externalMovementFollowTarget;
    private uint externalMovementTerritory;
    private ulong externalMovementPlayer;

    // Use only known current native ownership signals. Never write a shared
    // MovementModeOverride, claim an existing behaviour, or infer ownership
    // from a waypoint or another provider's active path.
    private bool MayRunExternalMovement()
    {
        if (!Service.Framework.IsInFrameworkUpdateThread) return false;
        var player = WorldState.Party.Player();
        var territory = Service.ClientState.TerritoryType;
        return new ExternalMovementEligibility(
            FrameworkThread: Service.Framework.IsInFrameworkUpdateThread,
            WorldAllowed: !FFXIVClientStructs.FFXIV.Client.Game.GameMain.IsInPvPArea() && !WorldState.IsPvPArea && !WorldState.Client.Flying && !_config.ForbidMovement,
            NativePreferenceIdle: _config.MovementModeOverride == null && MasterSlot == PartyState.PlayerSlot &&
                _config.FollowSlot == PartyState.PlayerSlot && !_config.FocusTargetMaster,
            ExternalPathInactive: KnownExternalPathInactive(),
            ManualInputIdle: !_movement.IsMoveRequested(),
            NoPreset: Preset == null && string.IsNullOrEmpty(_config.PresetName) && !_enabledByPreset,
            NoCompetingHint: !(_hints.ForcedMovement != null && _hints.ForcedMovementSource is HintSource.Preset or HintSource.Plan) &&
                !(_hints.ForcedDestination != null && _hints.ForcedDestinationSource is HintSource.Preset or HintSource.Plan),
            ValidActorAndTerritory: player is { InCombat: true, IsDeadOrDestroyed: false, InstanceID: > 0, MountId: 0 } &&
                territory != 0 && WorldState.CurrentZone == territory && !WorldState.Party.Members[PartyState.PlayerSlot].InCutscene,
            IdentityAndModeMatch: externalMovementBehaviour is null ||
                (externalMovementTerritory == territory && externalMovementPlayer == player?.InstanceID &&
                _config.MovementMode == externalMovementConfigMode && _config.FollowTarget == externalMovementFollowTarget)
        ).Allowed;
    }

    // The native hook checks the same flags. Read them fresh as well so a
    // just-loaded path provider need not wait for the native discovery cache.
    private bool KnownExternalPathInactive()
    {
        try
        {
            return !_movement.FollowPathActive() &&
                !SharedPathRunning("vnav.PathIsRunning") && !SharedPathRunning("NavReborn.PathIsRunning");
        }
        catch
        {
            // A failed ownership check must not acquire or retain control.
            return false;
        }
    }

    private static bool SharedPathRunning(string key) =>
        Service.PluginInterface.TryGetData<bool[]>(key, out var running) && running is [true, ..];

    public bool TryStartExternalMovement(Guid claim)
    {
        if (!Service.Framework.IsInFrameworkUpdateThread || Beh != null ||
            MasterSlot != PartyState.PlayerSlot || Controller.NaviTargetPos != null || Controller.NaviTargetVertical != null ||
            _movement.DesiredDirection != null || _hints.ForcedMovement != null ||
            !MayRunExternalMovement() || !externalMovement.TryClaim(claim, Environment.TickCount64))
            return false;

        try
        {
            // Full mode is private to the new owned behaviour, not global config.
            var behaviour = new AIBehaviour(Controller, WorldState, _hints, _bossmods, externalMovementOnly: true);
            externalMovementBehaviour = Beh = behaviour;
            externalMovementConfigMode = _config.MovementMode;
            externalMovementFollowTarget = _config.FollowTarget;
            externalMovementTerritory = Service.ClientState.TerritoryType;
            externalMovementPlayer = WorldState.Party.Player()!.InstanceID;
            _wndAI.UpdateTitle();
            return true;
        }
        catch
        {
            EndExternalMovement();
            throw;
        }
    }

    public bool RefreshExternalMovement(Guid claim) =>
        Service.Framework.IsInFrameworkUpdateThread && externalMovementBehaviour != null &&
        ReferenceEquals(Beh, externalMovementBehaviour) && externalMovement.OwnedBy(claim) &&
        MayRunExternalMovement() && externalMovement.Refresh(claim, Environment.TickCount64);

    // Existing ABI: 1 stopped our claim, 0 no longer owns, -1 retry on framework thread.
    public int StopExternalMovement(Guid claim)
    {
        if (!Service.Framework.IsInFrameworkUpdateThread) return -1;
        if (!externalMovement.OwnedBy(claim)) return 0;
        EndExternalMovement();
        return 1;
    }

    private void EndExternalMovement()
    {
        var ours = externalMovementBehaviour;
        externalMovementBehaviour = null;
        externalMovementConfigMode = null;
        externalMovementFollowTarget = false;
        externalMovementTerritory = 0;
        externalMovementPlayer = 0;
        externalMovement.Clear();
        if (ours == null) return;
        // Dispose invalidates the native path-generation/terrain result for our instance.
        try
        {
            ours.Dispose();
        }
        finally
        {
            if (ReferenceEquals(Beh, ours))
            {
                Beh = null;
                Controller.Clear();
                _wndAI.UpdateTitle();
            }
        }
        // No global config writes, no clearing another preset, external path, or hints.
    }
}

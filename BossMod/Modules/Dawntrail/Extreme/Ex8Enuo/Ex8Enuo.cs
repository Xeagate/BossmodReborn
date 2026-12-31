namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

sealed class Meteorain(BossModule module) : Components.RaidwideCast(module, (uint)AID.Meteorain);

sealed class Almagest(BossModule module) : Components.RaidwideCast(module, (uint)AID.Almagest);

sealed class VacuumAOE(BossModule module) : Components.Voidzone(module, 7f, FindVacuums)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        // ActionEffect for VacuumExplode resolves this particular helper. Cast
        // finish alone is not a detonation, and another actor at the same position is not it.
        if (spell.Action.ID == (uint)AID.VacuumExplode && caster.OID == (uint)OID.VoidVacuum
            && caster.InstanceID != 0 && WorldState.Actors.Find(caster.InstanceID) == caster)
        {
            ((Ex8Enuo)Module).MarkVacuumDetonated(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => ((Ex8Enuo)Module).ForgetVacuum(actor);

    private static Actor[] FindVacuums(BossModule module)
    {
        var encounter = (Ex8Enuo)module;
        var enemies = module.Enemies((uint)OID.VoidVacuum);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }
        var vacs = new Actor[count];
        var index = 0;
        for (var i = 0; i < enemies.Count; ++i)
        {
            var z = enemies[i];
            // These appear at the start of the mechanic at Arena.Center and zoom out to their final locations, we only care about showing them while they're standing still and not in the Center. They die after exploding.
            if (!z.IsDeadOrDestroyed && module.WorldState.Actors.Find(z.InstanceID) == z && !encounter.VacuumDetonated(z) && z.Renderflags == 0 && !z.Position.AlmostEqual(module.Arena.Center, 2f) && z.LastFrameMovement == default)
            {
                vacs[index++] = z;
            }
        }
        return vacs[..index];
    }
}

sealed class VacuumArc1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SilentTorrentArc1, new AOEShapeDonutSector(17f, 19f, 20f.Degrees()));

sealed class VacuumArc2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SilentTorrentArc2, new AOEShapeDonutSector(17f, 19f, 30f.Degrees()));

sealed class VacuumArc3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SilentTorrentArc3, new AOEShapeDonutSector(17f, 19f, 10f.Degrees()));
sealed class VacuumTelegraph(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.SilentTorrentDash, (uint)AID.SilentTorrentDash2, (uint)AID.SilentTorrentDash3], new AOEShapeCircle(7f));

sealed class DeepFreezeFlares(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.DeepFreeze, 10f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Spreads.Count != 0)
        {
            hints.AddPredictedDamage(Raid.WithSlot().Mask(), Spreads.Ref(0).Activation);
        }
    }
}

sealed class DeepFreeze(BossModule module) : Components.StayMove(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DeepFreeze)
        {
            for (var i = 0; i < PlayerStates.Length; ++i)
            {
                PlayerStates[i] = new(Requirement.Move, WorldState.FutureTime(spell.RemainingTime));
            }
        }
    }
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.FreezingUp && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Move, WorldState.CurrentTime, finish: status.ExpireAt);
        }
    }
    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.FreezingUp && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}

sealed class LightlessWorld(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.LightlessWorldCastbar, (uint)AID.LightlessWorld2, 1.1d, "Raidwide x6")
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.LightlessWorld1)
        {
            ++NumCasts;
            Activation = WorldState.FutureTime(0.5d);
        }
    }
}

sealed class PassageOfNaught(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.PassageOfNaught, (uint)AID.PassageOfNaught2, (uint)AID.PassageOfNaught1], new AOEShapeRect(80f, 8f));

sealed class ShroudedHoly(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.ShroudedHolyTargets, 6f, 4, 4);

sealed class DimensionZero(BossModule module) : Components.GenericBaitStack(module, (uint)AID.DimensionZeroHits)
{
    private int maxHits = 2;
    private int hits;

    public override void Update()
    {
        if (CurrentBaits.Count != 0 && CurrentBaits.Ref(0).Activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            CurrentBaits.Clear();
        }
        base.Update();
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.DimensionZeroTarget)
        {
            var p = WorldState.Actors.Find(targetID);
            if (p != null)
            {
                hits = 0;
                ++maxHits;
                CurrentBaits.Add(new(Module.PrimaryActor, p, new AOEShapeRect(60f, 4f), WorldState.FutureTime(5.5d)));
            }
        }
    }
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DimensionZeroHits)
        {
            ++hits;
            if (hits >= maxHits)
            {
                CurrentBaits.Clear();
            }
            else if (CurrentBaits.Count != 0)
            {
                CurrentBaits.Ref(0).Activation = WorldState.FutureTime(1.4d);
            }
        }
    }
}

sealed class ArenaChanges(BossModule module) : BossComponent(module)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.LoomingEmptinessKillzone)
        {
            Arena.Bounds = new ArenaBoundsCircle(40f); // encompasses the towers, haven't tested for a real border.
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (actor.OID == (uint)OID.BeaconInTheDark)
        {
            Arena.Bounds = new ArenaBoundsCircle(20f); // back to normal when the last add dies
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, PrimaryActorOID = (uint)OID.Enuo, Contributors = "HerStolenLight", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 1116u, NameID = 14749u, PlanLevel = 0)]
public sealed class Ex8Enuo(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    private Actor? _castingadd;
    private Actor? _breachadd;
    // Encounter lifetime, not component lifetime: VacuumAOE is recreated at the
    // post-adds phase. Actor references distinguish even reused instance IDs.
    private readonly HashSet<Actor> _detonatedVacuums = new(ReferenceEqualityComparer.Instance);

    internal void MarkVacuumDetonated(Actor actor) => _detonatedVacuums.Add(actor);
    internal bool VacuumDetonated(Actor actor) => _detonatedVacuums.Contains(actor);
    internal void ForgetVacuum(Actor actor) => _detonatedVacuums.Remove(actor);
    internal void ResetVacuumTracking() => _detonatedVacuums.Clear();
    public Actor? CastingAdd() => _castingadd;
    public Actor? BeaconAdd() => _breachadd;

    protected override void UpdateModule()
    {
        // A helper may disappear while VacuumAOE is not active in the adds phase.
        _detonatedVacuums.RemoveWhere(actor => WorldState.Actors.Find(actor.InstanceID) != actor);
        _castingadd ??= GetActor((uint)OID.LoomingShadow);
        _breachadd ??= GetActor((uint)OID.BeaconInTheDark);
    }
}


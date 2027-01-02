namespace BossMod.Dawntrail.Raid.M02NHoneyBLovely;

abstract class Sweethearts(BossModule module, uint oid, uint aid) : Components.GenericAOEs(module)
{
    private const float Radius = 1f, Length = 3f;
    private static readonly AOEShapeCapsule capsule = new(Radius, Length);
    private readonly List<Actor> _hearts = [with(34)];
    private readonly HashSet<ulong> _consumed = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _hearts.Count;
        if (count == 0)
        {
            return [];
        }

        _aoes.Clear();
        for (var i = 0; i < count; ++i)
        {
            var h = _hearts[i];
            _aoes.Add(new(capsule, h.Position, h.Rotation));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    private readonly List<AOEInstance> _aoes = [];

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor.OID != oid || id != 0x11D3 || actor.InstanceID == 0 || _consumed.Contains(actor.InstanceID))
            return;
        var existing = _hearts.FindIndex(h => h.InstanceID == actor.InstanceID);
        if (existing >= 0)
            _hearts[existing] = actor;
        else
            _hearts.Add(actor);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == oid)
        {
            _hearts.RemoveAll(h => h.InstanceID == actor.InstanceID);
            _consumed.Remove(actor.InstanceID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == aid && caster.OID == oid && caster.InstanceID != 0)
        {
            _hearts.RemoveAll(h => h.InstanceID == caster.InstanceID);
            _consumed.Add(caster.InstanceID);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _hearts.Count;
        if (count == 0)
        {
            return;
        }

        var forbiddenImminent = new ShapeDistance[count + 1];
        var forbiddenFuture = new ShapeDistance[count];
        for (var i = 0; i < count; ++i)
        {
            var h = _hearts[i];
            forbiddenFuture[i] = new SDCapsule(h.Position, h.Rotation, Length, Radius);
            forbiddenImminent[i] = new SDCircle(h.Position, Radius);
        }
        forbiddenImminent[count] = new SDCircle(Arena.Center, Module.PrimaryActor.HitboxRadius);

        hints.AddForbiddenZone(new SDUnion(forbiddenFuture), WorldState.FutureTime(1.5d));
        hints.AddForbiddenZone(new SDUnion(forbiddenImminent));
    }
}

sealed class SweetheartsN(BossModule module) : Sweethearts(module, (uint)OID.Sweetheart, (uint)AID.SweetheartTouch);

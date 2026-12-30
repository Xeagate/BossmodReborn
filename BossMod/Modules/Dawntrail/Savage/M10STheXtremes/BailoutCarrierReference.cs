using System;

namespace BossMod.Dawntrail.Savage.M10STheXtremes;

// Read-only pair outlines for the native player-targeted 15-yalm Bailout casts.
// Game action rows 46512/46513 (7.58h1), exact helper OID 0x233C;
// never assigns a light party, issues a move/skill, or replaces the raidwide hint.
sealed class BailoutCarrierReference(BossModule module) : BossComponent(module)
{
    internal const uint Territory = 1323;
    internal const float Radius = 15f;
    private const uint ReferenceColor = 0xFFEEA6CC; // neutral outline, not a safe/unsafe assignment

    internal readonly record struct Sample(ulong Caster, uint CasterOID, uint Action, bool IsSpell, bool CasterAlive,
        ulong Target, bool TargetValid, float X, float Z, float Remaining, float Total);
    internal readonly record struct Pair(Sample First, Sample Second)
    {
        internal bool BothContains(float x, float z) => Inside(First, x, z) && Inside(Second, x, z);
        private static bool Inside(Sample row, float x, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z))
                return false;
            var dx = x - row.X;
            var dz = z - row.Z;
            return dx * dx + dz * dz <= Radius * Radius;
        }
    }

    internal static bool TryPair(ReadOnlySpan<Sample> samples, out Pair pair)
    {
        pair = default;
        if (samples.Length != 2)
            return false;
        var first = samples[0];
        var second = samples[1];
        if (!Valid(first) || !Valid(second) || first.Caster == second.Caster ||
            first.Action == second.Action || first.Target == second.Target)
            return false;
        pair = first.Action == (uint)AID.Bailout1 ? new(first, second) : new(second, first);
        return true;
    }

    private static bool Valid(Sample s) => s.Caster is not (0 or 0xE0000000) && s.CasterOID == (uint)OID.Helper &&
        s.Action is (uint)AID.Bailout1 or (uint)AID.Bailout2 && s.IsSpell && s.CasterAlive &&
        s.Target is not (0 or 0xE0000000) && s.TargetValid &&
        float.IsFinite(s.X) && float.IsFinite(s.Z) &&
        MathF.Abs(s.X) <= 10000f && MathF.Abs(s.Z) <= 10000f &&
        float.IsFinite(s.Total) && MathF.Abs(s.Total - 1f) <= 0.15f &&
        float.IsFinite(s.Remaining) && s.Remaining > 0f && s.Remaining <= s.Total + 0.05f;

    private bool IsLivePartyMember(int slot, Actor actor) =>
        slot is >= 0 and < PartyState.MaxPartySize && Raid[slot] == actor &&
        actor.Type == ActorType.Player && actor.InCombat && !actor.IsDeadOrDestroyed;

    // Fresh native cast snapshot every call. An unknown or duplicate matching caster/target
    // invalidates the pair; no last-known target, inferred carrier, or post-cast linger.
    private bool ReadPair(int slot, Actor actor, out Pair pair)
    {
        pair = default;
        if (Module is not M10STheXtremes || WorldState.CurrentZone != Territory ||
            Module.StateMachine.ActiveState == null || !IsLivePartyMember(slot, actor))
            return false;

        Span<Sample> samples = stackalloc Sample[2];
        var count = 0;
        foreach (var caster in Module.Enemies((uint)OID.Helper))
        {
            if (caster.CastInfo is not { } cast || cast.Action.ID is not ((uint)AID.Bailout1 or (uint)AID.Bailout2))
                continue;
            if (count == samples.Length)
                return false;
            var targetSlot = Raid.FindSlot(cast.TargetID);
            var target = targetSlot is >= 0 and < PartyState.MaxPartySize ? Raid[targetSlot] : null;
            var validTarget = target != null && target.InstanceID == cast.TargetID && IsLivePartyMember(targetSlot, target);
            var pos = target?.Position ?? default;
            samples[count++] = new(caster.InstanceID, caster.OID, cast.Action.ID, cast.IsSpell(), !caster.IsDeadOrDestroyed,
                cast.TargetID, validTarget, pos.X, pos.Z, cast.RemainingTime, cast.TotalTime);
        }
        return TryPair(samples[..count], out pair);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (ReadPair(slot, actor, out var pair) && pair.BothContains(actor.Position.X, actor.Position.Z))
            hints.Add("Bailout：目前同時位於兩個爆炸範圍內！");
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!ReadPair(pcSlot, pc, out var pair))
            return;
        Arena.ZoneCircleOutline(new WPos(pair.First.X, pair.First.Z), Radius, ReferenceColor, 2f);
        Arena.ZoneCircleOutline(new WPos(pair.Second.X, pair.Second.Z), Radius, ReferenceColor, 2f);
    }
}

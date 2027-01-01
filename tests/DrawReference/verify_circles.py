from pathlib import Path
import subprocess
r=Path(__file__).resolve().parents[2]
evidence={
'Stormblood/Ultimate/UCOB/P3BlackfireTrio.cs':['P3BlackfireTower(BossModule module) : Components.CastTowers(module, (uint)AID.MegaflareTower, 3f)'],
'Stormblood/Ultimate/UCOB/Quote.cs':['class QuoteDalamudDive(UCOB module) : Components.GenericBaitAway','AOEShapeCircle _shape = new(5f)','CurrentBaits.Add(new(target, target, _shape'],
'Stormblood/Ultimate/UWU/UWU.cs':['P4HomingLasers(BossModule module) : Components.BaitAwayCast(module, (uint)AID.HomingLasers, 4f'],
'Shadowbringers/Ultimate/TEA/P4TemporalPrison.cs':['class P4TemporalPrison(BossModule module) : Components.GenericTowers','ToDirection(), 4f, 1, 1'],
'Shadowbringers/Ultimate/TEA/TEA.cs':['P3ChasteningHeat(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ChasteningHeat, 5f'],
'Endwalker/Ultimate/DSW2/P3DiveFromGrace.cs':['P3DiveFromGrace(BossModule module) : Components.CastTowers(module, (uint)AID.DarkdragonDive, 5f)'],
'Endwalker/Ultimate/DSW2/P6Wyrmsbreath.cs':['class P6WyrmsbreathTankbusterSolo(BossModule module) : Components.GenericBaitAway','AOEShapeCircle _shape = new(15)'],
'Endwalker/Ultimate/TOP/P3HelloWorld.cs':['class P3HelloWorld(BossModule module) : Components.GenericTowers','Towers.Add(new(spell.LocXZ, 6f'],
'Endwalker/Ultimate/TOP/TOP.cs':['SolarRayM(BossModule module) : Components.BaitAwayCast(module, (uint)AID.SolarRayM, 5f'],
'Dawntrail/Ultimate/FRU/P2LightRampant.cs':['class P2BrightHunger1(BossModule module) : Components.GenericTowers','Towers.Add(new(Arena.Center + 16f * dir.ToDirection(), 4'],
'Dawntrail/Ultimate/FRU/P1PowderMarkTrail.cs':['class P1PowderMarkTrail(BossModule module) : Components.GenericBaitAway','AOEShapeCircle _shape = new(10)'],
'Dawntrail/Ultimate/DMU/P1WaveCannon.cs':['WaveCannonTowers(BossModule module) : Components.CastTowers(module, (uint)AID.TowerExplosion, 4.0f)'],
'Dawntrail/Ultimate/DMU/Phase3.cs':['ThunderIIITB(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ThunderIIITBCast, new AOEShapeCircle(5.0f)']
}
for path,needles in evidence.items():
 p=r/'BossMod/Modules'/path;s=p.read_text(encoding='utf-8-sig')
 for n in needles:assert n in s,(path,n)
 blob=subprocess.check_output(['git','hash-object',str(p)],text=True).strip() if (r/'.git').exists() else 'source checked'
 print('PASS',path,blob)
t=(r/'BossMod/Encounters/Components/Towers.cs').read_text()
a=(r/'BossMod/Encounters/Components/BaitAway.cs').read_text(encoding='utf-8-sig')
assert 'var towers = ActiveTowers(pcSlot, pc);' in t and 't.Shape.Outline(Arena, t.Position, t.Rotation' in t
assert 'public WPos BaitOrigin(ref Bait bait) => (CenterAtTarget ? bait.Target : bait.Source).Position + bait.Offset;' in a
assert 'b.Shape.Outline(Arena, BaitOrigin(ref b), b.Rotation);' in a
assert 'new AOEShapeCircle(radius), centerAtTarget, endsOnCastEvent, tankbuster' in a
p=(r/'BossMod/Integrations/DrawCircleReference.cs').read_text()
for n in ['towers.ActiveTowers(PartyState.PlayerSlot,player)','t.Shape is not AOEShapeCircle','baits.BaitOrigin(ref bait)','bait.Shape is not AOEShapeCircle','ReferenceEquals(m.WorldState.Actors.Find(a.InstanceID),a)','ReferenceEquals(m.Raid[slot],a)','Collect(m,now.Actor) is not {} fresh','!f.Circles.SequenceEqual(fresh)']:assert n in p,n
assert all(x not in p for x in ['ActionManager','AddAIHints(','ForbiddenSoakers','SafePosition','MoveTo','SetTarget','QueueAction','IsClippedBy('])
m=(r/'BossMod/Encounters/BossModule.cs').read_text()
assert m.index('DrawCircleReference.Begin(this, slot, actor)')<m.index('Components[i].AddAIHints(slot, actor, assignment, hints);')<m.index('DrawCircleReference.End(this, actor)')
i=(r/'BossMod/Integrations/IPCProvider.cs').read_text()
assert 'Register<uint, ulong, string>("Draw.CircleReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawCircleReference.Get(module, territory, player) : "");' in i
print('PASS source geometry and read-only actual actor + party identity, layer exclusion and stale recheck')

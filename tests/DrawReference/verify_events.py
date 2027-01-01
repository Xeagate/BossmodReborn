from pathlib import Path
import subprocess
r=Path(__file__).resolve().parents[2]
sources={
'Stormblood/Ultimate/UCOB/UCOBEnums.cs':['Firehorn = 0x1FE3','Fireball = 5'],
'Stormblood/Ultimate/UCOB/P2BahamutsFavor.cs':['class P2BahamutsFavorFireball','if (tether.ID == (uint)TetherID.Fireball)'],
'Stormblood/Ultimate/UWU/UWUEnums.cs':['Garuda = 0x2212','GarudaSister = 0x2213','Mesohigh = 4','Upheaval = 11111','AethericBoom = 11144'],
'Stormblood/Ultimate/UWU/P1Mesohigh.cs':['abstract class Mesohigh','source.Tether.ID == (uint)TetherID.Mesohigh','Arena.AddLine(source.Position, target.Position, Colors.Danger)'],
'Stormblood/Ultimate/UWU/P3Burst.cs':['P3Upheaval(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Upheaval, 24f'],
'Stormblood/Ultimate/UWU/P5Aetheroplasm.cs':['P5AethericBoom(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AethericBoom, 10f'],
'Shadowbringers/Ultimate/TEA/TEAEnums.cs':['LiquidRage = 0x2C49','Drainage = 3'],
'Shadowbringers/Ultimate/TEA/TEA.cs':['P1Drainage(BossModule module) : Components.TankbusterTether(module, (uint)AID.DrainageP1, (uint)TetherID.Drainage'],
'Endwalker/Ultimate/DSW1/DSW1Enums.cs':['SerAdelphel = 0x3139','HolyBladedance = 84','FaithUnmoving = 25308'],
'Endwalker/Ultimate/DSW1/Heavensblaze.cs':['class HolyShieldBash : Components.BaitAwayTethers','(uint)TetherID.HolyBladedance'],
'Endwalker/Ultimate/DSW1/ShiningBlade.cs':['ShiningBladeKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.FaithUnmoving, 16f'],
'Endwalker/Ultimate/DSW1/Heavensflame.cs':['HeavensflameKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.FaithUnmoving, 16f'],
'Endwalker/Ultimate/DSW2/DSW2Enums.cs':['BossP3 = 0x313D','NidhoggDrake = 0x313E','HolyShieldBash = 84','FaithUnmoving = 25308'],
'Endwalker/Ultimate/DSW2/DSW2.cs':['P3SoulTether(BossModule module) : Components.TankbusterTether(module, (uint)AID.SoulTether, (uint)TetherID.HolyShieldBash'],
'Endwalker/Ultimate/DSW2/P2SanctityOfTheWard2.cs':['P2SanctityOfTheWard2Knockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.FaithUnmoving, 16f'],
'Endwalker/Ultimate/TOP/TOPEnums.cs':['PartySynergy = 222'],
'Endwalker/Ultimate/TOP/P5Sigma.cs':['class P5Sigma(BossModule module)','if (tether.ID == (uint)TetherID.PartySynergy)','Raid.FindSlot(source.InstanceID)','Raid.FindSlot(tether.Target)'],
'Dawntrail/Ultimate/FRU/FRUEnums.cs':['LightRampantChains = 110','LightRampantCurse = 111'],
'Dawntrail/Ultimate/FRU/P2LightRampant.cs':['class P2LightRampant(BossModule module)','tether.ID is (uint)TetherID.LightRampantChains or (uint)TetherID.LightRampantCurse'],
'Dawntrail/Ultimate/FRU/P4DarklitDragonsong.cs':['class P4DarklitDragonsong(BossModule module)','if (tether.ID == (uint)TetherID.LightRampantChains)','Arena.AddLine(t.from.Position, t.to.Position'],
'Dawntrail/Ultimate/DMU/DMUEnums.cs':['GravenImage = 0x4C31','GravenImageTether = 45','AeroIIIAssault = 50167'],
'Dawntrail/Ultimate/DMU/P1Gravitas.cs':['class Gravitas(BossModule module)','tether.ID != (uint)TetherID.GravenImageTether'],
'Dawntrail/Ultimate/DMU/P1TeleTrouncing.cs':['class TeleTrouncingTethers(BossModule module)','tether.ID != (uint)TetherID.GravenImageTether'],
'Dawntrail/Ultimate/DMU/P1GravenImage1.cs':['class PulseWave(BossModule module)','tether.ID == (uint)TetherID.GravenImageTether'],
'Dawntrail/Ultimate/DMU/Phase3.cs':['AeroIIIAssault(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AeroIIIAssault, 15f']
}
for path,needles in sources.items():
 p=r/'BossMod/Modules'/path;s=p.read_text(encoding='utf-8-sig')
 for n in needles:assert n in s,(path,n)
 blob=subprocess.check_output(['git','hash-object',str(p)],text=True).strip() if (r/'.git').exists() else 'source checked'
 print('PASS',path,blob)
knockback=(r/'BossMod/Encounters/Components/Knockback.cs').read_text(encoding='utf-8-sig')
assert 'Casters.Add(new(spell.LocXZ, Distance, Module.CastFinishAt(spell), Shape, spell.Rotation, KnockbackKind, minDist, [], caster.InstanceID, IgnoreImmunes,' in knockback
assert 'Casters.RemoveAt(i);' in knockback
actor=(r/'BossMod/World/ActorState.cs').read_text(encoding='utf-8-sig')
assert 'actor.Tether = Value;' in actor and 'ws.Actors.Untethered.Fire(actor)' in actor and 'ws.Actors.Tethered.Fire(actor)' in actor
p=(r/'BossMod/Integrations/DrawEventReference.cs').read_text()
for n in ['foreach(var k in kb.Casters)','cast.Action.ID!=kb.WatchedAction','cast.EventHappened','cast.LocXZ!=k.Origin','source.Tether.Target==source.InstanceID','m.WorldState.Actors.Find(source.Tether.Target)','ReferenceEquals(m.WorldState.Actors.Find(a.InstanceID),a)','ReferenceEquals(m.Raid[slot],a)','Collect(m,now.ModuleKey) is not {} fresh','!f.Events.SequenceEqual(fresh)']:
 assert n in p,n
for x in ['m.Components.Any(', 'CalculateMovements','ActiveKnockbacks(','DestinationUnsafe','AddAIHints(','ActionManager','SendPacket','MoveTo','SetTarget','QueueAction','OnTethered(']:assert x not in p,x
m=(r/'BossMod/Encounters/BossModule.cs').read_text()
assert m.index('DrawEventReference.Begin(this, slot, actor)')<m.index('Components[i].AddAIHints(slot, actor, assignment, hints);')<m.index('DrawEventReference.End(this, actor)')
ipc=(r/'BossMod/Integrations/IPCProvider.cs').read_text()
assert 'Register<uint, ulong, string>("Draw.EventReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawEventReference.Get(module, territory, player) : "");' in ipc
print('PASS exact existing native cast and tether event lifetimes, actual identity, component whitelists and read-only frame sampling')

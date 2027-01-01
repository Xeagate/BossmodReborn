from pathlib import Path
import subprocess,re
root=Path(__file__).resolve().parents[2]
cases={
'Stormblood/Ultimate/UCOB/Quote.cs':['QuoteThermionicBeam(UCOB module) : Components.UniformStackSpread(module, 4f, default','QuoteRavenDive(UCOB module) : Components.UniformStackSpread(module, default, 3f)'],
'Stormblood/Ultimate/UWU/P2FlamingCrush.cs':['FlamingCrush(BossModule module) : Components.UniformStackSpread(module, 4f, default'],
'Stormblood/Ultimate/UWU/P2SearingWind.cs':['SearingWind(BossModule module) : Components.StrictUniformStackSpread(module, default, 14f'],
'Shadowbringers/Ultimate/TEA/P4OpticalSight.cs':['P4OpticalSight(BossModule module) : Components.UniformStackSpread(module, 6f, 6f'],
'Endwalker/Ultimate/DSW1/Heavensblaze.cs':['Heavensblaze(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Heavensblaze, 4f'],
'Endwalker/Ultimate/DSW2/P6WrothFlames.cs':['P6SpreadingEntangledFlames(BossModule module) : Components.UniformStackSpread(module, 4f, 5f'],
'Endwalker/Ultimate/TOP/P6CosmoDive.cs':['P6CosmoDive(BossModule module) : Components.UniformStackSpread(module, 6f, 8f'],
'Dawntrail/Ultimate/FRU/P1UtopianSky.cs':['P1UtopianSkySpreadStack(BossModule module) : Components.UniformStackSpread(module, 6f, 5f'],
'Dawntrail/Ultimate/DMU/P1Gravitas.cs':['Gravitas(BossModule module) : Components.UniformStackSpread(module, 5, 5']
}
for path,needles in cases.items():
 p=root/'BossMod/Modules'/path;s=p.read_text(encoding='utf-8-sig')
 for n in needles: assert n in s,(path,n)
 print('PASS exact native stack/spread radius source',path)
native=(root/'BossMod/Encounters/Components/StackSpread.cs').read_text(encoding='utf-8-sig')
assert 'Arena.ZoneCircleOutline(t.Position.Quantized(), s.Radius, dangerColor ? default : Colors.Safe);' in native
assert 'Arena.ZoneCircleOutline(t.Position.Quantized(), s.Radius);' in native
p=(root/'BossMod/Integrations/DrawTargetReference.cs').read_text()
assert 'target.Position.Quantized()' in p and 'module.Raid.FindSlot(target.InstanceID)' in p
assert 'ReferenceEquals(module.Raid[slot],target)' in p and 'target.IsDeadOrDestroyed' in p
assert 'foreach (var stack in ss.Stacks)' in p and 'foreach (var spread in ss.Spreads)' in p
assert 'Collect(module) is not {} fresh || !f.Targets.SequenceEqual(fresh)' in p
assert not any(x in p for x in ['ActionManager','AddAIHints(','ForbiddenPlayers','SafePosition','MoveTo','SetTarget','QueueAction'])
module=(root/'BossMod/Encounters/BossModule.cs').read_text()
assert module.index('DrawTargetReference.Begin(this, slot, actor)')<module.index('Components[i].AddAIHints(slot, actor, assignment, hints);')<module.index('DrawTargetReference.End(this, actor)')
ipc=(root/'BossMod/Integrations/IPCProvider.cs').read_text()
assert 'Register<uint, ulong, string>("Draw.TargetReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawTargetReference.Get(module, territory, player) : "");' in ipc
print('PASS actual source sample placement, read-only target identity, exact native geometry, stale source recheck, one independent IPC')

from pathlib import Path
import hashlib
r=Path(__file__).resolve().parents[2]
cases={
'BossMod/Modules/Endwalker/Ultimate/DSW1/Heavensblaze.cs':('7dbdb13369cef7c446e3660863b72bedeb29bbecb38ee48a3295d7bdfe04e379',['new AOEShapeRect(80f, 4f)','new AOEShapeCone(16f, 45f.Degrees())','spell.Action.ID == (uint)AID.HolyShieldBash','WorldState.FutureTime(3.1d)','b.Activation = WorldState.FutureTime(0.4d)']),
'BossMod/Modules/Endwalker/Ultimate/TOP/P2LimitlessSynergy.cs':('8e02546f755aae7fdff8e723cc6bc592b40ac75f3875a222e38183a88911db10',['new AOEShapeCone(100f, 45f.Degrees())','(uint)TetherID.OptimizedBladedance','activationDelay: 8.2d']),
'BossMod/Modules/Dawntrail/Ultimate/DMU/Phase3.cs':('c8c3f719bdd224889f7611171213a848f629c31da3c9daad54e998e14c6e4e32',['new AOEShapeRect(125.0f, 3.0f)','(uint)TetherID.BlackHoleTether','base.OnUntethered(source, tether)','baits[i].Activation = activation']),
'BossMod/Encounters/Components/BaitAway.cs':('675298337d45c39b71b8c4ae7389296924d20949e53ca18df6c3334461cbaedb',['CurrentBaits.Add(new(enemy, player, Shape, activation','CurrentBaits.RemoveAt(i)','public WPos BaitOrigin(ref Bait bait)','public readonly Angle Rotation => CustomRotation ??'])}
for path,(digest,strings) in cases.items():
 p=r/path
 assert hashlib.sha256(p.read_bytes().replace(b"\r\n",b"\n")).hexdigest()==digest,path
 s=p.read_text()
 assert all(t in s for t in strings),path
 print('PASS native pinned source',p.name)
for name,strings in [('Endwalker/Ultimate/DSW1/DSW1States.cs',['.ActivateOnEnter<HolyShieldBash>()','.DeactivateOnExit<HolyShieldBash>()','.ActivateOnEnter<HolyBladedance>()','.DeactivateOnExit<HolyBladedance>()']),('Endwalker/Ultimate/TOP/TOPStates.cs',['.ActivateOnEnter<P2OptimizedBladedance>()','.DeactivateOnExit<P2OptimizedBladedance>()']),('Dawntrail/Ultimate/DMU/DMUStates.cs',['.ActivateOnExit<BlackHole>()','.DeactivateOnEnter<BlackHole>()'])]:
 s=(r/'BossMod/Modules'/name).read_text()
 assert all(t in s for t in strings),name
 print('PASS component lifecycle',name)
p=(r/'BossMod/Integrations/DrawBaitShapeReference.cs').read_text()
for t in ('c.CurrentBaits','c.BaitOrigin(ref b)','b.Rotation.Rad','b.Activation<=m.WorldState.CurrentTime','b.ResolveArenaProjectionLayer(m).HasValue','m.HiddenComponents?.Contains(c)','f.Baits.SequenceEqual(fresh)','Tether(b.Source,b.Target)','Party(m,b.Source)','!Party(m,b.Target)'):
 assert t in p,t
m=(r/'BossMod/Encounters/BossModule.cs').read_text()
assert m.index('DrawBaitShapeReference.Begin(this, slot, actor)')<m.index('Components[i].AddAIHints(slot, actor, assignment, hints);')<m.index('DrawBaitShapeReference.End(this, actor)')
assert 'Draw.BaitShapeReferenceV1' in (r/'BossMod/Integrations/IPCProvider.cs').read_text()
print('PASS same-sample source guard and independent IPC')

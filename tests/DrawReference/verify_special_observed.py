from pathlib import Path
import subprocess,hashlib
r=Path(__file__).resolve().parents[2]
sources = {'BossMod/Modules/Shadowbringers/Ultimate/TEA/P3Inception3.cs': ('da700dd412cc00747ddc1c9654014c9338add89e', ['AOEShapeCross cross = new(100f, 8f)', 'Intersect.RayCircleAnglesDeg', 'shapeDistance: cross.Distance(pos, angle)', 'WorldState.FutureTime(6.9d)', 'initialPos != boss!.Position']), 'BossMod/Modules/Shadowbringers/Ultimate/TEA/TEAEnums.cs': ('4c5bc38a3dd4479c6cc39cacd658eb962a14d0e8', ['AlexanderPrime = 0x2C53', 'SacramentInception = 18527']), 'BossMod/Modules/Shadowbringers/Ultimate/TEA/TEAStates.cs': ('c1abc228a3f5be6c2e2adc0213f798d911d3f6a3', ['.ActivateOnEnter<P3Inception3Sacrament>()', '.DeactivateOnExit<P3Inception3Sacrament>()']), 'BossMod/Modules/Dawntrail/Ultimate/FRU/FRUEnums.cs': ('440840e536c64be3bfa42186340088a8e1be2417', ['Helper = 0x233C', 'TurnOfHeavensBlastburn = 40162', 'ExplosionBlastburn = 40130']), 'BossMod/Modules/Dawntrail/Ultimate/FRU/FRUStates.cs': ('d16a5349e22bb14c8aa7f9398f322bae4a34936b', ['.ActivateOnEnter<P1Blastburn>()', '.DeactivateOnExit<P1Blastburn>()']), 'BossMod/Encounters/Components/GenericAOEs.cs': ('5e3a25abd6d9f684654b4614c10f39d3e84df4bf', ['Module.DrawReferenceV2.Observe(this, c)', 'c.ShapeDistance ?? c.Shape.Distance(c.Origin, c.Rotation)']), 'BossMod/Modules/Stormblood/Ultimate/UCOB/P2Heavensfall.cs': ('140755db4462c2e23b98b6df064f2584de6f5f6e', ['new(Arena.Center, 11f, Activation', 'SDPrecisePosition']), 'BossMod/Modules/Stormblood/Ultimate/UCOB/P3SeventhUmbralEra.cs': ('cd5769841aa5bc98087d7af9a460837e745593ee', ['WorldState.FutureTime(5.3d)', 'new(Arena.Center, 11f, _activation']), 'BossMod/Modules/Endwalker/Ultimate/TOP/P2PartySynergy.cs': ('5114e3958eac18ea98ea66b040c4d0924fb91fc8', ['new(module.Center, 13f, module.WorldState.FutureTime']), 'BossMod/Modules/Dawntrail/Ultimate/FRU/P2DiamondDust.cs': ('8f8321f51458b0cecd735a409807820e84ab8c19', ['WorldState.FutureTime(3.9d)', 'new(Arena.Center, 12, _activation']), 'BossMod/Modules/Shadowbringers/Ultimate/TEA/P4ForcedMarchDebuffs.cs': ('7d04b9c43a833863f6b8883bedf1210ccb67d1a3', ['_forcedMarchDistance = 20f; // TODO: verify', 'SafeSpotDirection']), 'BossMod/Modules/Dawntrail/Ultimate/DMU/P1GravenImage3.cs': ('4bdd3f20551646cad9a02fa42047d61205bf300e', ['ShapeDistance.Distance', 'SafeSpot(pc, assignment)'])}
for path,(sha,strings) in sources.items():
    s=(r/path).read_text(encoding='utf-8-sig')
    assert subprocess.check_output(['git','-C',str(r),'hash-object',path],text=True).strip()==sha,path
    assert all(t in s for t in strings),path
    print('PASS exact native source',path,sha)
blast=r/'BossMod/Modules/Dawntrail/Ultimate/FRU/P1Blastburn.cs'
b=blast.read_bytes().replace(b"\r\n",b"\n")
addition=b"\n\n    // Read-only observed caster reference, after the prior native damage event.\n    // Do not expose a player destination or predicted movement.\n    internal Actor? ObservedRulerCaster => _aoeDone ? _caster : null;"
assert b.count(addition)==1
assert hashlib.sha256(b.replace(addition,b"")).hexdigest()=='e981d2925fa32bf26d6b6579ae2eeda9504d551191ca624b81d4a0815cfc496f'
assert b"new(_caster.Position, 15f" in b and b"_aoeDone = true" in b and b"_caster = null" in b
v=(r/'BossMod/Integrations/DrawReferenceV2.cs').read_text()
for t in ('ConfirmedInceptionCross','P3Inception3Sacrament','sacrament.NumCasts!=0','boss.Position.Quantized()!=aoe.Origin','MathF.IEEERemainder','aoe.Activation<=tea.WorldState.CurrentTime','rows.Remove(custom.Row)','_confirmedCustom=null'):
    assert t in v,t
e=(r/'BossMod/Integrations/DrawEventReference.cs').read_text()
for t in ('P1Blastburn blast','blast.ObservedRulerCaster','caster.OID!=0x233C','cast.Action.ID is not (40162 or 40130)','cast.EventHappened','new(0,origin.X,origin.Z,0,0,15)'):
    assert t in e,t
print('PASS native FRU implementation unchanged except read-only caster getter; exact observed source gates; no future safe position')

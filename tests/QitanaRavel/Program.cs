using BossMod;
using BossMod.Shadowbringers.Dungeon.D03QitanaRavel.D031Lozatl;
var world = new WorldState();
var boss = new Actor((uint)OID.Boss, new(0,315));
var comp = new RonkanLight(new D031Lozatl(world,boss));
const uint glow = 0x00040008;
Actor Pillar(float x,float z=328.78f) => new(2007457u,new(x,z));
var helper = new Actor((uint)OID.Helper, new(0,315));
int count = 0;
void Check(bool ok,string detail) { if (!ok) throw new Exception(detail); Console.WriteLine("PASS "+detail); count++; }
void Clear() => comp.OnEventCast(helper,new(new((uint)AID.RonkanLightRight)));
void Preview(float x,float expected) {
    Clear();
    comp.OnActorEAnim(Pillar(x),glow);
    var active = comp.ActiveAOEs(0,boss);
    Check(active.Length == 1 && MathF.Abs(active[0].Rotation.Rad-expected) < 0.001f,"pillar x="+x+" correct half");
    Check(active[0].Origin == new WPos(0,315) && active[0].Shape.Length == 60 && active[0].Shape.HalfWidth == 20 && active[0].Activation == world.CurrentTime.AddSeconds(8),"original geometry and lead unchanged");
}
Preview(8.01f,MathF.PI/2);
Preview(10f,MathF.PI/2);
Preview(-7.22f,-MathF.PI/2);
Clear();
comp.OnActorEAnim(new(2000000,new(-3.15f,337.8f)),glow);
comp.OnActorEAnim(new(0,new(0,0)),glow);
comp.OnActorEAnim(Pillar(float.NaN),glow);
comp.OnActorEAnim(Pillar(30),glow);
comp.OnActorEAnim(Pillar(9,350),glow);
comp.OnActorEAnim(Pillar(10),0x00040009);
Check(comp.ActiveAOEs(0,boss).IsEmpty,"gate/stub/nonfinite/outside arena/wrong state ignored");
Preview(-7.22f,-MathF.PI/2);
comp.OnActorEAnim(new(2000000,new(-3.15f,337.8f)),glow);
Check(comp.ActiveAOEs(0,boss)[0].Rotation.Rad<0,"unrelated event cannot overwrite valid prediction");
comp.OnEventCast(helper,new(new((uint)AID.RonkanLightLeft)));
Check(comp.ActiveAOEs(0,boss).IsEmpty,"left impact clears");
Preview(8.01f,MathF.PI/2);
world.CurrentTime=world.CurrentTime.AddSeconds(10);
Check(comp.ActiveAOEs(0,boss).IsEmpty,"missing impact expires");
Console.WriteLine(count+" source-linked checks; synthetic events, no live game");

using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class SpecialObservedTests
{
    internal static void Run(Action<bool,string> check,Action<string,uint,ulong,bool>? paired=null)
    {
        var m=new Shadowbringers.Ultimate.TEA.TEA();m.WorldState.CurrentZone=887;var p=m.Raid.Player();p.PosRot=new(0,2,0,0);
        var boss=new Actor{InstanceID=99,OID=0x2C53,PosRot=new(10,2,20,.25f)};
        m.Alex=boss;m.WorldState.Actors.Data[boss.InstanceID]=boss;m.WorldState.Actors.Data[p.InstanceID]=p;
        var c=new Shadowbringers.Ultimate.TEA.P3Inception3Sacrament(m);m.Components.Add(c);
        var a=new GenericAOEs.AOEInstance{Shape=new AOEShapeCross(100,8,new(0)),Origin=boss.Position.Quantized(),Rotation=new(.25f),Risky=true,ShapeDistance=new(),Activation=m.WorldState.CurrentTime.AddSeconds(2)};
        var e=new DrawReferenceV2();string G()=>e.Get(m,887,p.InstanceID);void Sample(GenericAOEs.AOEInstance aoe){e.Begin(m,0,p);e.Observe(c,aoe);e.End(m,p);}
        int Count(){using var x=JsonDocument.Parse(G());return x.RootElement.GetProperty("Shapes").GetArrayLength();}
        Sample(a);check(Count()==1,"actual TEA boss pose corroborates native custom cross");paired?.Invoke(G(),887,p.InstanceID,true);
        boss.PosRot.X+=1;check(Count()==0,"boss moved after sample stale");Sample(a);check(Count()==0,"predicted divergent boss origin excluded");
        boss.PosRot.X-=1;boss.PosRot.W+=.2f;Sample(a);check(Count()==0,"predicted divergent rotation excluded");boss.PosRot.W-=.2f;
        boss.PosRot.W+=MathF.PI/2;Sample(a);check(Count()==1,"cross symmetry exact native orientation");boss.PosRot.W-=MathF.PI/2;
        c.NumCasts=1;check(Count()==0,"actual hit stale");Sample(a);check(Count()==0,"after hit no cross");c.NumCasts=0;
        Sample(a);m.HiddenComponents=[c];check(Count()==0,"hidden custom component stale");m.HiddenComponents=null;
        Sample(a);m.Components.Clear();check(Count()==0,"inactive custom component stale");m.Components.Add(c);
        Sample(a);boss.IsDeadOrDestroyed=true;check(Count()==0,"dead source stale");boss.IsDeadOrDestroyed=false;
        Sample(a);m.WorldState.Actors.Data.Remove(boss.InstanceID);check(Count()==0,"missing exact boss stale");m.WorldState.Actors.Data[boss.InstanceID]=boss;
        var original=new GenericAOEs(m);m.Components.Add(original);
        var standard=new GenericAOEs.AOEInstance{Shape=new AOEShapeCircle(5),Origin=new(30,30),Risky=true};
        e.Begin(m,0,p);e.Observe(original,standard);e.Observe(c,a);e.End(m,p);check(Count()==2,"new cross preserves old primitive");
        boss.PosRot.X+=1;check(Count()==1,"stale special drops only itself, original primitive retained");boss.PosRot.X-=1;
        var duplicate=a;duplicate.ShapeDistance=null;
        e.Begin(m,0,p);e.Observe(c,a);e.Observe(original,duplicate);e.End(m,p);check(Count()==1,"identical primitive deduplicates");
        boss.PosRot.X+=1;check(Count()==1,"valid independent identical ordinary row retained");boss.PosRot.X-=1;
        var expired=a;expired.Activation=default;Sample(expired);check(Count()==0,"default or expired activation rejected");
        var wrong=a;wrong.Shape=new AOEShapeCross(99,8,new(0));Sample(wrong);check(Count()==0,"unverified shape dimensions rejected");
        var layer=a;layer.ArenaProjectionLayer=1;Sample(layer);check(Count()==0,"layered custom geometry excluded");
        var f=new Dawntrail.Ultimate.FRU.FRU();f.WorldState.CurrentZone=1238;var q=f.Raid.Player();q.PosRot=new(0,2,0,0);
        var helper=new Actor{InstanceID=555,OID=0x233C,PosRot=new(4,2,5,0),CastInfo=new(){Action=new(40162),RemainingTime=2}};
        f.WorldState.Actors.Data[helper.InstanceID]=helper;f.WorldState.Actors.Data[q.InstanceID]=q;
        var blast=new Dawntrail.Ultimate.FRU.P1Blastburn(f);f.Components.Add(blast);
        var er=new DrawEventReference();void S(){er.Begin(f,0,q);er.End(f,q);}string E()=>er.Get(f,1238,q.InstanceID);
        int N(){using var x=JsonDocument.Parse(E());return x.RootElement.GetProperty("Events").GetArrayLength();}
        S();check(N()==0,"native pre-aoe gate no ruler");
        foreach(uint id in new uint[]{40162,40130})
        {
            blast.ObservedRulerCaster=helper;helper.CastInfo!.Action=new(id);S();
            using(var x=JsonDocument.Parse(E())){var row=x.RootElement.GetProperty("Events")[0];check(row.GetProperty("Kind").GetInt32()==0&&row.GetProperty("Distance").GetSingle()==15&&row.GetProperty("X").GetSingle()==4&&row.GetProperty("Z").GetSingle()==5&&row.GetProperty("ToX").GetSingle()==0&&row.GetProperty("ToZ").GetSingle()==0,"observed Blastburn neutral ruler "+id);}
            paired?.Invoke(E(),1238,q.InstanceID,false);
            helper.CastInfo.EventHappened=true;check(E()=="","cast event stale");helper.CastInfo.EventHappened=false;S();
            helper.CastInfo.RemainingTime=0;check(E()=="","finished cast stale");helper.CastInfo.RemainingTime=2;S();
            blast.ObservedRulerCaster=null;check(E()=="","native cleared caster stale");
        }
        blast.ObservedRulerCaster=helper;helper.CastInfo!.Action=new(123);S();check(N()==0,"unknown cast rejected");
        helper.CastInfo.Action=new(40162);helper.OID=0;S();check(N()==0,"wrong actual caster rejected");helper.OID=0x233C;
        S();helper.IsDeadOrDestroyed=true;check(E()=="","dead ruler source stale");
    }
}

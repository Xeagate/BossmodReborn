using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class BaitShapeTests
{
    internal static void Run(Action<bool,string> check)
    {
        var dsw=new Endwalker.Ultimate.DSW1.DSW1();var top=new Endwalker.Ultimate.TOP.TOP();var dmu=new Dawntrail.Ultimate.DMU.DMU();
        (BossModule M,ushort Z,GenericBaitAway C,int Kind,uint OID,AOEShape Shape)[] cases=[
          (dsw,968,new Endwalker.Ultimate.DSW1.HolyShieldBash(dsw),0,0x3139,new AOEShapeRect(80,0,4,new(0))),
          (dsw,968,new Endwalker.Ultimate.DSW1.HolyBladedance(dsw),1,0x3139,new AOEShapeCone(16,new(MathF.PI/4),new(0))),
          (top,1122,new Endwalker.Ultimate.TOP.P2OptimizedBladedance(top),2,0x3D62,new AOEShapeCone(100,new(MathF.PI/4),new(0))),
          (dmu,1363,new Dawntrail.Ultimate.DMU.BlackHole(dmu),3,0x4C38,new AOEShapeRect(125,0,3,new(0)))];
        foreach(var c in cases)
        {
            var m=c.M;m.WorldState.CurrentZone=c.Z;m.Components.Clear();m.Components.Add(c.C);var p=m.Raid.Player();p.PosRot=new(1,2,2,0);
            var src=new Actor{OID=c.OID,InstanceID=999,PosRot=new(3,2,4,0),Tether=new(84,p.InstanceID)};
            m.WorldState.Actors.Data[p.InstanceID]=p;m.WorldState.Actors.Data[src.InstanceID]=src;
            var bait=new GenericBaitAway.Bait(src,p,c.Shape,Activation:m.WorldState.CurrentTime.AddSeconds(2),Rotation:new(.4f));
            c.C.CurrentBaits.Add(bait);
            var e=new DrawBaitShapeReference();void B()=>e.Begin(m,0,p);void E()=>e.End(m,p);string G()=>e.Get(m,c.Z,p.InstanceID);void Sample(){B();E();}
            int Count(){using var o=JsonDocument.Parse(G());return o.RootElement.GetProperty("Baits").GetArrayLength();}
            B();check(G()=="","no incomplete frame");E();
            using(var o=JsonDocument.Parse(G())){var r=o.RootElement.GetProperty("Baits")[0];check(r.GetProperty("Kind").GetInt32()==c.Kind&&r.GetProperty("X").GetSingle()==3&&r.GetProperty("Z").GetSingle()==4&&r.GetProperty("Rotation").GetSingle()==.4f,"exact source shape "+c.Kind);}
            c.C.CurrentBaits.Clear();check(G()=="","removed event stale");c.C.CurrentBaits.Add(bait);Sample();
            src.IsDeadOrDestroyed=true;check(G()=="","dead source stale");src.IsDeadOrDestroyed=false;Sample();
            p.IsDeadOrDestroyed=true;check(G()=="","dead local stale");p.IsDeadOrDestroyed=false;Sample();
            m.HiddenComponents=[c.C];check(G()=="","hidden source stale");m.HiddenComponents=null;Sample();
            m.WorldState.Actors.Data.Remove(src.InstanceID);check(G()=="","lost actor stale");m.WorldState.Actors.Data[src.InstanceID]=src;Sample();
            src.Tether=default;
            if(c.Kind!=1){check(G()=="","untether stale");Sample();check(Count()==0,"no new untethered shape");}
            src.Tether=new(84,p.InstanceID);
            c.C.CurrentBaits[0]=bait with{Activation=default};Sample();check(Count()==0,"default activation excluded");
            c.C.CurrentBaits[0]=bait with{Layer=1};Sample();check(Count()==0,"layer excluded");
            c.C.CurrentBaits[0]=bait with{Shape=new AOEShapeCircle(5)};Sample();check(Count()==0,"wrong shape excluded");
            c.C.CurrentBaits[0]=bait;src.OID=0;Sample();check(Count()==0,"wrong source oid excluded");src.OID=c.OID;
            Sample();m.Components.Clear();check(G()=="","inactive component stale");
        }
    }
}

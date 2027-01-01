using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class ExpandedTetherTests
{
    internal static void Run(Action<bool,string> check,Action<string,uint,ulong,int>? paired=null)
    {
        var u=new Stormblood.Ultimate.UCOB.UCOB();var tea=new Shadowbringers.Ultimate.TEA.TEA();var top=new Endwalker.Ultimate.TOP.TOP();var dmu=new Dawntrail.Ultimate.DMU.DMU();
        (BossModule M,ushort Z,BossComponent C,uint Id,uint FromOid,uint ToOid,bool FromParty,bool ToParty,bool Bait)[] cases=[
            (u,733,new Stormblood.Ultimate.UCOB.P3TempestWing(u),4,0,0x1FE8,true,false,false),
            (tea,887,new Shadowbringers.Ultimate.TEA.P3Inception1(tea),12,0x2C50,0,false,true,false),
            (top,1122,new Endwalker.Ultimate.TOP.P1ProgramLoop(top),89,0,0x3D5C,true,false,false),
            (top,1122,new Endwalker.Ultimate.TOP.P5OmegaBlaster(top),89,0,0x3D6C,true,false,true),
            (top,1122,new Endwalker.Ultimate.TOP.P5Delta(top),200,0,0,true,true,false),
            (top,1122,new Endwalker.Ultimate.TOP.P5Delta(top),201,0,0,true,true,false),
            (top,1122,new Endwalker.Ultimate.TOP.P5Delta(top),224,0,0,true,true,false),
            (top,1122,new Endwalker.Ultimate.TOP.P5Delta(top),225,0,0,true,true,false),
            (top,1122,new Endwalker.Ultimate.TOP.P2OptimizedBladedance(top),84,0x3D62,0,false,true,true),
            (dmu,1363,new Dawntrail.Ultimate.DMU.BlackHole(dmu),84,0x4C38,0,false,true,true)];
        foreach(var c in cases)
        {
            var m=c.M;m.Components.Clear();m.Raid.Other.Clear();m.WorldState.Actors.Data.Clear();m.WorldState.CurrentZone=c.Z;var p=m.Raid.Player();p.PosRot=new(0,2,0,0);
            var from=new Actor{InstanceID=555,OID=c.FromOid,PosRot=new(3,2,4,0)};
            var to=new Actor{InstanceID=556,OID=c.ToOid,PosRot=new(5,2,6,0)};
            if(c.FromParty)m.Raid.Other.Add(from);if(c.ToParty)m.Raid.Other.Add(to);
            foreach(var a in new[]{p,from,to})m.WorldState.Actors.Data[a.InstanceID]=a;
            from.Tether=new(c.Id,to.InstanceID);m.Components.Add(c.C);m.PrimaryActor=to;
            if(c.Bait)((GenericBaitAway)c.C).CurrentBaits.Add(new(c.FromParty?to:from,c.FromParty?from:to,new AOEShapeCircle(5)));
            var e=new DrawEventReference();void Sample(){e.Begin(m,0,p);e.End(m,p);}string G()=>e.Get(m,c.Z,p.InstanceID);
            int Count(){using var x=JsonDocument.Parse(G());return x.RootElement.GetProperty("Events").GetArrayLength();}
            Sample();using(var x=JsonDocument.Parse(G())){var row=x.RootElement.GetProperty("Events")[0];check(row.GetProperty("Kind").GetInt32()==1&&row.GetProperty("X").GetSingle()==3&&row.GetProperty("ToX").GetSingle()==5&&row.GetProperty("Distance").GetSingle()==0,$"exact native endpoint {c.C.GetType().Name} {c.Id}");}
            paired?.Invoke(G(),c.Z,p.InstanceID,1);
            if(c.FromParty&&c.ToParty){to.Tether=new(c.Id,from.InstanceID);Sample();check(Count()==1,"reversed endpoint pair renders once");to.Tether=default;}
            from.Tether=default;check(G()=="","untether stale");paired?.Invoke(G(),c.Z,p.InstanceID,-1);Sample();check(Count()==0,"untether no new line");paired?.Invoke(G(),c.Z,p.InstanceID,0);from.Tether=new(c.Id,to.InstanceID);Sample();
            m.HiddenComponents=[c.C];check(G()=="","hidden component stale");m.HiddenComponents=null;Sample();
            to.IsDeadOrDestroyed=true;check(G()=="","dead endpoint stale");to.IsDeadOrDestroyed=false;Sample();
            m.WorldState.Actors.Data.Remove(to.InstanceID);check(G()=="","lost endpoint stale");m.WorldState.Actors.Data[to.InstanceID]=to;Sample();
            if(c.Bait){((GenericBaitAway)c.C).CurrentBaits.Clear();check(G()=="","native bait pair disappeared");Sample();check(Count()==0,"no line without native bait pair");}
            else if(c.C is Endwalker.Ultimate.TOP.P1ProgramLoop){m.PrimaryActor=new Actor();check(G()=="","wrong primary actor stale");Sample();check(Count()==0,"wrong primary actor excluded");}
            else if(c.ToOid!=0){to.OID=999;check(G()=="","wrong target OID stale");}
            else if(c.FromOid!=0){from.OID=999;check(G()=="","wrong source OID stale");}
            m.Components.Clear();
        }
        tea.Components.Clear();tea.Raid.Other.Clear();tea.WorldState.Actors.Data.Clear();tea.WorldState.CurrentZone=887;
        var p0=tea.Raid.Player();p0.PosRot=new(1,2,1,0);
        var p1=new Actor{InstanceID=222,PosRot=new(2,2,2,0)};tea.Raid.Other.Add(p1);
        var clone0=new Actor{InstanceID=777,OID=0x2C56,PosRot=new(3,2,4,0)};
        var clone1=new Actor{InstanceID=778,OID=0x2C56,PosRot=new(5,2,6,0)};
        var proj=new Shadowbringers.Ultimate.TEA.P4FateProjection(tea);proj.Projections[0]=clone0.InstanceID;proj.Projections[1]=clone1.InstanceID;
        var beta=new Shadowbringers.Ultimate.TEA.P4FateCalibrationBetaDebuffs(tea);tea.Components.Add(proj);tea.Components.Add(beta);
        foreach(var a in new[]{p0,p1,clone0,clone1})tea.WorldState.Actors.Data[a.InstanceID]=a;
        var ex=new DrawEventReference();void S(){ex.Begin(tea,0,p0);ex.End(tea,p0);}string Get()=>ex.Get(tea,887,p0.InstanceID);
        int N(){using var x=JsonDocument.Parse(Get());return x.RootElement.GetProperty("Events").GetArrayLength();}
        p0.Tether=new(98,clone0.InstanceID);S();check(N()==1,"observed projection actual mapped clone");paired?.Invoke(Get(),887,p0.InstanceID,1);
        tea.WorldState.Actors.Data.Remove(clone0.InstanceID);check(Get()=="","unspawned clone stale");S();check(N()==0,"unspawned clone never guessed");paired?.Invoke(Get(),887,p0.InstanceID,0);tea.WorldState.Actors.Data[clone0.InstanceID]=clone0;
        p0.Tether=new(98,clone1.InstanceID);S();check(N()==0,"wrong owner never guessed");
        p0.Tether=new(98,clone0.InstanceID);proj.Projections[1]=clone0.InstanceID;S();check(N()==0,"duplicate ambiguous owner excluded");proj.Projections[1]=clone1.InstanceID;p0.Tether=default;
        foreach(uint id in new uint[]{28,29})
        {clone0.Tether=new(id,clone1.InstanceID);S();check(N()==1,"actual clone-to-clone "+id);paired?.Invoke(Get(),887,p0.InstanceID,1);proj.Projections[1]=0;check(Get()=="","missing mapping stale");S();check(N()==0,"missing mapping suppressed");proj.Projections[1]=clone1.InstanceID;S();tea.Components.Remove(beta);check(Get()=="","beta inactive stale");tea.Components.Add(beta);clone0.Tether=default;}
        p0.Tether=new(28,p1.InstanceID);S();check(N()==0,"unproven player-player Beta link excluded");
    }
}

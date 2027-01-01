using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class EventReferenceTests
{
    internal static void Run(Action<bool,string> check)
    {
        var u=new Stormblood.Ultimate.UCOB.UCOB();var w=new Stormblood.Ultimate.UWU.UWU();var e=new Shadowbringers.Ultimate.TEA.TEA();
        var a1=new Endwalker.Ultimate.DSW1.DSW1();var a2=new Endwalker.Ultimate.DSW2.DSW2();var top=new Endwalker.Ultimate.TOP.TOP();
        var fru=new Dawntrail.Ultimate.FRU.FRU();var dmu=new Dawntrail.Ultimate.DMU.DMU();
        (BossModule M,ushort Z,string Key,int N,BossComponent Component,uint ID,uint OID,bool PP,uint AID,float Distance)[] cases=[
            (u,733,"UCOB",6,new Stormblood.Ultimate.UCOB.P2BahamutsFavorFireball(u),5,0x1FE3,false,0,0),
            (w,777,"UWU",5,new Stormblood.Ultimate.UWU.Mesohigh(w),4,0x2212,false,11111,24),
            (e,887,"TEA",4,new Shadowbringers.Ultimate.TEA.P1Drainage(e),3,0x2C49,false,0,0),
            (a1,968,"DSW1",2,new Endwalker.Ultimate.DSW1.HolyShieldBash(a1),84,0x3139,false,25308,16),
            (a2,968,"DSW2",7,new Endwalker.Ultimate.DSW2.P3SoulTether(a2),84,0x313D,false,25308,16),
            (top,1122,"TOP",6,new Endwalker.Ultimate.TOP.P5Sigma(top),222,0,true,0,0),
            (fru,1238,"FRU",4,new Dawntrail.Ultimate.FRU.P2LightRampant(fru),110,0,true,0,0),
            (dmu,1363,"DMU",5,new Dawntrail.Ultimate.DMU.Gravitas(dmu),45,0x4C31,false,50167,15)
        ];
        foreach(var c in cases)
        {
            var m=c.M;m.WorldState.CurrentZone=c.Z;var p=m.Raid.Player();p.PosRot=new(10,2,20,0);
            var target=new Actor{InstanceID=456,PosRot=new(12,2,23,0)};m.Raid.Other.Add(target);
            var src=c.PP?p:new Actor{InstanceID=789,OID=c.OID,PosRot=new(30,2,40,0)};
            var caster=new Actor{InstanceID=990,PosRot=new(98,2,100,0),CastInfo=new(){Action=new(c.AID),LocXZ=new(100,100),RemainingTime=2}};
            foreach(var actor in new[]{p,target,src,caster})m.WorldState.Actors.Data[actor.InstanceID]=actor;
            src.Tether=new(c.ID,target.InstanceID);m.Components.Add(c.Component);
            var kb=new SimpleKnockbacks(m,c.AID);m.Components.Add(kb);
            GenericKnockback.Knockback Row(float distance)=>new(new(100,100),distance,m.WorldState.CurrentTime.AddSeconds(2),null,GenericKnockback.Kind.AwayFromOrigin,0,[],caster.InstanceID,null);
            kb.Casters.Add(Row(c.Distance>0?c.Distance:5));
            var ex=new DrawEventReference();void Begin()=>ex.Begin(m,0,p);void End()=>ex.End(m,p);string Get()=>ex.Get(m,c.Z,p.InstanceID);
            for(int phase=0;phase<c.N;phase++)
            {
                m.StateMachine.ActivePhaseIndex=phase;Begin();check(Get()=="",$"{c.Key}/{phase} incomplete frame");End();using var doc=JsonDocument.Parse(Get());
                var rows=doc.RootElement.GetProperty("Events");int n=c.AID>0?2:1;
                check(rows.GetArrayLength()==n,$"{c.Key}/{phase} native module event scope");
                if(c.AID>0)check(rows[0].GetProperty("Kind").GetInt32()==0&&rows[0].GetProperty("X").GetSingle()==100&&rows[0].GetProperty("Distance").GetSingle()==c.Distance&&rows[0].GetProperty("ToX").GetSingle()==0,$"{c.Key}/{phase} exact cast origin/distance no endpoint");
                var t=rows[n-1];check(t.GetProperty("Kind").GetInt32()==1&&t.GetProperty("X").GetSingle()==src.Position.X&&t.GetProperty("Z").GetSingle()==src.Position.Z&&t.GetProperty("ToX").GetSingle()==target.Position.X&&t.GetProperty("ToZ").GetSingle()==target.Position.Z,$"{c.Key}/{phase} only actual tether endpoints");
            }
            check(ex.Get(m,(uint)c.Z+1,p.InstanceID)==""&&ex.Get(m,c.Z,999)=="",$"{c.Key} scope mismatch");
            Begin();End();src.Tether=default;check(Get()=="",$"{c.Key} native untether clears");src.Tether=new(c.ID,target.InstanceID);
            Begin();End();m.Components.Remove(c.Component);check(Get()=="",$"{c.Key} component deactivate clears");m.Components.Add(c.Component);
            Begin();End();target.PosRot.Z+=1;check(Get()=="",$"{c.Key} moved endpoint stale clears");
            Begin();End();m.Raid.Other.Clear();check(Get()=="",$"{c.Key} target no longer party clears");m.Raid.Other.Add(target);
            Begin();End();m.HiddenComponents=[c.Component];check(Get()=="",$"{c.Key} hidden component clears");m.HiddenComponents=null;
            Begin();End();m.WorldState.Actors.Data.Remove(target.InstanceID);check(Get()=="",$"{c.Key} missing current endpoint clears");m.WorldState.Actors.Data[target.InstanceID]=target;
            if(!c.PP){Begin();End();src.IsDeadOrDestroyed=true;check(Get()=="",$"{c.Key} dead source stale clears");src.IsDeadOrDestroyed=false;var originalOid=src.OID;src.OID=999999;Begin();End();using(var wrong=JsonDocument.Parse(Get()))check(wrong.RootElement.GetProperty("Events").GetArrayLength()==(c.AID>0?1:0),$"{c.Key} wrong source OID rejected");src.OID=originalOid;}
            src.Tether=new(c.ID+1000,target.InstanceID);Begin();End();using(var bad=JsonDocument.Parse(Get()))check(bad.RootElement.GetProperty("Events").GetArrayLength()==(c.AID>0?1:0),$"{c.Key} unknown tether rejected");
            src.Tether=default;
            if(c.AID>0)
            {
                Begin();End();caster.CastInfo!.RemainingTime=0;check(Get()=="",$"{c.Key} ended cast clears");caster.CastInfo.RemainingTime=2;
                Begin();End();caster.CastInfo.Action=new(c.AID+1);check(Get()=="",$"{c.Key} wrong actual action clears");caster.CastInfo.Action=new(c.AID);
                Begin();End();caster.CastInfo!.EventHappened=true;check(Get()=="",$"{c.Key} observed cast hit clears");caster.CastInfo.EventHappened=false;
                Begin();End();caster.CastInfo=null;check(Get()=="",$"{c.Key} lost native cast clears");caster.CastInfo=new(){Action=new(c.AID),LocXZ=new(100,100),RemainingTime=2};
                Begin();End();caster.CastInfo.LocXZ=new(101,100);check(Get()=="",$"{c.Key} cast source mismatch clears");caster.CastInfo.LocXZ=new(100,100);
                Begin();End();kb.Casters.Clear();check(Get()=="",$"{c.Key} cast removed clears");
                kb.Casters.Add(Row(c.Distance) with{Activation=m.WorldState.CurrentTime.AddMilliseconds(-1)});Begin();End();using(var expired=JsonDocument.Parse(Get()))check(expired.RootElement.GetProperty("Events").GetArrayLength()==0,$"{c.Key} elapsed event rejected");
                kb.Casters.Clear();kb.Casters.Add(Row(c.Distance) with{Kind=GenericKnockback.Kind.DirForward});Begin();End();using(var directional=JsonDocument.Parse(Get()))check(directional.RootElement.GetProperty("Events").GetArrayLength()==0,$"{c.Key} unsupported directional excluded");
                kb.Casters.Clear();
                if(c.Key=="UWU"){var alt=new SimpleKnockbacks(m,11144);alt.Casters.Add(Row(10));caster.CastInfo.Action=new(11144);m.Components.Add(alt);Begin();End();using var other=JsonDocument.Parse(Get());check(other.RootElement.GetProperty("Events")[0].GetProperty("Distance").GetSingle()==10,"UWU Aetheric Boom exact 10");}
            }
            Begin();End();p.InCombat=false;check(Get()=="",$"{c.Key} combat lost clears");p.InCombat=true;
        }
        var mod=new Stormblood.Ultimate.UCOB.UCOB();var actor0=mod.Raid.Player();var r=new DrawEventReference();
        mod.WorldState.Actors.Data[actor0.InstanceID]=actor0;mod.Components.Add(new Stormblood.Ultimate.UCOB.P2BahamutsFavorFireball(mod));
        actor0.PosRot=new(0,2,0,0);
        for(int i=0;i<65;i++){var t=new Actor{InstanceID=(ulong)(1000+i),OID=0x1FE3,PosRot=new(i+1,2,10,0),Tether=new(5,actor0.InstanceID)};mod.WorldState.Actors.Data[t.InstanceID]=t;}
        r.Begin(mod,0,actor0);r.End(mod,actor0);check(r.Get(mod,733,123)=="","over-limit endpoints atomic clear");
        mod.Components.Clear();r.Begin(mod,0,actor0);r.End(mod,actor0);Thread.Sleep(300);check(r.Get(mod,733,123)=="","aged frame clears");
    }
}

using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class CircleReferenceTests
{
    internal static void Run(Action<bool,string> check)
    {
        (BossModule M,ushort Z,string Key,int Phases,float Tower,float Bait)[] cases=[
            (new Stormblood.Ultimate.UCOB.UCOB(),733,"UCOB",6,3,5),
            (new Stormblood.Ultimate.UWU.UWU(),777,"UWU",5,0,4),
            (new Shadowbringers.Ultimate.TEA.TEA(),887,"TEA",4,4,5),
            (new Endwalker.Ultimate.DSW1.DSW1(),968,"DSW1",2,0,0),
            (new Endwalker.Ultimate.DSW2.DSW2(),968,"DSW2",7,5,15),
            (new Endwalker.Ultimate.TOP.TOP(),1122,"TOP",6,6,5),
            (new Dawntrail.Ultimate.FRU.FRU(),1238,"FRU",4,4,10),
            (new Dawntrail.Ultimate.DMU.DMU(),1363,"DMU",5,4,5)
        ];
        foreach(var c in cases)
        {
            var m=c.M;m.WorldState.CurrentZone=c.Z;var p=m.Raid.Player();p.PosRot=new(10,2,20,0);
            var t=new Actor{InstanceID=456,PosRot=new(12,2,23,0)};m.Raid.Other.Add(t);
            var src=new Actor{InstanceID=789,PosRot=new(30,2,40,0)};
            foreach(var a in new[]{p,t,src})m.WorldState.Actors.Data[a.InstanceID]=a;
            var tw=new GenericTowers(m);var ba=new GenericBaitAway(m){CenterAtTarget=true};m.Components.Add(tw);m.Components.Add(ba);
            tw.Towers.Add(new(new(15,25),new AOEShapeCircle(c.Tower>0?c.Tower:4),src.InstanceID));
            ba.CurrentBaits.Add(new(src,t,new AOEShapeCircle(c.Bait>0?c.Bait:5),new(1,2)));
            var export=new DrawCircleReference();
            void Begin()=>export.Begin(m,0,p);void End()=>export.End(m,p);string Get()=>export.Get(m,c.Z,p.InstanceID);
            int expected=(c.Tower>0?1:0)+(c.Bait>0?1:0);
            for(int phase=0;phase<c.Phases;phase++)
            {
                m.StateMachine.ActivePhaseIndex=phase;Begin();check(Get()=="",$"{c.Key} {phase} frame not complete");End();
                using var doc=JsonDocument.Parse(Get());var rows=doc.RootElement.GetProperty("Circles");
                check(rows.GetArrayLength()==expected,$"{c.Key} {phase} source circle family scope");
                if(c.Tower>0)check(rows[0].GetProperty("Kind").GetInt32()==0&&rows[0].GetProperty("X").GetSingle()==15&&rows[0].GetProperty("Z").GetSingle()==25&&rows[0].GetProperty("Radius").GetSingle()==c.Tower,$"{c.Key} {phase} tower exact source position/radius");
                if(c.Bait>0){var row=rows[expected-1];check(row.GetProperty("Kind").GetInt32()==1&&row.GetProperty("X").GetSingle()==13&&row.GetProperty("Z").GetSingle()==25&&row.GetProperty("Radius").GetSingle()==c.Bait,$"{c.Key} {phase} target-centred native offset/radius");}
            }
            check(export.Get(m,(uint)c.Z+1,p.InstanceID)==""&&export.Get(m,c.Z,999)=="",$"{c.Key} wrong scope cleared");
            if(c.Bait>0)
            {
                ba.CenterAtTarget=false;Begin();End();using(var source=JsonDocument.Parse(Get()))check(source.RootElement.GetProperty("Circles")[expected-1].GetProperty("X").GetSingle()==31,$"{c.Key} source-centred BaitOrigin exact");
                ba.CenterAtTarget=true;Begin();End();t.PosRot.X+=1;check(Get()=="",$"{c.Key} moved target stale cleared");
                Begin();End();m.Raid.Other.Clear();check(Get()=="",$"{c.Key} removed party target cleared");m.Raid.Other.Add(t);
                Begin();End();ba.IgnoreOtherBaits=true;check(Get()=="",$"{c.Key} hidden other bait cleared");ba.IgnoreOtherBaits=false;
                Begin();End();ba.CurrentBaits.Clear();check(Get()=="",$"{c.Key} bait cleared");
            }
            if(c.Tower>0){Begin();End();m.WorldState.Actors.Data.Remove(src.InstanceID);check(Get()=="",$"{c.Key} removed tower actor cleared");m.WorldState.Actors.Data[src.InstanceID]=src;Begin();End();tw.Towers.Clear();check(Get()=="",$"{c.Key} removed tower clears");}
            tw.Towers.Clear();ba.CurrentBaits.Clear();
            tw.Towers.Add(new(new(1,2),new AOEShapeCircle(6),0,1));tw.Towers.Add(new(new(1,2),new AOEShape()));
            ba.CurrentBaits.Add(new(new Actor{InstanceID=900},t,new AOEShapeCircle(5)));ba.CurrentBaits.Add(new(src,t,new AOEShape()));ba.CurrentBaits.Add(new(src,t,new AOEShapeCircle(5),default,1));ba.CurrentBaits.Add(new(src,t,new AOEShapeCircle(float.NaN)));
            Begin();End();using(var invalid=JsonDocument.Parse(Get()))check(invalid.RootElement.GetProperty("Circles").GetArrayLength()==0,$"{c.Key} unsupported malformed layers/shapes/fake source rejected");
            Begin();End();p.InCombat=false;check(Get()=="",$"{c.Key} combat end stale");p.InCombat=true;
            if(c.Tower>0){for(int i=0;i<65;i++)tw.Towers.Add(new(new(i,10),new AOEShapeCircle(5)));Begin();End();check(Get()=="",$"{c.Key} atomic overflow");}
        }
        var mod=new Stormblood.Ultimate.UCOB.UCOB();var actor=mod.Raid.Player();var r=new DrawCircleReference();r.Begin(mod,0,actor);r.End(mod,actor);Thread.Sleep(300);check(r.Get(mod,733,actor.InstanceID)=="","aged frame clears");
        r.Begin(mod,1,actor);r.End(mod,actor);check(r.Get(mod,733,actor.InstanceID)=="","non-local frame clears");
    }
}

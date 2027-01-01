using BossMod.Components;
using System.Text.Json;
namespace BossMod;
internal static class TargetReferenceTests
{
    internal static void Run(Action<bool,string> check)
    {
        (BossModule M,ushort Z,string Key,int Phases,float Stack,float Spread)[] cases=[
            (new Stormblood.Ultimate.UCOB.UCOB(),733,"UCOB",6,4,3),
            (new Stormblood.Ultimate.UWU.UWU(),777,"UWU",5,4,14),
            (new Shadowbringers.Ultimate.TEA.TEA(),887,"TEA",4,6,6),
            (new Endwalker.Ultimate.DSW1.DSW1(),968,"DSW1",2,4,0),
            (new Endwalker.Ultimate.DSW2.DSW2(),968,"DSW2",7,4,5),
            (new Endwalker.Ultimate.TOP.TOP(),1122,"TOP",6,6,8),
            (new Dawntrail.Ultimate.FRU.FRU(),1238,"FRU",4,6,5),
            (new Dawntrail.Ultimate.DMU.DMU(),1363,"DMU",5,5,5)
        ];
        foreach(var c in cases)
        {
            var m=c.M;m.WorldState.CurrentZone=c.Z;
            var a=m.Raid.Player();a.PosRot=new(10,2,20,0);
            var t=new Actor{InstanceID=456,PosRot=new(12,2,23,0)};m.Raid.Other.Add(t);
            var ss=new GenericStackSpread(m);m.Components.Add(ss);ss.Stacks.Add(new(t,c.Stack));
            if(c.Spread>0)ss.Spreads.Add(new(a,c.Spread));
            var r=new DrawTargetReference();
            void Begin()=>r.Begin(m,0,a);void End()=>r.End(m,a);string Get()=>r.Get(m,c.Z,a.InstanceID);
            for(int phase=0;phase<c.Phases;phase++)
            {
                m.StateMachine.ActivePhaseIndex=phase;Begin();check(Get()=="",$"{c.Key} phase {phase} no partial frame");End();
                using var doc=JsonDocument.Parse(Get());var root=doc.RootElement;var rows=root.GetProperty("Targets");
                check(root.GetProperty("Module").GetString()==c.Key&&root.GetProperty("Phase").GetInt32()==phase&&
                    rows.GetArrayLength()==(c.Spread>0?2:1)&&rows[0].GetProperty("Target").GetUInt64()==456&&
                    rows[0].GetProperty("Radius").GetSingle()==c.Stack&&rows[0].GetProperty("Kind").GetInt32()==0&&
                    rows[0].GetProperty("X").GetSingle()==t.Position.Quantized().X&&
                    (c.Spread==0||rows[1].GetProperty("Radius").GetSingle()==c.Spread&&rows[1].GetProperty("Kind").GetInt32()==1),
                    $"{c.Key} phase {phase} active source-sized target rows (synthetic active source lists)");
            }
            check(r.Get(m,(uint)c.Z+1,123)==""&&r.Get(m,c.Z,999)=="",$"{c.Key} exact duty/player");
            Begin();End();t.IsDeadOrDestroyed=true;check(Get()=="",$"{c.Key} dead target stale clears");t.IsDeadOrDestroyed=false;
            Begin();End();m.Raid.Other.Clear();check(Get()=="",$"{c.Key} missing party target stale clears");m.Raid.Other.Add(t);
            Begin();End();t.PosRot.X+=1;check(Get()=="",$"{c.Key} position changed stale clears");
            Begin();End();ss.Stacks.Clear();check(Get()=="",$"{c.Key} removed mechanic stale clears");
            Begin();End();using(var empty=JsonDocument.Parse(Get()))check(empty.RootElement.GetProperty("Targets").GetArrayLength()==(c.Spread>0?1:0),$"{c.Key} current clear exact");
            ss.Stacks.Add(new(t,c.Stack));Begin();End();m.HiddenComponents=[ss];check(Get()=="",$"{c.Key} hidden component clear");m.HiddenComponents=null;
            Begin();End();m.Components.Clear();check(Get()=="",$"{c.Key} inactive component clears");m.Components.Add(ss);
            Begin();End();a.InCombat=false;check(Get()=="",$"{c.Key} combat transition clears");a.InCombat=true;
            Begin();End();m.StateMachine.ActiveState!.ID++;check(Get()=="",$"{c.Key} state transition clears");
            ss.Stacks.Clear();ss.Spreads.Clear();ss.Stacks.Add(new(t,c.Stack,1));ss.Spreads.Add(new(new Actor{InstanceID=991},5));ss.Spreads.Add(new(a,float.NaN));
            Begin();End();using(var invalid=JsonDocument.Parse(Get()))check(invalid.RootElement.GetProperty("Targets").GetArrayLength()==0,$"{c.Key} layer/nonparty/nonfinite omitted");
            ss.Stacks.Clear();for(int i=0;i<65;i++)ss.Stacks.Add(new(t,.5f+i));Begin();End();check(Get()=="",$"{c.Key} over-limit atomic clear");
        }
        var mod=new Stormblood.Ultimate.UCOB.UCOB();var p=mod.Raid.Player();var ref1=new DrawTargetReference();
        ref1.Begin(mod,0,p);ref1.End(mod,p);Thread.Sleep(300);check(ref1.Get(mod,733,p.InstanceID)=="","wall clock stale clears");
        ref1.Begin(mod,1,p);ref1.End(mod,p);check(ref1.Get(mod,733,p.InstanceID)=="","nonlocal slot clears");
        mod.Bounds=new ArenaBoundsCustom{WorldProjectionLayers=[new()]};ref1.Begin(mod,0,p);ref1.End(mod,p);check(ref1.Get(mod,733,p.InstanceID)=="","layered arena rejected");
    }
}

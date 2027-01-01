using BossMod;
using BossMod.Components;
using System.Numerics;
using System.Text.Json;

namespace BossMod;

internal static class ReferenceV2Tests
{
    internal static void Run(Action<bool,string> Check)
    {
        (BossModule Module,uint Zone,string Key,int Phases)[] cases=[
            (new Stormblood.Ultimate.UCOB.UCOB(),733,"UCOB",6),
            (new Stormblood.Ultimate.UWU.UWU(),777,"UWU",5),
            (new Shadowbringers.Ultimate.TEA.TEA(),887,"TEA",4),
            (new Endwalker.Ultimate.DSW1.DSW1(),968,"DSW1",2),
            (new Endwalker.Ultimate.DSW2.DSW2(),968,"DSW2",7),
            (new Endwalker.Ultimate.TOP.TOP(),1122,"TOP",6),
            (new Dawntrail.Ultimate.FRU.FRU(),1238,"FRU",4),
            (new Dawntrail.Ultimate.DMU.DMU(),1363,"DMU",5)
        ];
        GenericAOEs.AOEInstance Aoe(AOEShape shape,float x=10,bool risky=true)=>new(){Shape=shape,Origin=new(x,20),Rotation=new(.25f),Risky=risky};
        foreach(var c in cases)
        {
            var module=c.Module;
            module.WorldState.CurrentZone=(ushort)c.Zone;
            var actor=module.WorldState.Party.Player();actor.PosRot=new(10,2,20,0);
            var export=new DrawReferenceV2();var component=new GenericAOEs(module);
            for(int phase=0;phase<c.Phases;phase++)
            {
                module.StateMachine.ActivePhaseIndex=phase;
                export.Begin(module,0,actor);
                export.Observe(component,Aoe(new AOEShapeCircle(5)));
                Check(export.Get(module,c.Zone,actor.InstanceID)=="",$"{c.Key} phase {phase} no incomplete frame");
                export.End(module,actor);
                var raw=export.Get(module,c.Zone,actor.InstanceID);
                using var doc=JsonDocument.Parse(raw);var root=doc.RootElement;
                Check(root.GetProperty("Version").GetInt32()==2&&root.GetProperty("Territory").GetUInt32()==c.Zone&&
                    root.GetProperty("Player").GetUInt64()==actor.InstanceID&&root.GetProperty("Module").GetString()==c.Key&&
                    root.GetProperty("Phase").GetInt32()==phase&&root.GetProperty("State").GetUInt32()==module.StateMachine.ActiveState!.ID&&
                    root.GetProperty("Shapes").GetArrayLength()==1&&root.GetProperty("PlayerY").GetSingle()==2,
                    $"{c.Key} exact territory and native phase {phase}");
                Check(export.Get(module,c.Zone,actor.InstanceID+1)==""&&export.Get(module,c.Zone+1,actor.InstanceID)=="",
                    $"{c.Key} phase {phase} wrong player/duty blocked");
            }
            // Unknown or crossed module/duty and phase layouts must not leak data.
            module.WorldState.CurrentZone=9999;export.Begin(module,0,actor);export.Observe(component,Aoe(new AOEShapeCircle(5)));export.End(module,actor);
            Check(export.Get(module,9999,actor.InstanceID)=="",$"{c.Key} wrong current zone rejected");
            module.WorldState.CurrentZone=(ushort)c.Zone;
            module.StateMachine.ActivePhaseIndex=c.Phases;export.Begin(module,0,actor);export.End(module,actor);
            Check(export.Get(module,c.Zone,actor.InstanceID)=="",$"{c.Key} unknown phase rejected");
            module.StateMachine.ActivePhaseIndex=0;module.StateMachine.Phases.Add(new());
            export.Begin(module,0,actor);export.End(module,actor);
            Check(export.Get(module,c.Zone,actor.InstanceID)=="",$"{c.Key} unexpected source phase count rejected");
            module.StateMachine.Phases.RemoveAt(module.StateMachine.Phases.Count-1);
        }
        var mod=new Endwalker.Ultimate.TOP.TOP();mod.WorldState.CurrentZone=1122;
        var p=mod.WorldState.Party.Player();p.PosRot=new(10,2,20,0);
        var comp=new GenericAOEs(mod);var v2=new DrawReferenceV2();
        void Begin()=>v2.Begin(mod,0,p);
        void End()=>v2.End(mod,p);
        string Get()=>v2.Get(mod,1122,p.InstanceID);
        Begin();v2.Observe(comp,Aoe(new AOEShapeCircle(5)));v2.Observe(comp,Aoe(new AOEShapeCircle(5)));
        v2.Observe(comp,Aoe(new AOEShapeDonut(3,8)));
        v2.Observe(comp,Aoe(new AOEShapeCone(12,new(MathF.PI/4),new(MathF.PI/2))));
        v2.Observe(comp,Aoe(new AOEShapeRect(40,-4,40,new(MathF.PI/2))));
        v2.Observe(comp,Aoe(new AOEShapeCross(100,5,new(MathF.PI/2))));
        End();
        using(var shapesDoc=JsonDocument.Parse(Get()))
        {
            var r=shapesDoc.RootElement;var shapes=r.GetProperty("Shapes");
            Check(shapes.GetArrayLength()==5,"V2 supports exact circle/donut/cone/signed rectangle/cross and dedup");
            Check(shapes[3].GetProperty("Back").GetSingle()==-4&&shapes[3].GetProperty("Front").GetSingle()==40&&
                shapes[3].GetProperty("HalfWidth").GetSingle()==40,
                "TOP native forward-only signed rectangle preserved");
            Check(shapes[4].GetProperty("Kind").GetInt32()==4&&shapes[4].GetProperty("Front").GetSingle()==100&&
                shapes[4].GetProperty("HalfWidth").GetSingle()==5&&shapes[4].GetProperty("Rotation").GetSingle()==.25f+MathF.PI/2,
                "native cross exact center, range, halfwidth and yaw offset");
            Check(r.GetProperty("PlaneSource").GetInt32()==0&&r.GetProperty("PlaneY").GetSingle()==2,
                "un-authored single plane uses sampled local player height");
        }
        mod.Bounds=new ArenaBoundsCustom{Y=.1f};
        Begin();End();
        using(var authored=JsonDocument.Parse(Get()))Check(authored.RootElement.GetProperty("PlaneSource").GetInt32()==1&&
            authored.RootElement.GetProperty("PlaneY").GetSingle()==.1f,"authored plane height retained exactly");
        mod.Bounds=new ArenaBoundsCustom{WorldProjectionLayers=[new()]};Begin();End();Check(Get()=="","layered custom arena rejected");
        mod.Bounds=new UnknownBounds();Begin();End();Check(Get()=="","unknown arena type rejected");
        mod.Bounds=new ArenaBoundsCircle{Y=float.PositiveInfinity};Begin();End();Check(Get()=="","nonfinite authored plane rejected");
        mod.Bounds=new ArenaBoundsSquare();Begin();End();Check(Get()!="","known single-plane square allowed");
        mod.Bounds=new ArenaBoundsCircle();
        Begin();
        v2.Observe(comp,Aoe(new AOEShapeCircle(5),risky:false));
        v2.Observe(comp,Aoe(new AOEShapeCircle(5){InvertForbiddenZone=true}));
        var custom=Aoe(new AOEShapeCircle(5));custom.ShapeDistance=new();v2.Observe(comp,custom);
        var layer=Aoe(new AOEShapeCircle(5));layer.ArenaProjectionLayer=1;v2.Observe(comp,layer);
        v2.Observe(comp,Aoe(new AOEShape()));v2.Observe(comp,Aoe(new AOEShapeCircle(float.NaN)));
        v2.Observe(comp,Aoe(new AOEShapeCross(5,7,new(0))));
        v2.Observe(comp,Aoe(new AOEShapeRect(2,-4,1,new(0))));
        v2.Observe(new GenericAOEs(new Endwalker.Ultimate.TOP.TOP()),Aoe(new AOEShapeCircle(5)));
        mod.HiddenComponents=[comp];v2.Observe(comp,Aoe(new AOEShapeCircle(5)));mod.HiddenComponents=null;
        End();using(var empty=JsonDocument.Parse(Get()))Check(empty.RootElement.GetProperty("Shapes").GetArrayLength()==0,"excluded shapes and wrong component owner stay excluded");
        Begin();for(int i=0;i<65;i++)v2.Observe(comp,Aoe(new AOEShapeCircle(5),i));End();Check(Get()=="","overflow fails closed");
        Begin();v2.Observe(comp,Aoe(new AOEShapeCircle(5)));mod.StateMachine.ActivePhaseIndex=1;End();Check(Get()=="","phase changed during collection fails closed");
        Begin();End();mod.StateMachine.ActivePhaseIndex=2;Check(Get()=="","phase changed after collection fails closed");
        Begin();End();mod.StateMachine.ActiveState=new(){ID=mod.StateMachine.ActiveState!.ID};Check(Get()=="","same ID but replaced actual state cannot replay");
        Begin();End();mod.StateMachine.ActiveState!.ID++;Check(Get()=="","same state with changed ID cannot replay");
        Begin();End();mod.WorldState.CurrentTime=mod.WorldState.CurrentTime.AddMilliseconds(1);Check(Get()=="","world sample changed");
        Begin();End();mod.Bounds=new ArenaBoundsCircle();Check(Get()=="","arena replaced");
        Begin();End();mod.Center=new(1,2);Check(Get()=="","arena center changed");
        Begin();End();p.PosRot.Y+=.1f;Check(Get()=="","sampled player floor changed");
        Begin();End();p.IsDeadOrDestroyed=true;Check(Get()=="","dead player blocked");p.IsDeadOrDestroyed=false;
        Begin();End();p.InCombat=false;Check(Get()=="","combat end blocked");p.InCombat=true;
        Begin();End();Thread.Sleep(300);Check(Get()=="","V2 stale wall time blocked");
        v2.Begin(mod,1,p);End();Check(Get()=="","nonlocal sample excluded");
        Begin();End();p.InstanceID++;Check(v2.Get(mod,1122,p.InstanceID-1)=="","same actor changed identity rejected");p.InstanceID--;
        Begin();End();mod.WorldState.Party.Current=new(){InstanceID=p.InstanceID,InCombat=true,PosRot=p.PosRot};Check(Get()=="","replaced player instance rejected");
    }
}

using System.Numerics;
namespace BossMod
{
    public class ArenaBounds{public float Y=float.NaN;}
    public class ArenaBoundsCircle:ArenaBounds {}
    public class ArenaBoundsSquare:ArenaBounds {}
    public class ArenaProjectionLayer {}
    public class ArenaBoundsCustom:ArenaBounds{public ArenaProjectionLayer[]? WorldProjectionLayers;}
    public class UnknownBounds:ArenaBounds {}
    public readonly record struct ActionID(uint ID);
    public class ActorCastInfo{public ActionID Action;public WPos LocXZ;public float RemainingTime;public bool EventHappened;}
    public readonly record struct ActorTetherInfo(uint ID,ulong Target);
    public class Actor{public uint OID;public ActorCastInfo? CastInfo;public ActorTetherInfo Tether;public ulong InstanceID=123;public bool InCombat=true;public bool IsDeadOrDestroyed;public Vector4 PosRot;public WPos Position=>new(PosRot.X,PosRot.Z);public Angle Rotation=>new(PosRot.W);}
    public class PartyState{public const int PlayerSlot=0,MaxPartySize=8;public Actor Current=new();public Actor Player()=>Current;public List<Actor> Other=[];public Actor? this[int slot]=>slot==0?Current:slot>0&&slot<=Other.Count?Other[slot-1]:null;public int FindSlot(ulong id)=>Current.InstanceID==id?0:Other.FindIndex(a=>a.InstanceID==id) is int i&&i>=0?i+1:-1;}
    public class ActorState{public Dictionary<ulong,Actor> Data=[];public Dictionary<ulong,Actor> Actors=>Data;public Actor? Find(ulong id)=>Data.GetValueOrDefault(id);}
    public class WorldState{public ushort CurrentZone=733;public DateTime CurrentTime=DateTime.UtcNow;public PartyState Party=new();public ActorState Actors=new();}
    public class StateMachine{public class State{public uint ID=1;} public class Phase{} public State? ActiveState=new(); public int ActivePhaseIndex; public List<Phase> Phases=Enumerable.Range(0,6).Select(_=>new Phase()).ToList(); public Phase? ActivePhase=>ActivePhaseIndex>=0&&ActivePhaseIndex<Phases.Count?Phases[ActivePhaseIndex]:null; public void SetPhases(int count)=>Phases=Enumerable.Range(0,count).Select(_=>new Phase()).ToList();}
    public class BossModule{public Actor PrimaryActor=new();public WorldState WorldState=new();public StateMachine StateMachine=new();public ArenaBounds Bounds=new ArenaBoundsCircle();public WPos Center;public HashSet<BossComponent>? HiddenComponents;public List<BossComponent> Components=[];public PartyState Raid=>WorldState.Party;}
    public record struct WDir(float X,float Z);
    public record struct WPos(float X,float Z){public static WPos operator +(WPos p,WDir d)=>new(p.X+d.X,p.Z+d.Z);public WPos Quantized(){const float gridSize=2000f/65535f;const float inv=1f/gridSize;return new(((int)MathF.Round(X*inv)-.5f)*gridSize,((int)MathF.Round(Z*inv)-.5f)*gridSize);}}
    public class BossComponent(BossModule module){public BossModule Module=module;}
    public record struct Angle(float Rad);
    public class AOEShape{public bool InvertForbiddenZone;}
    public class AOEShapeCircle(float r):AOEShape{public float Radius=r;}
    public class AOEShapeDonut(float inner,float outer):AOEShape{public float InnerRadius=inner,OuterRadius=outer;}
    public class AOEShapeCone(float radius,Angle angle,Angle offset):AOEShape{public float Radius=radius;public Angle HalfAngle=angle,DirectionOffset=offset;}
    public class AOEShapeRect(float front,float back,float width,Angle offset):AOEShape{public float LengthFront=front,LengthBack=back,HalfWidth=width;public Angle DirectionOffset=offset;}
    public class AOEShapeCross(float range,float width,Angle offset):AOEShape{public float Length=range,HalfWidth=width;public Angle DirectionOffset=offset;}
}
namespace BossMod.Stormblood.Ultimate.UCOB { public class UCOB:BossModule {} }
namespace BossMod.Stormblood.Ultimate.UWU { public class UWU:BossModule {public UWU(){StateMachine.SetPhases(5);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Shadowbringers.Ultimate.TEA { public class TEA:BossModule {public Actor? Alex;public Actor? AlexPrime()=>Alex;public TEA(){StateMachine.SetPhases(4);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Endwalker.Ultimate.DSW1 { public class DSW1:BossModule {public DSW1(){StateMachine.SetPhases(2);Bounds=new ArenaBoundsSquare();}} }
namespace BossMod.Endwalker.Ultimate.DSW2 { public class DSW2:BossModule {public DSW2(){StateMachine.SetPhases(7);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Endwalker.Ultimate.TOP { public class TOP:BossModule {} }
namespace BossMod.Dawntrail.Ultimate.FRU { public class FRU:BossModule {public FRU(){StateMachine.SetPhases(4);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Dawntrail.Ultimate.DMU { public class DMU:BossModule {public DMU(){StateMachine.SetPhases(5);Bounds=new ArenaBoundsCircle{Y=.1f};}} }
namespace BossMod.Components
{
    public class GenericKnockback(BossModule module):BossComponent(module)
    {
        public enum Kind{None,AwayFromOrigin,TowardsOrigin,DirBackward,DirForward,DirLeft,DirRight}
        public readonly record struct Knockback(WPos Origin,float Distance,DateTime Activation,AOEShape? Shape,Kind Kind,float MinDistance,object[] SafeWalls,ulong ActorID,int? ArenaProjectionLayer);
    }
    public class SimpleKnockbacks(BossModule module,uint action):GenericKnockback(module)
    {
        public int MaxCasts=99;public uint WatchedAction=action;public List<Knockback> Casters=[];
    }
    public class GenericTowers(BossModule module):BossComponent(module)
    {
        public record struct Tower(WPos Position,AOEShape Shape,ulong ActorID=0,int? ArenaProjectionLayer=null);
        public List<Tower> Towers=[];
        public virtual ReadOnlySpan<Tower> ActiveTowers(int slot,Actor actor)=>System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Towers);
    }
    public class GenericBaitAway(BossModule module):BossComponent(module)
    {
        public record struct Bait(Actor Source,Actor Target,AOEShape Shape,WDir Offset=default,int? Layer=null,DateTime Activation=default,Angle Rotation=default){public int? ResolveArenaProjectionLayer(BossModule module)=>Layer;}
        public List<Bait> CurrentBaits=[];public bool CenterAtTarget,IgnoreOtherBaits,OnlyShowOutlines;public bool AlwaysDrawOtherBaits=true;
        public WPos BaitOrigin(ref Bait b)=>(CenterAtTarget?b.Target:b.Source).Position+b.Offset;
    }
    public class GenericStackSpread(BossModule module):BossComponent(module)
    {
        public record struct Stack(Actor Target,float Radius,int? Layer=null){public int? ResolveArenaProjectionLayer(BossModule module)=>Layer;}
        public record struct Spread(Actor Target,float Radius,int? Layer=null){public int? ResolveArenaProjectionLayer(BossModule module)=>Layer;}
        public List<Stack> Stacks=[];public List<Spread> Spreads=[];
    }
    public class GenericAOEs(BossModule module):BossComponent(module)
    {
        public int NumCasts;
        public struct AOEInstance
        {
            public AOEShape Shape;public WPos Origin;public Angle Rotation;public DateTime Activation;public bool Risky;public object? ShapeDistance;public int? ArenaProjectionLayer;
        }
    }
}

namespace BossMod.Stormblood.Ultimate.UCOB { public class P2BahamutsFavorFireball(BossModule m):BossComponent(m){} public class P3TempestWing(BossModule m):BossComponent(m){} }
namespace BossMod.Stormblood.Ultimate.UWU { public class Mesohigh(BossModule m):BossComponent(m){} }
namespace BossMod.Shadowbringers.Ultimate.TEA { public class P1Drainage(BossModule m):BossComponent(m){} public class P3Inception1(BossModule m):BossComponent(m){} public class P3Inception3Sacrament(BossModule m):Components.GenericAOEs(m){} public class P4FateCalibrationBetaDebuffs(BossModule m):BossComponent(m){} public class P4FateProjection(BossModule m):BossComponent(m){public ulong[] Projections=new ulong[PartyState.MaxPartySize];public int ProjectionOwner(ulong id)=>Array.IndexOf(Projections,id);} }
namespace BossMod.Endwalker.Ultimate.DSW1 { public class HolyShieldBash(BossModule m):Components.GenericBaitAway(m){} public class HolyBladedance(BossModule m):Components.GenericBaitAway(m){} }
namespace BossMod.Endwalker.Ultimate.DSW2 { public class P3SoulTether(BossModule m):BossComponent(m){} }
namespace BossMod.Endwalker.Ultimate.TOP { public class P5Sigma(BossModule m):BossComponent(m){} public class P1ProgramLoop(BossModule m):BossComponent(m){} public class P5Delta(BossModule m):BossComponent(m){} public class P5OmegaBlaster(BossModule m):Components.GenericBaitAway(m){} public class P2OptimizedBladedance(BossModule m):Components.GenericBaitAway(m){} }
namespace BossMod.Dawntrail.Ultimate.FRU { public class P1Blastburn(BossModule m):BossComponent(m){public Actor? ObservedRulerCaster;} public class P2LightRampant(BossModule m):BossComponent(m){} public class P4DarklitDragonsong(BossModule m):BossComponent(m){} }
namespace BossMod.Dawntrail.Ultimate.DMU { public class BlackHole(BossModule m):Components.GenericBaitAway(m){} public class Gravitas(BossModule m):BossComponent(m){} public class TeleTrouncingTethers(BossModule m):BossComponent(m){} public class PulseWave(BossModule m):BossComponent(m){} }

using System.Numerics;
namespace BossMod
{
    public class ArenaBounds{public float Y=float.NaN;}
    public class ArenaBoundsCircle:ArenaBounds {}
    public class ArenaBoundsSquare:ArenaBounds {}
    public class ArenaProjectionLayer {}
    public class ArenaBoundsCustom:ArenaBounds{public ArenaProjectionLayer[]? WorldProjectionLayers;}
    public class UnknownBounds:ArenaBounds {}
    public class Actor{public ulong InstanceID=123;public bool InCombat=true;public bool IsDeadOrDestroyed;public Vector4 PosRot;}
    public class PartyState{public const int PlayerSlot=0;public Actor Current=new();public Actor Player()=>Current;}
    public class WorldState{public ushort CurrentZone=733;public DateTime CurrentTime=DateTime.UtcNow;public PartyState Party=new();}
    public class StateMachine{public class State{public uint ID=1;} public class Phase{} public State? ActiveState=new(); public int ActivePhaseIndex; public List<Phase> Phases=Enumerable.Range(0,6).Select(_=>new Phase()).ToList(); public Phase? ActivePhase=>ActivePhaseIndex>=0&&ActivePhaseIndex<Phases.Count?Phases[ActivePhaseIndex]:null; public void SetPhases(int count)=>Phases=Enumerable.Range(0,count).Select(_=>new Phase()).ToList();}
    public class BossModule{public WorldState WorldState=new();public StateMachine StateMachine=new();public ArenaBounds Bounds=new ArenaBoundsCircle();public WPos Center;public HashSet<Components.GenericAOEs>? HiddenComponents;}
    public record struct WPos(float X,float Z);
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
namespace BossMod.Shadowbringers.Ultimate.TEA { public class TEA:BossModule {public TEA(){StateMachine.SetPhases(4);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Endwalker.Ultimate.DSW1 { public class DSW1:BossModule {public DSW1(){StateMachine.SetPhases(2);Bounds=new ArenaBoundsSquare();}} }
namespace BossMod.Endwalker.Ultimate.DSW2 { public class DSW2:BossModule {public DSW2(){StateMachine.SetPhases(7);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Endwalker.Ultimate.TOP { public class TOP:BossModule {} }
namespace BossMod.Dawntrail.Ultimate.FRU { public class FRU:BossModule {public FRU(){StateMachine.SetPhases(4);Bounds=new ArenaBoundsCustom();}} }
namespace BossMod.Dawntrail.Ultimate.DMU { public class DMU:BossModule {public DMU(){StateMachine.SetPhases(5);Bounds=new ArenaBoundsCircle{Y=.1f};}} }
namespace BossMod.Components
{
    public class GenericAOEs(BossModule module)
    {
        public BossModule Module=module;
        public struct AOEInstance
        {
            public AOEShape Shape;public WPos Origin;public Angle Rotation;public bool Risky;public object? ShapeDistance;public int? ArenaProjectionLayer;
        }
    }
}

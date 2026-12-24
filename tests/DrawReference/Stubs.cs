namespace BossMod
{
    public class ArenaBoundsCircle {}
    public class Actor{public ulong InstanceID=123;public bool InCombat=true;public bool IsDeadOrDestroyed;}
    public class PartyState{public const int PlayerSlot=0;public Actor Current=new();public Actor Player()=>Current;}
    public class WorldState{public ushort CurrentZone=733;public DateTime CurrentTime=DateTime.UtcNow;public PartyState Party=new();}
    public class State{public uint ID=1;}
    public class StateMachine{public State? ActiveState=new();}
    public class BossModule{public WorldState WorldState=new();public StateMachine StateMachine=new();public object Bounds=new ArenaBoundsCircle();public HashSet<Components.GenericAOEs>? HiddenComponents;}
    public record struct WPos(float X,float Z);
    public record struct Angle(float Rad);
    public class AOEShape{public bool InvertForbiddenZone;}
    public class AOEShapeCircle(float r):AOEShape{public float Radius=r;}
    public class AOEShapeDonut(float inner,float outer):AOEShape{public float InnerRadius=inner,OuterRadius=outer;}
    public class AOEShapeCone(float radius,Angle angle,Angle offset):AOEShape{public float Radius=radius;public Angle HalfAngle=angle,DirectionOffset=offset;}
    public class AOEShapeRect(float front,float back,float width,Angle offset):AOEShape{public float LengthFront=front,LengthBack=back,HalfWidth=width;public Angle DirectionOffset=offset;}
}
namespace BossMod.Stormblood.Ultimate.UCOB { public class UCOB:BossModule {} }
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

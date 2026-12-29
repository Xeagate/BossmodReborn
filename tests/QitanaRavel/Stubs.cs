#pragma warning disable CS9113 // module geometry and metadata stubs intentionally ignore unrelated arguments
namespace BossMod
{
    public record struct WPos(float X, float Z);
    public record struct Angle(float Rad) { public static Angle operator -(Angle a) => new(-a.Rad); }
    public static class Angles { public static Angle Degrees(this float n) => new(n * MathF.PI / 180f); }
    public record Actor(uint OID, WPos Position);
    public record ActionID(uint ID);
    public record ActorCastEvent(ActionID Action);
    public class WorldState
    {
        public DateTime CurrentTime = new(2026, 1, 1);
        public DateTime FutureTime(double seconds) => CurrentTime.AddSeconds(seconds);
    }
    public class BossModule(WorldState ws, Actor primary, WPos center, ArenaBoundsCustom arena)
    {
        public WorldState WorldState { get; } = ws;
    }
    public record AOEShapeRect(float Length, float HalfWidth)
    {
        public object Distance(WPos pos, Angle rot) => new();
    }
    public class StateMachineBuilder(BossModule module)
    {
        public StateMachineBuilder TrivialPhase() => this;
        public StateMachineBuilder ActivateOnEnter<T>() => this;
    }
    public record Polygon(WPos Center, float Radius, int Segments);
    public record Rectangle(WPos Center, float Width, float Height);
    public class ArenaBoundsCustom(Polygon[] polygons, Rectangle[] exclusions)
    {
        public WPos Center => polygons[0].Center;
    }
    public static class CosPI { public const float Pi40th = 1; }
    public static class BossModuleInfo { public enum Maturity { Verified } public enum GroupType { CFC } }
    public class ModuleInfoAttribute(BossModuleInfo.Maturity maturity): Attribute
    {
        public string Contributors { get; set; } = "";
        public BossModuleInfo.GroupType GroupType { get; set; }
        public uint GroupID { get; set; }
        public uint NameID { get; set; }
    }
}
namespace BossMod.Components
{
    public class SimpleAOEGroups(BossModule module, uint[] aids, AOEShapeRect rect);
    public class SingleTargetDelayableCast(BossModule module, uint aid);
    public class RaidwideCast(BossModule module, uint aid);
    public class SimpleAOEs(BossModule module, uint aid, float radius);
    public class GenericAOEs(BossModule module)
    {
        public record struct AOEInstance(AOEShapeRect Shape, WPos Origin, Angle Rotation, DateTime Activation, object? shapeDistance = null);
        public WorldState WorldState => module.WorldState;
        public virtual ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => [];
        public virtual void OnActorEAnim(Actor actor, uint state) { }
        public virtual void OnEventCast(Actor caster, ActorCastEvent spell) { }
    }
}

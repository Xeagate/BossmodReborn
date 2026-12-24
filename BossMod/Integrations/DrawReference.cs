using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Optional visual reference only. Copy the same primitive that GenericAOEs already submits,
// without calling ActiveAOEs a second time, changing hints, or retaining a replay.
internal sealed class DrawReference
{
    internal const int MaxShapes = 64;
    internal const uint Territory = 733;
    internal sealed record Shape(int Kind, float X, float Z, float Rotation, float Radius, float Inner, float Front, float Back, float HalfWidth, float HalfAngle);
    internal sealed record Frame(int Version, uint Territory, ulong Player, Shape[] Shapes);
    private readonly List<Shape> _rows = [];
    private bool _collect;
    private bool _overflow;
    private Frame? _frame;
    private long _timestamp;
    private DateTime _worldTime;
    private uint _state;

    internal void Begin(BossModule module, int slot, Actor actor)
    {
        _collect = false;
        _frame = null;
        _rows.Clear();
        _overflow = false;
        _collect = slot == PartyState.PlayerSlot && module is Stormblood.Ultimate.UCOB.UCOB &&
            module.WorldState.CurrentZone == Territory && module.StateMachine.ActiveState != null &&
            actor == module.WorldState.Party.Player() && actor.InCombat && !actor.IsDeadOrDestroyed &&
            module.Bounds is ArenaBoundsCircle;
    }

    internal void Observe(GenericAOEs component, in GenericAOEs.AOEInstance aoe)
    {
        if (!_collect || _overflow || !aoe.Risky || aoe.ShapeDistance != null ||
            aoe.Shape.InvertForbiddenZone || aoe.ArenaProjectionLayer.HasValue ||
            component.Module.HiddenComponents?.Contains(component) == true)
            return;
        var x = aoe.Origin.X;
        var z = aoe.Origin.Z;
        var yaw = aoe.Rotation.Rad;
        Shape? shape = aoe.Shape switch
        {
            AOEShapeCircle s => new(0,x,z,0,s.Radius,0,0,0,0,0),
            AOEShapeDonut s => new(1,x,z,0,s.OuterRadius,s.InnerRadius,0,0,0,0),
            AOEShapeCone s => new(2,x,z,yaw+s.DirectionOffset.Rad,s.Radius,0,0,0,0,s.HalfAngle.Rad),
            AOEShapeRect s => new(3,x,z,yaw+s.DirectionOffset.Rad,0,0,s.LengthFront,s.LengthBack,s.HalfWidth,0),
            _ => null
        };
        if (shape == null || !Valid(shape) || _rows.Contains(shape)) return;
        if (_rows.Count >= MaxShapes) { _overflow = true; return; }
        _rows.Add(shape);
    }

    internal void End(BossModule module, Actor actor)
    {
        if (_collect && !_overflow && module.StateMachine.ActiveState is {} state)
        {
            _worldTime = module.WorldState.CurrentTime;
            _state = state.ID;
            _timestamp = Stopwatch.GetTimestamp();
            _frame = new(1,Territory,actor.InstanceID,_rows.ToArray());
        }
        _collect = false;
    }

    internal string Get(BossModule module, uint territory, ulong player)
    {
        var frame = _frame;
        var actor = module.WorldState.Party.Player();
        if (frame == null || player == 0 || frame.Player != player || territory != Territory ||
            module.WorldState.CurrentZone != Territory || module.WorldState.CurrentTime != _worldTime ||
            module.StateMachine.ActiveState?.ID != _state || actor?.InstanceID != player ||
            actor.IsDeadOrDestroyed || !actor.InCombat || Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds > 250)
            return "";
        return JsonSerializer.Serialize(frame);
    }

    private static bool Between(float f,float lo,float hi) => float.IsFinite(f) && f >= lo && f <= hi;
    internal static bool Valid(Shape s) => Between(s.X,-10000,10000) && Between(s.Z,-10000,10000) &&
        Between(s.Rotation,-MathF.Tau*2,MathF.Tau*2) && s.Kind switch
        {
            0 => Between(s.Radius,.5f,100),
            1 => Between(s.Radius,.5f,100) && Between(s.Inner,.5f,s.Radius) && s.Inner<s.Radius,
            2 => Between(s.Radius,.5f,100) && Between(s.HalfAngle,.01f,MathF.PI),
            3 => Between(s.Front,0,100) && Between(s.Back,0,100) && Between(s.Front+s.Back,.5f,100) && Between(s.HalfWidth,.25f,50),
            _ => false
        };
}

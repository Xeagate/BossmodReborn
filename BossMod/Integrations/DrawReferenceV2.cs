using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Optional read-only reference derived from the same local AI-hint sample.
// V1 is left untouched; this separate channel never re-evaluates ActiveAOEs.
internal sealed class DrawReferenceV2
{
    internal const int MaxShapes = DrawReference.MaxShapes;
    internal sealed record Frame(int Version, uint Territory, ulong Player, string Module, int Phase, uint State, int PlaneSource, float PlaneY, float PlayerY, DrawReference.Shape[] Shapes);

    internal sealed record Context(BossModule Module, Actor Actor, ulong PlayerId, ArenaBounds Bounds, WPos Center, DateTime WorldTime, StateMachine.State State, uint StateId,
        uint Territory, string ModuleKey, int Phase, int PlaneSource, float PlaneY, float PlayerY)
    {
        public bool Same(Context other) =>
            ReferenceEquals(Module, other.Module) && ReferenceEquals(Actor, other.Actor) && PlayerId == other.PlayerId &&
            ReferenceEquals(Bounds, other.Bounds) && Center == other.Center && WorldTime == other.WorldTime &&
            ReferenceEquals(State, other.State) && StateId == other.StateId &&
            Territory == other.Territory && ModuleKey == other.ModuleKey && Phase == other.Phase &&
            PlaneSource == other.PlaneSource && PlaneY == other.PlaneY && PlayerY == other.PlayerY;
    }

    // Exact module + territory pairs in the pinned seven-ultimate source.
    // Phase is the module's native zero-based index, not a guessed encounter label.
    internal static (string Key, int Phases) Scope(BossModule module, uint territory) => (territory,module) switch
    {
        (733, Stormblood.Ultimate.UCOB.UCOB) => ("UCOB",6),
        (777, Stormblood.Ultimate.UWU.UWU) => ("UWU",5),
        (887, Shadowbringers.Ultimate.TEA.TEA) => ("TEA",4),
        (968, Endwalker.Ultimate.DSW1.DSW1) => ("DSW1",2),
        (968, Endwalker.Ultimate.DSW2.DSW2) => ("DSW2",7),
        (1122, Endwalker.Ultimate.TOP.TOP) => ("TOP",6),
        (1238, Dawntrail.Ultimate.FRU.FRU) => ("FRU",4),
        (1363, Dawntrail.Ultimate.DMU.DMU) => ("DMU",5),
        _ => ("",0)
    };

    // Only the flat outline reference is exported. No terrain clip, path or
    // arena layering is inferred. DMU's authored Y is retained; default single
    // floors use the sampled local player height, as V1 did for UCoB.
    internal static Context? Capture(BossModule module, Actor? actor)
    {
        if (actor == null || actor != module.WorldState.Party.Player() ||
            actor.InstanceID is 0 or 0xE0000000 || actor.IsDeadOrDestroyed || !actor.InCombat ||
            module.StateMachine.ActiveState is not {} state || module.StateMachine.ActivePhase is null)
            return null;
        var territory = module.WorldState.CurrentZone;
        var scope = Scope(module, territory);
        var phase = module.StateMachine.ActivePhaseIndex;
        if (scope.Phases == 0 || module.StateMachine.Phases.Count != scope.Phases || phase < 0 || phase >= scope.Phases)
            return null;
        var bounds = module.Bounds;
        if (bounds is not (ArenaBoundsCircle or ArenaBoundsSquare or ArenaBoundsCustom { WorldProjectionLayers: null or { Length: 0 } }))
            return null;
        var playerY = actor.PosRot.Y;
        var authored = !float.IsNaN(bounds.Y);
        var planeY = authored ? bounds.Y : playerY;
        if (!Between(playerY,-10000,10000) || !Between(planeY,-10000,10000) ||
            !Between(module.Center.X,-10000,10000) || !Between(module.Center.Z,-10000,10000))
            return null;
        return new(module,actor,actor.InstanceID,bounds,module.Center,module.WorldState.CurrentTime,state,state.ID,
            territory,scope.Key,phase,authored?1:0,planeY,playerY);
    }

    // Only the native TEA Inception3 cross may carry a custom distance.
    // It is predicted before teleport, so export it only after exact actual
    // source pose corroborates the original same-frame native cross.
    private static bool ConfirmedInceptionCross(GenericAOEs component,in GenericAOEs.AOEInstance aoe)
    {
        if(component is not Shadowbringers.Ultimate.TEA.P3Inception3Sacrament sacrament||
            component.Module is not Shadowbringers.Ultimate.TEA.TEA tea||sacrament.NumCasts!=0||
            aoe.ShapeDistance==null||aoe.Shape is not AOEShapeCross {Length:100f,HalfWidth:8f,DirectionOffset.Rad:0f,InvertForbiddenZone:false}||
            aoe.ArenaProjectionLayer.HasValue||!aoe.Risky||aoe.Activation<=tea.WorldState.CurrentTime||
            tea.HiddenComponents?.Contains(component)==true||
            tea.AlexPrime() is not {} boss||boss.OID!=0x2C53||boss.IsDeadOrDestroyed||
            boss.InstanceID is 0 or 0xE0000000||!ReferenceEquals(tea.WorldState.Actors.Find(boss.InstanceID),boss)||
            !Between(boss.PosRot.X,-10000,10000)||!Between(boss.PosRot.Y,-10000,10000)||!Between(boss.PosRot.Z,-10000,10000)||
            boss.Position.Quantized()!=aoe.Origin||!Between(boss.Rotation.Rad,-MathF.Tau*2,MathF.Tau*2)||
            !Between(aoe.Rotation.Rad,-MathF.Tau*2,MathF.Tau*2)||
            MathF.Abs(MathF.IEEERemainder(boss.Rotation.Rad-aoe.Rotation.Rad,MathF.PI/2))>.01f)
            return false;
        foreach(var c in tea.Components)if(ReferenceEquals(c,component))return true;
        return false;
    }
    private (GenericAOEs Component,GenericAOEs.AOEInstance Aoe,DrawReference.Shape Row)? _confirmedCustom;
    private readonly List<DrawReference.Shape> _rows = [];
    private Context? _collect;
    private Context? _completed;
    private bool _overflow;
    private Frame? _frame;
    private long _timestamp;

    internal void Begin(BossModule module, int slot, Actor actor)
    {
        _collect = null;
        _completed = null;
        _frame = null;
        _rows.Clear();
        _confirmedCustom=null;
        _overflow = false;
        if (slot == PartyState.PlayerSlot)
            _collect = Capture(module, actor);
    }

    internal void Observe(GenericAOEs component, in GenericAOEs.AOEInstance aoe)
    {
        if (_collect is not {} current || !ReferenceEquals(component.Module,current.Module) ||
            _overflow || !aoe.Risky || aoe.Shape.InvertForbiddenZone ||
            aoe.ArenaProjectionLayer.HasValue || component.Module.HiddenComponents?.Contains(component) == true)
            return;
        bool custom=aoe.ShapeDistance!=null;
        if(custom&&(!ConfirmedInceptionCross(component,aoe)||_confirmedCustom.HasValue))return;
        var x=aoe.Origin.X;
        var z=aoe.Origin.Z;
        var yaw=aoe.Rotation.Rad;
        DrawReference.Shape? shape=aoe.Shape switch
        {
            AOEShapeCircle s=>new(0,x,z,0,s.Radius,0,0,0,0,0),
            AOEShapeDonut s=>new(1,x,z,0,s.OuterRadius,s.InnerRadius,0,0,0,0),
            AOEShapeCone s=>new(2,x,z,yaw+s.DirectionOffset.Rad,s.Radius,0,0,0,0,s.HalfAngle.Rad),
            AOEShapeRect s=>new(3,x,z,yaw+s.DirectionOffset.Rad,0,0,s.LengthFront,s.LengthBack,s.HalfWidth,0),
            AOEShapeCross s=>new(4,x,z,yaw+s.DirectionOffset.Rad,0,0,s.Length,0,s.HalfWidth,0),
            _=>null
        };
        if (shape == null || !Valid(shape)) return;
        if(_rows.Contains(shape))
        {
            // An independently sampled ordinary identical shape remains valid
            // even if the special observation later expires.
            if(!custom&&_confirmedCustom is {} same&&same.Row==shape)_confirmedCustom=null;
            return;
        }
        if (_rows.Count >= MaxShapes) { _overflow=true; return; }
        _rows.Add(shape);
        if(custom)_confirmedCustom=(component,aoe,shape);
    }

    internal void End(BossModule module, Actor actor)
    {
        if (_collect is {} start && !_overflow && Capture(module,actor) is {} end && start.Same(end))
        {
            if(_confirmedCustom is {} custom&&!ConfirmedInceptionCross(custom.Component,custom.Aoe))
            {
                _rows.Remove(custom.Row);
                _confirmedCustom=null;
            }
            _completed=end;
            _timestamp=Stopwatch.GetTimestamp();
            _frame=new(2,end.Territory,end.Actor.InstanceID,end.ModuleKey,end.Phase,end.StateId,
                end.PlaneSource,end.PlaneY,end.PlayerY,_rows.ToArray());
        }
        _collect=null;
    }

    internal string Get(BossModule module, uint territory, ulong player)
    {
        var frame=_frame;
        if (frame == null || _completed is not {} completed || territory != frame.Territory || player != frame.Player ||
            Capture(module,module.WorldState.Party.Player()) is not {} now || !completed.Same(now) ||
            Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds > 250)
            return "";
        // Retain already-valid original rows even if the new special source
        // becomes stale in the same sampled context.
        if(_confirmedCustom is {} custom&&!ConfirmedInceptionCross(custom.Component,custom.Aoe))
        {
            var rows=new List<DrawReference.Shape>(frame.Shapes);
            rows.Remove(custom.Row);
            return JsonSerializer.Serialize(frame with {Shapes=rows.ToArray()});
        }
        return JsonSerializer.Serialize(frame);
    }

    private static bool Between(float f,float lo,float hi)=>float.IsFinite(f)&&f>=lo&&f<=hi;
    internal static bool Valid(DrawReference.Shape s)
    {
        if (!Between(s.X,-10000,10000)||!Between(s.Z,-10000,10000)||!Between(s.Rotation,-MathF.Tau*2,MathF.Tau*2)||
            !Between(s.Radius,0,100)||!Between(s.Inner,0,100)||!Between(s.Front,-100,100)||!Between(s.Back,-100,100)||
            !Between(s.HalfWidth,0,50)||!Between(s.HalfAngle,0,MathF.PI)) return false;
        return s.Kind switch
        {
            0=>s.Radius>=.5f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            1=>s.Radius>=.5f&&s.Inner>=.5f&&s.Inner<s.Radius&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            2=>s.Radius>=.5f&&s.HalfAngle>=.01f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0,
            // Native rectangle uses signed -back <= forward <= front.
            3=>s.Front+s.Back>=.5f&&s.Front+s.Back<=100&&s.HalfWidth>=.25f&&s.Radius==0&&s.Inner==0&&s.HalfAngle==0,
            // Native cross is the union of two +/-range arms of +/-halfWidth.
            4=>s.Front>=.5f&&s.Front<=100&&s.Back==0&&s.HalfWidth>=.25f&&s.HalfWidth<s.Front&&s.Radius==0&&s.Inner==0&&s.HalfAngle==0,
            _=>false
        };
    }
}

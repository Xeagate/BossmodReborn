using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Separate informational stack/spread channel. It reads the live lists used by
// GenericStackSpread.DrawArenaForeground, never computes assignments or safe spots.
internal sealed class DrawTargetReference
{
    internal const int MaxRows = 64;
    internal sealed record Row(int Kind, ulong Target, float X, float Z, float Radius);
    internal sealed record Frame(int Version, uint Territory, ulong Player, string Module, int Phase, uint State, int PlaneSource, float PlaneY, float PlayerY, Row[] Targets);
    private DrawReferenceV2.Context? _start, _completed;
    private Frame? _frame;
    private long _timestamp;

    private static bool Finite(float f, float min, float max) => float.IsFinite(f) && f >= min && f <= max;

    private static Row[]? Collect(BossModule module)
    {
        var rows = new List<Row>();
        bool Add(Actor? target, float radius, int? layer, int kind)
        {
            if (target == null || target.IsDeadOrDestroyed || target.InstanceID is 0 or 0xE0000000 ||
                layer.HasValue || !Finite(radius,.5f,100) || !Finite(target.PosRot.X,-10000,10000) ||
                !Finite(target.PosRot.Y,-10000,10000) || !Finite(target.PosRot.Z,-10000,10000))
                return true; // deliberately unsupported rows are never approximated.
            var slot = module.Raid.FindSlot(target.InstanceID);
            if (slot < 0 || slot >= PartyState.MaxPartySize || !ReferenceEquals(module.Raid[slot],target))
                return true;
            // Exact quantized position used by the native BMR visual.
            var p = target.Position.Quantized();
            if (!Finite(p.X,-10000,10000) || !Finite(p.Z,-10000,10000)) return true;
            var row = new Row(kind,target.InstanceID,p.X,p.Z,radius);
            if (rows.Contains(row)) return true;
            if (rows.Count>=MaxRows) return false;
            rows.Add(row);
            return true;
        }
        foreach (var component in module.Components)
        {
            if (component is not GenericStackSpread ss || !ReferenceEquals(ss.Module,module) ||
                module.HiddenComponents?.Contains(ss)==true)
                continue;
            // Do not represent unconfirmed nonparty, dead, custom layer, capacity
            // and participation rules as movement/assignment information.
            foreach (var stack in ss.Stacks)
                if (stack.Target!=null && !Add(stack.Target,stack.Radius,stack.ResolveArenaProjectionLayer(module),0)) return null;
            foreach (var spread in ss.Spreads)
                if (spread.Target!=null && !Add(spread.Target,spread.Radius,spread.ResolveArenaProjectionLayer(module),1)) return null;
        }
        return rows.ToArray();
    }

    internal void Begin(BossModule module,int slot,Actor actor)
    {
        _frame=null; _start=null; _completed=null;
        if (slot==PartyState.PlayerSlot) _start=DrawReferenceV2.Capture(module,actor);
    }
    internal void End(BossModule module,Actor actor)
    {
        if (_start is {} start && DrawReferenceV2.Capture(module,actor) is {} end && start.Same(end) && Collect(module) is {} rows)
        {
            _completed=end; _timestamp=Stopwatch.GetTimestamp();
            _frame=new(1,end.Territory,end.PlayerId,end.ModuleKey,end.Phase,end.StateId,end.PlaneSource,end.PlaneY,end.PlayerY,rows);
        }
        _start=null;
    }
    internal string Get(BossModule module,uint territory,ulong player)
    {
        var f=_frame;
        if (f==null || _completed is not {} end || f.Territory!=territory || f.Player!=player ||
            DrawReferenceV2.Capture(module,module.WorldState.Party.Player()) is not {} now || !end.Same(now) ||
            Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds>250 ||
            Collect(module) is not {} fresh || !f.Targets.SequenceEqual(fresh))
            return "";
        return JsonSerializer.Serialize(f);
    }
}

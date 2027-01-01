using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Informational native tower and circular bait geometry only. No assignment,
// safe zone, target choice, action, path, or changes to encounter state.
internal sealed class DrawCircleReference
{
    internal const int MaxRows=64;
    internal sealed record Row(int Kind,float X,float Z,float Radius);
    internal sealed record Frame(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Circles);
    private DrawReferenceV2.Context? _start,_completed;
    private Frame? _frame;
    private long _timestamp;

    private static bool In(float v,float lo,float hi)=>float.IsFinite(v)&&v>=lo&&v<=hi;
    private static bool ActualActor(BossModule m,Actor? a)=>a!=null&&!a.IsDeadOrDestroyed&&a.InstanceID is not (0 or 0xE0000000)&&
        ReferenceEquals(m.WorldState.Actors.Find(a.InstanceID),a)&&In(a.PosRot.X,-10000,10000)&&In(a.PosRot.Y,-10000,10000)&&In(a.PosRot.Z,-10000,10000);
    private static bool PartyActor(BossModule m,Actor? a)
    {
        if(!ActualActor(m,a))return false;
        var slot=m.Raid.FindSlot(a!.InstanceID);
        return slot>=0&&slot<PartyState.MaxPartySize&&ReferenceEquals(m.Raid[slot],a);
    }
    private static Row[]? Collect(BossModule m,Actor player)
    {
        var rows=new List<Row>();
        bool Add(int kind,WPos position,AOEShapeCircle shape)
        {
            if(shape.InvertForbiddenZone||!In(shape.Radius,.5f,100)||!In(position.X,-10000,10000)||!In(position.Z,-10000,10000))return true;
            var row=new Row(kind,position.X,position.Z,shape.Radius);
            if(rows.Contains(row))return true;
            if(rows.Count>=MaxRows)return false;
            rows.Add(row);return true;
        }
        foreach(var component in m.Components)
        {
            if(!ReferenceEquals(component.Module,m)||m.HiddenComponents?.Contains(component)==true)continue;
            if(m.WorldState.CurrentZone is 733 or 887 or 968 or 1122 or 1238 or 1363 && m is not Endwalker.Ultimate.DSW1.DSW1 && component is GenericTowers towers)
            {
                // ActiveTowers is the native visual list; current ultimate modules
                // use its base data view. No capacity/forbidden-player assessment.
                foreach(ref readonly var t in towers.ActiveTowers(PartyState.PlayerSlot,player))
                {
                    if(t.ArenaProjectionLayer.HasValue||t.Shape is not AOEShapeCircle circle)continue;
                    if(t.ActorID!=0&&!ActualActor(m,m.WorldState.Actors.Find(t.ActorID)))continue;
                    if(!Add(0,t.Position,circle))return null;
                }
            }
            if(m is not Endwalker.Ultimate.DSW1.DSW1 && component is GenericBaitAway baits)
            {
                foreach(var listed in baits.CurrentBaits)
                {
                    var bait=listed;
                    // Use exact native BaitOrigin and actual actor identity. Only
                    // own or normally visible other bait outlines, no clip tests.
                    if(bait.Shape is not AOEShapeCircle circle||!ActualActor(m,bait.Source)||!PartyActor(m,bait.Target)||
                        bait.ResolveArenaProjectionLayer(m).HasValue||
                        (bait.Target!=player&&(baits.IgnoreOtherBaits||!baits.OnlyShowOutlines&&!baits.AlwaysDrawOtherBaits)))continue;
                    if(!Add(1,baits.BaitOrigin(ref bait),circle))return null;
                }
            }
        }
        return rows.ToArray();
    }

    internal void Begin(BossModule m,int slot,Actor a)
    {
        _frame=null;_start=null;_completed=null;
        if(slot==PartyState.PlayerSlot)_start=DrawReferenceV2.Capture(m,a);
    }
    internal void End(BossModule m,Actor a)
    {
        if(_start is {} start&&DrawReferenceV2.Capture(m,a) is {} end&&start.Same(end)&&Collect(m,a) is {} rows)
        {
            _completed=end;_timestamp=Stopwatch.GetTimestamp();
            _frame=new(1,end.Territory,end.PlayerId,end.ModuleKey,end.Phase,end.StateId,end.PlaneSource,end.PlaneY,end.PlayerY,rows);
        }
        _start=null;
    }
    internal string Get(BossModule m,uint territory,ulong player)
    {
        var f=_frame;
        if(f==null||_completed is not {} end||f.Territory!=territory||f.Player!=player||
            DrawReferenceV2.Capture(m,m.WorldState.Party.Player()) is not {} now||!end.Same(now)||
            Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds>250||Collect(m,now.Actor) is not {} fresh||!f.Circles.SequenceEqual(fresh))return "";
        return JsonSerializer.Serialize(f);
    }
}

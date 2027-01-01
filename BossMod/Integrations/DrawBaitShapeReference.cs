using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Narrow observed native bait reference. Existing generic/circular channels unchanged.
internal sealed class DrawBaitShapeReference
{
    internal const int MaxRows=64;
    internal sealed record Row(int Kind,float X,float Z,float Rotation);
    internal sealed record Frame(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Baits);
    private DrawReferenceV2.Context? _start,_completed;
    private Frame? _frame;
    private long _timestamp;
    private static bool In(float f,float lo,float hi)=>float.IsFinite(f)&&f>=lo&&f<=hi;
    private static bool Actual(BossModule m,Actor? a)=>a!=null&&!a.IsDeadOrDestroyed&&a.InstanceID is not (0 or 0xE0000000)&&
        ReferenceEquals(m.WorldState.Actors.Find(a.InstanceID),a)&&In(a.PosRot.X,-10000,10000)&&In(a.PosRot.Y,-10000,10000)&&In(a.PosRot.Z,-10000,10000);
    private static bool Party(BossModule m,Actor a)
    {
        var slot=m.Raid.FindSlot(a.InstanceID);
        return slot>=0&&slot<PartyState.MaxPartySize&&ReferenceEquals(m.Raid[slot],a);
    }
    private static bool Tether(Actor a,Actor b)=>a.Tether.ID==84&&a.Tether.Target==b.InstanceID;
    private static int Kind(string key,GenericBaitAway c,in GenericBaitAway.Bait b)
    {
        // The static geometry is separately verified against native source and
        // actual shape values, not accepted from arbitrary component inputs.
        if(b.Shape.InvertForbiddenZone)return -1;
        return (key,c,b.Shape) switch
        {
            ("DSW1",Endwalker.Ultimate.DSW1.HolyShieldBash,AOEShapeRect {LengthFront:80f,LengthBack:0f,HalfWidth:4f,DirectionOffset.Rad:0f})
                when b.Source.OID==0x3139&&Tether(b.Source,b.Target)=>0,
            ("DSW1",Endwalker.Ultimate.DSW1.HolyBladedance,AOEShapeCone {Radius:16f,HalfAngle.Rad:var a,DirectionOffset.Rad:0f})
                when b.Source.OID==0x3139&&MathF.Abs(a-MathF.PI/4)<.0001f=>1,
            ("TOP",Endwalker.Ultimate.TOP.P2OptimizedBladedance,AOEShapeCone {Radius:100f,HalfAngle.Rad:var a,DirectionOffset.Rad:0f})
                when b.Source.OID is 0x3D62 or 0x3D63&&MathF.Abs(a-MathF.PI/4)<.0001f&&Tether(b.Source,b.Target)=>2,
            ("DMU",Dawntrail.Ultimate.DMU.BlackHole,AOEShapeRect {LengthFront:125f,LengthBack:0f,HalfWidth:3f,DirectionOffset.Rad:0f})
                when b.Source.OID==0x4C38&&Tether(b.Source,b.Target)=>3,
            _=>-1
        };
    }
    private static Row[]? Collect(BossModule m,Actor player,string key)
    {
        var rows=new List<Row>();
        foreach(var component in m.Components)
        {
            if(component is not GenericBaitAway c||!ReferenceEquals(c.Module,m)||m.HiddenComponents?.Contains(c)==true)continue;
            foreach(var listed in c.CurrentBaits)
            {
                var b=listed;
                if(!Actual(m,b.Source)||!Actual(m,b.Target)||Party(m,b.Source)||!Party(m,b.Target)||b.Source.Position==b.Target.Position||
                    b.Activation<=m.WorldState.CurrentTime||b.ResolveArenaProjectionLayer(m).HasValue||
                    (b.Target!=player&&(c.IgnoreOtherBaits||!c.OnlyShowOutlines&&!c.AlwaysDrawOtherBaits)))continue;
                var kind=Kind(key,c,b);
                if(kind<0)continue;
                var origin=c.BaitOrigin(ref b);var yaw=b.Rotation.Rad;
                if(!In(origin.X,-10000,10000)||!In(origin.Z,-10000,10000)||!In(yaw,-MathF.Tau*2,MathF.Tau*2))continue;
                var row=new Row(kind,origin.X,origin.Z,yaw);
                if(rows.Contains(row))continue;
                if(rows.Count>=MaxRows)return null;
                rows.Add(row);
            }
        }
        return rows.ToArray();
    }
    internal void Begin(BossModule m,int slot,Actor actor)
    {
        _frame=null;_start=null;_completed=null;
        if(slot==PartyState.PlayerSlot)_start=DrawReferenceV2.Capture(m,actor);
    }
    internal void End(BossModule m,Actor actor)
    {
        if(_start is {} start&&DrawReferenceV2.Capture(m,actor) is {} end&&start.Same(end)&&
            end.ModuleKey is "DSW1" or "TOP" or "DMU"&&Collect(m,actor,end.ModuleKey) is {} rows)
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
            Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds>250||Collect(m,now.Actor,now.ModuleKey) is not {} fresh||!f.Baits.SequenceEqual(fresh))return "";
        return JsonSerializer.Serialize(f);
    }
}

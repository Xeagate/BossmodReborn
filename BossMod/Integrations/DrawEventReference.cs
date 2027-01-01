using System.Diagnostics;
using System.Text.Json;
using BossMod.Components;

namespace BossMod;

// Separate informational geometry from already observed state. No event hook,
// landing point, movement, safety check, or inferred tether assignment.
internal sealed class DrawEventReference
{
    internal const int MaxRows=64;
    internal sealed record Row(int Kind,float X,float Z,float ToX,float ToZ,float Distance);
    internal sealed record Frame(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Events);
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
    private static bool Active<T>(BossModule m) where T:BossComponent
    {
        foreach(var c in m.Components)
            if(c is T&&ReferenceEquals(c.Module,m)&&m.HiddenComponents?.Contains(c)!=true)return true;
        return false;
    }
    private static bool Tether(BossModule m,string key,Actor source,Actor target)
    {
        bool sp=Party(m,source),tp=Party(m,target);
        return (key,source.Tether.ID) switch
        {
            ("UCOB",5)=>!sp&&tp&&source.OID==0x1FE3&&Active<Stormblood.Ultimate.UCOB.P2BahamutsFavorFireball>(m),
            ("UWU",4)=>!sp&&tp&&source.OID is 0x2212 or 0x2213&&Active<Stormblood.Ultimate.UWU.Mesohigh>(m),
            ("TEA",3)=>!sp&&tp&&source.OID==0x2C49&&Active<Shadowbringers.Ultimate.TEA.P1Drainage>(m),
            ("DSW1",84)=>!sp&&tp&&source.OID==0x3139&&Active<Endwalker.Ultimate.DSW1.HolyShieldBash>(m),
            ("DSW2",84)=>!sp&&tp&&source.OID is 0x313D or 0x313E&&Active<Endwalker.Ultimate.DSW2.P3SoulTether>(m),
            ("TOP",222)=>sp&&tp&&Active<Endwalker.Ultimate.TOP.P5Sigma>(m),
            ("FRU",110)=>sp&&tp&&(Active<Dawntrail.Ultimate.FRU.P2LightRampant>(m)||Active<Dawntrail.Ultimate.FRU.P4DarklitDragonsong>(m)),
            ("FRU",111)=>sp&&tp&&Active<Dawntrail.Ultimate.FRU.P2LightRampant>(m),
            ("DMU",45)=>!sp&&tp&&source.OID==0x4C31&&(Active<Dawntrail.Ultimate.DMU.Gravitas>(m)||Active<Dawntrail.Ultimate.DMU.TeleTrouncingTethers>(m)||Active<Dawntrail.Ultimate.DMU.PulseWave>(m)),
            _=>false
        };
    }
    private static bool Knockback(string key,uint aid,float distance)=>(key,aid,distance) switch
    {
        ("UWU",11111,24f) or ("UWU",11144,10f) or ("DSW1",25308,16f) or ("DSW2",25308,16f) or ("DMU",50167,15f)=>true,
        _=>false
    };
    private static Row[]? Collect(BossModule m,string key)
    {
        var rows=new List<Row>();
        bool Add(Row row)
        {
            if(rows.Contains(row))return true;
            if(rows.Count>=MaxRows)return false;
            rows.Add(row);return true;
        }
        foreach(var component in m.Components)
        {
            if(component is not SimpleKnockbacks kb||kb.MaxCasts<=0||!ReferenceEquals(kb.Module,m)||m.HiddenComponents?.Contains(kb)==true)continue;
            // Native SimpleKnockbacks list is populated by OnCastStarted and
            // removed by OnCastFinished. Require still-current original cast.
            foreach(var k in kb.Casters)
            {
                if(!Knockback(key,kb.WatchedAction,k.Distance)||k.Kind!=GenericKnockback.Kind.AwayFromOrigin||k.Shape!=null||k.MinDistance!=0||
                    k.SafeWalls.Length!=0||k.ArenaProjectionLayer.HasValue||k.Activation<m.WorldState.CurrentTime||
                    !In(k.Origin.X,-10000,10000)||!In(k.Origin.Z,-10000,10000))continue;
                var caster=m.WorldState.Actors.Find(k.ActorID);
                if(!Actual(m,caster)||caster!.CastInfo is not {} cast||cast.Action.ID!=kb.WatchedAction||cast.EventHappened||
                    !In(cast.RemainingTime,.001f,1000)||cast.LocXZ!=k.Origin)continue;
                if(!Add(new(0,k.Origin.X,k.Origin.Z,0,0,k.Distance)))return null;
            }
        }
        foreach(var source in m.WorldState.Actors.Actors.Values)
        {
            if(source.Tether.ID==0||!Actual(m,source)||source.Tether.Target==source.InstanceID)continue;
            var target=m.WorldState.Actors.Find(source.Tether.Target);
            if(!Actual(m,target)||!Tether(m,key,source,target!))continue;
            var a=source.Position;var z=target!.Position;
            if(a==z)continue;
            if(!Add(new(1,a.X,a.Z,z.X,z.Z,0)))return null;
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
        if(_start is {} start&&DrawReferenceV2.Capture(m,actor) is {} end&&start.Same(end)&&Collect(m,end.ModuleKey) is {} rows)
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
            Stopwatch.GetElapsedTime(_timestamp).TotalMilliseconds>250||Collect(m,now.ModuleKey) is not {} fresh||!f.Events.SequenceEqual(fresh))return "";
        return JsonSerializer.Serialize(f);
    }
}

// Narrow synthetic host with actual signatures from pinned BMR Actor.cs, BossComponent.cs,
// BossModule.cs, PartyState.cs and Ex8/M10S module drawing methods. Not a live game/SDK build.
namespace BossMod {
    public enum ActorType { Player, Enemy }
    public record struct WPos(float X,float Z);
    public sealed record ActionID(uint ID);
    public sealed class ActorCastInfo
    {
        public ActionID Action=new(0);public ulong TargetID;public float TotalTime,ElapsedTime;
        public float RemainingTime=>TotalTime-ElapsedTime;
        public bool Spell=true;public bool IsSpell()=>Spell;
    }
    public sealed class Actor
    {
        public ulong InstanceID;public uint OID;public ActorType Type;public bool IsDead,IsDestroyed;public bool InCombat=true;
        public bool IsDeadOrDestroyed=>IsDead||IsDestroyed;
        public ActorCastInfo? CastInfo;public WPos Position;
    }
    public sealed class PartyState
    {
        public const int MaxPartySize=8;
        private readonly Actor?[] members=new Actor?[MaxPartySize];
        public Actor? this[int s] {get=>members[s];set=>members[s]=value;}
        public int FindSlot(ulong id)=>Array.FindIndex(members,a=>a!=null&&a.InstanceID==id);
    }
    public sealed class StateMachine {public object? ActiveState=new();}
    public sealed class WorldState {public uint CurrentZone=1323;}
    public sealed class MiniArena
    {
        public readonly List<(WPos Center,float Radius,uint Color,float Thickness)> Draws=[];
        public void ZoneCircleOutline(WPos pos,float radius,uint color=0,float thickness=1)=>Draws.Add((pos,radius,color,thickness));
    }
    public class BossModule
    {
        public readonly WorldState WorldState=new();
        public readonly StateMachine StateMachine=new();
        public readonly PartyState Raid=new();
        public readonly List<Actor> EnemiesList=[];
        public readonly MiniArena Arena=new();
        public List<Actor> Enemies(uint oid)=>EnemiesList.Where(a=>a.OID==oid).ToList();
    }
    public sealed class TextHints
    {
        public readonly List<string> Warnings=[];
        public void Add(string text,bool risk=true)=>Warnings.Add(text);
    }
    public class BossComponent(BossModule module)
    {
        protected BossModule Module=>module;
        protected PartyState Raid=>module.Raid;
        protected WorldState WorldState=>module.WorldState;
        protected MiniArena Arena=>module.Arena;
        public virtual void AddHints(int slot,Actor actor,TextHints hints){}
        public virtual void DrawArenaForeground(int pcSlot,Actor pc){}
    }
}
namespace BossMod.Dawntrail.Savage.M10STheXtremes
{
    public enum OID : uint { Helper=0x233C }
    public enum AID : uint { Bailout1=46512, Bailout2=46513 }
    public class M10STheXtremes:BossMod.BossModule {}
}

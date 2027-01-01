using BossMod.AI;
using BossMod.Autorotation;
using BossMod.Pathfinding;
using System.Text.Json;

namespace BossMod;

sealed partial class IPCProvider : IDisposable
{
    private static readonly JsonSerializerOptions _jsonOptions = Serialization.BuildSerializationOptions();
    private Action? _disposeActions;

    public IPCProvider(BossModuleManager bossmod, AIHints hints, PlanManager autorotation, MovementOverride movement, AIManager ai, ObstacleMapManager obstacles, ActionManagerEx amex)
    {
        Register("Provider.Identity", () => IndependentIdentity.InternalName);
        RegisterTimeline(bossmod);
        Register<uint, ulong, string>("Draw.ReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawReference.Get(module, territory, player) : "");
        Register<uint, ulong, string>("Draw.ReferenceV2", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawReferenceV2.Get(module, territory, player) : "");
        Register<uint, ulong, string>("Draw.TargetReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawTargetReference.Get(module, territory, player) : "");
        Register<uint, ulong, string>("Draw.CircleReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawCircleReference.Get(module, territory, player) : "");
        Register<uint, ulong, string>("Draw.EventReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawEventReference.Get(module, territory, player) : "");
        Register<uint, ulong, string>("Draw.BaitShapeReferenceV1", (territory, player) => bossmod.ActiveModule is {} module ? module.DrawBaitShapeReference.Get(module, territory, player) : "");
        RegisterHints(bossmod, hints, autorotation);
        Register("Hints.ShouldHoldExternalActionForGaze", (ulong actorId) => amex.ShouldHoldExternalActionForGaze(actorId));
        Register<ulong, uint, ulong, int>("Hints.GetExternalActionBlockReason", amex.GetExternalActionBlockReason);
        RegisterMovement(hints, movement, ai);
        RegisterConfiguration();
        RegisterPresets(autorotation, ai);
        RegisterObstacles(obstacles);
        RegisterPlans(bossmod, autorotation);
    }

    public void Dispose() => _disposeActions?.Invoke();

    private void Register<TRet>(string name, Func<TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    private void Register<T1, TRet>(string name, Func<T1, TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    private void Register<T1, T2, TRet>(string name, Func<T1, T2, TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, T2, TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    private void Register<T1, T2, T3, TRet>(string name, Func<T1, T2, T3, TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, T2, T3, TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    private void Register<T1, T2, T3, T4, TRet>(string name, Func<T1, T2, T3, T4, TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, T2, T3, T4, TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    private void Register<T1, T2, T3, T4, T5, TRet>(string name, Func<T1, T2, T3, T4, T5, TRet> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, T2, T3, T4, T5, TRet>(IndependentIdentity.Ipc(name));
        p.RegisterFunc(func);
        _disposeActions += p.UnregisterFunc;
    }

    //private void Register(string name, Action func)
    //{
    //    var p = Service.PluginInterface.GetIpcProvider<object>(IndependentIdentity.Ipc(name));
    //    p.RegisterAction(func);
    //    _disposeActions += p.UnregisterAction;
    //}

    private void Register<T1>(string name, Action<T1> func)
    {
        var p = Service.PluginInterface.GetIpcProvider<T1, object>(IndependentIdentity.Ipc(name));
        p.RegisterAction(func);
        _disposeActions += p.UnregisterAction;
    }
}

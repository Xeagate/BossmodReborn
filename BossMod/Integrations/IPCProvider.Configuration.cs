namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterConfiguration()
    {
        var config = Service.Config;
        Register("Config.Get", (string path) => config.TryFind(path, out var setting) ? ConfigValues.Format(setting.Field, config.GetValue(setting)) : null);
        Register("Config.Set", (string path, string value) => config.TryFind(path, out var setting) && ConfigValues.TryParse(setting.Field, value, out var parsed, out _) && config.Set(setting, parsed));
        Register("Config.SetTemporary", (string owner, string path, string value) => !string.IsNullOrEmpty(owner) && config.TryFind(path, out var setting)
            && ConfigValues.TryParse(setting.Field, value, out var parsed, out _) && config.SetTemporary(owner, setting, parsed));
        Register("Config.ClearTemporary", (string owner) => config.ClearTemporary(owner));
        Register("Config.Reset", (string path) =>
        {
            if (!config.TryFind(path, out var setting))
            {
                return false;
            }
            config.Reset(setting);
            return true;
        });

        var changed = Service.PluginInterface.GetIpcProvider<string, object>(IndependentIdentity.Ipc("Config.Changed"));
        var subscription = config.Changed.Subscribe(changed.SendMessage);
        _disposeActions += subscription.Dispose;

        Register("Configuration", (List<string> args, bool save) => LegacyAiConfigurationAliases.Invoke(args, false, mapped => config.ConsoleCommand(mapped.AsSpan(), save)));
        Register("Configuration.SetTransient", (List<string> args) => LegacyAiConfigurationAliases.Invoke(args, true, mapped => config.SetTransient(mapped.AsSpan())));
        Register("Configuration.ClearTransient", config.ClearTransient);

        var lastModified = DateTime.Now;
        var modifiedSubscription = config.Modified.Subscribe(() => lastModified = DateTime.Now);
        _disposeActions += modifiedSubscription.Dispose;
        Register("Configuration.LastModified", () => lastModified);
    }
}

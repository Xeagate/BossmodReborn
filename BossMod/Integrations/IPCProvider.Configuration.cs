namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterConfiguration()
    {
        Register("Configuration", (List<string> args, bool save) => LegacyAiConfigurationAliases.Invoke(args, false, mapped => Service.Config.ConsoleCommand(mapped.AsSpan(), save)));
        // same arguments as Configuration, but the change is never saved; ClearTransient restores the user's values
        Register("Configuration.SetTransient", (List<string> args) => LegacyAiConfigurationAliases.Invoke(args, true, mapped => Service.Config.SetTransient(mapped.AsSpan())));
        Register("Configuration.ClearTransient", () => Service.Config.ClearTransient());

        var lastModified = DateTime.Now;
        Service.Config.Modified.Subscribe(() => lastModified = DateTime.Now);
        Register("Configuration.LastModified", () => lastModified);
    }
}

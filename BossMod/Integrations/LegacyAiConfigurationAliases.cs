namespace BossMod;

// Exact consumer compatibility only. Use the actual upstream fields and native
// ConsoleCommand / SetTransient so old and new names share a single value and
// a single transient receipt. Never synthesize a successful read or write.
internal static class LegacyAiConfigurationAliases
{
    internal static List<string> Invoke(List<string> args, bool transient, Func<List<string>, List<string>> native)
    {
        if (args.Count < 2 || args[0] != "AIConfig")
            return native(args);

        // These old global values cannot represent the new per-role ranges.
        // Do not collapse or overwrite role-specific user settings.
        if (args[1] is "MinDistance" or "MaxDistanceToTarget")
            return ["Legacy global distance is unavailable; use AIConfig.DistanceThresholds per role."];

        var (field, invert) = args[1] switch
        {
            "ForbidActions" => ("AllowActions", true),
            "ManualTarget" => ("ManualTarget2", false),
            "DisableObstacleMaps" => ("UseObstacleMaps", true),
            _ => ((string?)null, false)
        };
        if (field == null)
            return native(args);
        if (args.Count is < 2 or > 3 || (transient && args.Count != 3))
            return ["Invalid legacy AI configuration arguments."];

        List<string> mapped = [.. args];
        mapped[1] = field;
        if (args.Count == 3)
        {
            if (!bool.TryParse(args[2], out var value))
                return ["Legacy AI configuration requires True or False."];
            mapped[2] = (invert ? !value : value).ToString();
            return native(mapped);
        }

        var result = native(mapped);
        if (result.Count == 1 && bool.TryParse(result[0], out var actual))
            return [(invert ? !actual : actual).ToString()];
        return result.Count != 0 ? result : ["Legacy AI configuration value could not be read."];
    }
}

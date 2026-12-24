namespace BossMod;

// Only the log sinks are stubbed; file and JSON operations execute actual
// linked production source with unique synthetic paths in a temporary directory.
internal static class Service
{
    internal static void Log(string message) => Console.WriteLine(message);
}

internal static class ConfigRoot
{
    internal static void LogError(string message) => throw new IOException(message);
}

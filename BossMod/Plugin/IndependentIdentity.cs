using System.IO;
using System.Text.Json;

namespace BossMod;

/// <summary>Separate installed identity and data. No stock IPC aliases.</summary>
public static class IndependentIdentity
{
    public const string StockInternalName = "BossModReborn";
    public const string InternalName = "XaiverBossModReborn";
    public const string IpcPrefix = InternalName + ".";
    public static string Ipc(string name) => IpcPrefix + name;
    public static bool IsStock(string id) => string.Equals(id, StockInternalName, StringComparison.OrdinalIgnoreCase);
    public static bool Conflicts(IEnumerable<string>? installed)
    {
        if (installed == null) return true;
        foreach (var id in installed)
            if (IsStock(id)) return true;
        return false;
    }
    public const string ConflictMessage = "小夜繁中 BossMod 與原版 BossModReborn 不可同時安裝。請先保留原版設定、解除安裝原版，再重新載入繁中版；無須移除原版更新來源。";
}

/// <summary>Never writes a legacy path or replaces a previously created fork configuration.</summary>
public static class IndependentConfigMigration
{
    public static bool CopyIfAbsent(string forkFile, string forkDirectory)
    {
        forkFile = Path.GetFullPath(forkFile);
        forkDirectory = Path.GetFullPath(forkDirectory);
        if (!string.Equals(Path.GetFileName(forkFile), IndependentIdentity.InternalName + ".json", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetFileName(forkDirectory.TrimEnd(Path.DirectorySeparatorChar)), IndependentIdentity.InternalName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unexpected independent configuration location.");
        var root = Path.GetDirectoryName(forkFile)!;
        if (!string.Equals(root, Path.GetDirectoryName(forkDirectory.TrimEnd(Path.DirectorySeparatorChar)), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Configuration file and directory are not siblings.");
        if (File.Exists(forkFile) || Directory.Exists(forkFile)) return false;

        var stockFile = Path.Combine(root, IndependentIdentity.StockInternalName + ".json");
        var stockDir = Path.Combine(root, IndependentIdentity.StockInternalName);
        // The stock file may be absent if this is a clean install. Do not import orphaned data.
        if (!File.Exists(stockFile)) return false;
        RejectLink(root);
        RejectLink(stockFile);
        if (Directory.Exists(forkDirectory)) RejectLink(forkDirectory);
        if (Directory.Exists(stockDir)) RejectLink(stockDir);

        // Copy the exact valid JSON bytes; the existing ConfigRoot owns schema upgrades.
        // No replay credentials, caches, or user-specified replay content are copied.
        var bytes = File.ReadAllBytes(stockFile);
        using var json = JsonDocument.Parse(bytes.AsMemory(bytes.AsSpan().StartsWith(new byte[] { 239, 187, 191 }) ? 3 : 0));
        if (json.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Legacy configuration is not an object.");

        var oldAutorot = Path.Combine(stockDir, "autorot");
        var newAutorot = Path.Combine(forkDirectory, "autorot");
        if (Directory.Exists(oldAutorot) && !Directory.Exists(newAutorot) && !File.Exists(newAutorot))
        {
            Directory.CreateDirectory(forkDirectory);
            var staged = Path.Combine(forkDirectory, ".migration-" + Guid.NewGuid().ToString("N"));
            try
            {
                CopyTree(oldAutorot, staged);
                Directory.Move(staged, newAutorot); // fails rather than merging or overwriting existing data
            }
            finally { if (Directory.Exists(staged)) Directory.Delete(staged, true); }
        }
        var temp = Path.Combine(root, ".migration-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes);
                fs.Flush(flushToDisk: true);
            }
            File.Move(temp, forkFile, overwrite: false);
            return true;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static void CopyTree(string source, string destination)
    {
        RejectLink(source);
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            RejectLink(file);
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: false);
        }
        foreach (var dir in Directory.EnumerateDirectories(source))
            CopyTree(dir, Path.Combine(destination, Path.GetFileName(dir)));
    }

    private static void RejectLink(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Refusing linked configuration path: " + path);
    }
}

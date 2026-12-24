using System.Text.Json;

namespace BossMod;

// Minimal ID/name subset of Taiwan-client extraction, only for registered names.
// Pinned source and coverage documented in docs/zh-hant-supported-duties-3604.md.
// This table never affects game logic, actions, IDs, grouping, or configuration.
internal static class OfflineTraditionalDutyNames
{
    private static readonly Lazy<Dictionary<string, Dictionary<uint, string>>> _names = new(Load);

    internal static string? Lookup(string sheet, uint id) =>
        _names.Value.TryGetValue(sheet, out var rows) && rows.TryGetValue(id, out var name) ? name : null;

    internal static bool HasHan(string? text) => text != null && text.Any(c => c is >= '\u3400' and <= '\u9fff');

    // Explicit original-name marker when the Taiwan name isn't available, rather
    // than pretending an English fallback is a verified Taiwanese translation.
    internal static string MarkOriginal(string text) => string.IsNullOrWhiteSpace(text)
        ? "名稱尚無繁中資料" : HasHan(text) ? text : $"{text}〔英文原名〕";

    internal static string CollectGlyphText() => "英文原名名稱尚無繁中資料" + string.Concat(_names.Value.Values.SelectMany(rows => rows.Values));

    private static Dictionary<string, Dictionary<uint, string>> Load()
    {
        try
        {
            using var stream = typeof(OfflineTraditionalDutyNames).Assembly.GetManifestResourceStream("BossMod.Localization.SupportedDuties.zh-Hant.json");
            return stream == null ? [] : JsonSerializer.Deserialize<Dictionary<string, Dictionary<uint, string>>>(stream) ?? [];
        }
        catch (Exception ex) when (ex is JsonException or System.IO.IOException or NotSupportedException)
        {
            // Optional offline names never prevent the native UI from loading.
            return [];
        }
    }
}

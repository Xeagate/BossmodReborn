using Lumina.Data;
using Lumina.Excel;
using Lumina.Excel.Exceptions;
using Lumina.Excel.Sheets;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameAction = Lumina.Excel.Sheets.Action;

namespace BossMod.RebornUI;

// Display names only. Never use this to look up timings, mechanics, IDs, or persisted values.
internal static class OfficialTraditionalNames
{
    private static readonly ConditionalWeakTable<Lumina.GameData, Sheets> _cache = new();

    private readonly record struct SheetSource<T>(ExcelSheet<T>? Sheet, string State) where T : struct, IExcelRow<T>;

    private sealed class Sheets(Lumina.GameData data)
    {
        public readonly SheetSource<ContentFinderCondition> Duties = Load<ContentFinderCondition>(data);
        // Opening the duty list must not request the unrelated action sheet.
        public readonly Lazy<SheetSource<GameAction>> Actions = new(() => Load<GameAction>(data));
        public int DutyLookupWarning;
        public readonly ConcurrentDictionary<uint, string> CheckedDuties = new();
        public readonly ConcurrentDictionary<uint, string> CheckedActions = new();
        public readonly ConcurrentDictionary<uint, byte> ReportIndexDutyFallbacks = new();
    }

    public static string? Duty(uint id)
    {
        if (id == 0 || Service.LuminaGameData is not { } data)
        {
            return null;
        }
        var names = _cache.GetValue(data, static game => new(game));
        return NonBlank(names.CheckedDuties.GetOrAdd(id, static (row, source) =>
        {
            if (source.Duties.Sheet is not { } sheet)
                return "";

            // Only the optional zh-TW display overlay may fail open. Keep original grouping,
            // sorting, settings, mechanics and the existing report-index fallback intact.
            return ReadDutyName(row, r => sheet.GetRowOrDefault(r)?.Name.ToString(), ex =>
            {
                if (System.Threading.Interlocked.Exchange(ref source.DutyLookupWarning, 1) == 0)
                    Service.Logger?.Warning(ex, $"[RebornUI] Optional zh-TW duty name unavailable (CFC {row}); using fallback.");
            });
        }, names));
    }

    private static string ReadDutyName(uint id, Func<uint, string?> lookup, Action<Exception> warn)
    {
        try
        {
            return NonBlank(lookup(id)) ?? "";
        }
        catch (Exception ex) when (OptionalSheetFailure(ex))
        {
            warn(ex);
            return "";
        }
    }

    private static bool OptionalSheetFailure(Exception ex) =>
        ex is UnsupportedLanguageException or SheetNotFoundException or MismatchedColumnHashException
            or System.IO.FileNotFoundException or NullReferenceException;

    public static string? ReportIndexDutyFallback(uint id)
    {
        var name = TraditionalChineseReportNames.Duty(id);
        if (name != null && Service.LuminaGameData is { } data)
        {
            _cache.GetValue(data, static game => new(game)).ReportIndexDutyFallbacks.TryAdd(id, 0);
        }
        return name;
    }

    public static string? ActionName(ActionID id)
    {
        if (id.Type == ActionType.Spell && id.ID != 0 && Service.LuminaGameData is { } data)
        {
            var names = _cache.GetValue(data, static game => new(game));
            var name = names.CheckedActions.GetOrAdd(id.ID, static (row, source) =>
                NonBlank(source.Actions.Value.Sheet?.GetRowOrDefault(row)?.Name.ToString()) ?? "", names);
            return NonBlank(name);
        }
        return null;
    }

    public static string FormatAction(ActionID id) => ActionName(id) is { } name ? $"{id.Type} {id.ID} '{name}'" : id.ToString();

    public static string CoverageReport()
    {
        if (Service.LuminaGameData is not { } data)
        {
            return "尚未取得遊戲資料。";
        }
        var names = _cache.GetValue(data, static game => new(game));
        return "僅統計已查詢的項目；戰報索引、舊譯名或英文備援不算官方命中。\n"
            + Describe("副本", names.Duties.State, names.CheckedDuties)
            + $"\n繁中戰報索引備援（{TraditionalChineseReportNames.DutyIndexVersion}）：{names.ReportIndexDutyFallbacks.Count} 筆。"
            + "\n" + Describe("技能", names.Actions.Value.State, names.CheckedActions)
            + "\n技能戰報備援未啟用。";
    }

    private static string Describe(string label, string state, ConcurrentDictionary<uint, string> checkedNames)
    {
        var items = checkedNames.ToArray();
        var missing = items.Where(static kv => kv.Value.Length == 0).Select(static kv => kv.Key).Order().ToArray();
        return $"{label}｜{state}；已查詢 {items.Length}，命中 {items.Length - missing.Length}，未驗證 {missing.Length}"
            + (missing.Length > 0 ? $"（前 12 筆未驗證 ID：{string.Join(", ", missing.Take(12))}）" : "");
    }

    private static string? NonBlank(string? name) => string.IsNullOrWhiteSpace(name) ? null : name;

    private static SheetSource<T> Load<T>(Lumina.GameData data) where T : struct, IExcelRow<T>
    {
        try
        {
            var sheet = data.GetExcelSheet<T>(Language.ChineseTraditional);
            if (sheet == null)
                return new(null, "無繁中資料表");
            return sheet.Language == Language.ChineseTraditional
                ? new(sheet, "官方繁中資料表")
                : new(null, $"回傳非繁中資料表（{sheet.Language}）");
        }
        catch (Exception ex) when (OptionalSheetFailure(ex))
        {
            if (ex is NullReferenceException)
                Service.Logger?.Warning(ex, $"[RebornUI] Optional zh-TW sheet {typeof(T).Name} is unavailable; using fallback.");
            return new(null, $"無法讀取繁中資料表（{ex.GetType().Name}）");
        }
    }
}

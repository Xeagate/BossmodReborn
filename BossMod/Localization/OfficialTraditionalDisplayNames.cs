using Lumina.Data;
using Lumina.Excel;
using Lumina.Excel.Exceptions;
using Lumina.Excel.Sheets;
using System.Runtime.CompilerServices;

namespace BossMod;

// Display-only. Never use the translated string for grouping, sorting, mechanics,
// node paths, serialized configuration values, or native action data.
internal static class OfficialTraditionalDisplayNames
{
    private sealed class OptionalSheet<T> where T : struct, IExcelRow<T>
    {
        public readonly ExcelSheet<T>? Sheet;
        public OptionalSheet(Lumina.GameData data)
        {
            try
            {
                var sheet = data.GetExcelSheet<T>(Language.ChineseTraditional);
                // Regional clients may return a default language when the requested sheet
                // is absent. Only an explicitly reported zh-Hant sheet is official evidence.
                if (sheet?.Language == Language.ChineseTraditional)
                    Sheet = sheet;
            }
            catch (Exception ex) when (OptionalFailure(ex))
            {
                Service.Logger?.Warning(ex, $"[Localization] Official zh-Hant display sheet {typeof(T).Name} unavailable.");
            }
        }
    }

    private static class Cache<T> where T : struct, IExcelRow<T>
    {
        internal static readonly ConditionalWeakTable<Lumina.GameData, OptionalSheet<T>> Sheets = new();
    }

    private static bool OptionalFailure(Exception ex) =>
        ex is UnsupportedLanguageException or SheetNotFoundException or MismatchedColumnHashException
            or System.IO.FileNotFoundException or NullReferenceException or ArgumentOutOfRangeException;

    internal static string? Official<T>(uint id, Func<T, string?> name) where T : struct, IExcelRow<T>
    {
        if (Loc.Current != UILanguage.ChineseTraditional || Service.LuminaGameData is not { } data)
            return null;
        try
        {
            var sheet = Cache<T>.Sheets.GetValue(data, static game => new(game)).Sheet;
            if (sheet?.GetRowOrDefault(id) is not { } row)
                return null;
            var value = name(row);
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
        catch (Exception ex) when (OptionalFailure(ex))
        {
            return null;
        }
    }

    internal static string Name<T>(uint id, Func<T, string?> name, string fallback) where T : struct, IExcelRow<T>
    {
        if (Loc.Current != UILanguage.ChineseTraditional)
            return Loc.T(fallback);
        var official = Official(id, name);
        if (OfflineTraditionalDutyNames.HasHan(official))
            return official!;
        return OfflineTraditionalDutyNames.Lookup(typeof(T).Name, id)
            ?? OfflineTraditionalDutyNames.MarkOriginal(Loc.T(fallback));
    }

    internal static string QuestGenre(uint questId, string fallback)
    {
        if (Loc.Current != UILanguage.ChineseTraditional)
            return Loc.T(fallback);
        var official = Official<Quest>(questId, static row => row.JournalGenre.ValueNullable?.Name.ToString());
        if (OfflineTraditionalDutyNames.HasHan(official))
            return official!;
        return OfflineTraditionalDutyNames.Lookup("QuestGenre", questId)
            ?? OfflineTraditionalDutyNames.MarkOriginal(Loc.T(fallback));
    }

    internal static string Duty(uint id, string fallback)
    {
        if (Loc.Current != UILanguage.ChineseTraditional)
            return Loc.T(fallback);
        var official = Official<ContentFinderCondition>(id, static row => row.Name.ToString());
        if (OfflineTraditionalDutyNames.HasHan(official))
            return official!;
        // Prefer the pinned Taiwan-client extraction over the older community
        // report-index name; neither is presented as a live client lookup.
        return OfflineTraditionalDutyNames.Lookup(nameof(ContentFinderCondition), id)
            ?? ReportIndexDuty(id) ?? OfflineTraditionalDutyNames.MarkOriginal(Loc.T(fallback));
    }

    internal static string? ReportIndexDuty(uint id) => id switch
    {
        280 => "絕 巴哈姆特殲滅戰",
        539 => "絕 究極神兵破壞作戰",
        694 => "絕 亞歷山大殲滅戰",
        788 => "絕 龍詩戰爭",
        908 => "絕 歐米茄驗證戰",
        1006 => "絕 光暗未來殲滅戰",
        _ => null,
    };

    // The six exact CFC IDs are declared as ZoneModuleInfo by those modules.
    // No inferred name or translation is substituted when their official row is absent.
    internal static uint MetadataDutyId(string label) => label switch
    {
        "Anemos" => 283,
        "Pagos" => 581,
        "Pyros" => 598,
        "Hydatos" => 639,
        "Bozja" => 735,
        "Zadnor" => 778,
        _ => 0,
    };

    internal static string? MetadataLabel(string label)
    {
        var id = MetadataDutyId(label);
        if (id == 0 || Loc.Current != UILanguage.ChineseTraditional)
            return null;
        var official = Official<ContentFinderCondition>(id, static row => row.Name.ToString());
        return OfflineTraditionalDutyNames.HasHan(official) ? official
            : OfflineTraditionalDutyNames.Lookup(nameof(ContentFinderCondition), id);
    }

    // Collect names once with language selection. No per-window or per-name font atlas
    // rebuild: the same set is reused until localization explicitly changes.
    internal static string CollectGlyphText()
    {
        if (Loc.Current != UILanguage.ChineseTraditional)
            return "";
        var names = new StringBuilder("繁體中文設定").Append(OfflineTraditionalDutyNames.CollectGlyphText());
        void Add(string? value) { if (value != null) names.Append(value); }
        foreach (var module in BossModuleRegistry.RegisteredModules.Values)
        {
            Add(Official<BNpcName>(module.NameID, static row => row.Singular.ToString()));
            switch (module.GroupType)
            {
                case BossModuleInfo.GroupType.Quest:
                    Add(Official<Quest>(module.GroupID, static row => row.Name.ToString()));
                    Add(Official<Quest>(module.GroupID, static row => row.JournalGenre.ValueNullable?.Name.ToString()));
                    break;
                case BossModuleInfo.GroupType.Fate:
                    Add(Official<Fate>(module.GroupID, static row => row.Name.ToString()));
                    break;
                case BossModuleInfo.GroupType.ForayFATE:
                case BossModuleInfo.GroupType.EurekaNM:
                    Add(Official<Fate>(module.NameID, static row => row.Name.ToString()));
                    Add(Official<ContentFinderCondition>(module.GroupID, static row => row.Name.ToString()));
                    break;
                case BossModuleInfo.GroupType.CriticalEngagement:
                case BossModuleInfo.GroupType.BozjaDuel:
                    Add(Official<DynamicEvent>(module.NameID, static row => row.Name.ToString()));
                    Add(Official<ContentFinderCondition>(module.GroupID, static row => row.Name.ToString()));
                    break;
                case BossModuleInfo.GroupType.GoldSaucer:
                    Add(Official<GoldSaucerTextData>(module.GroupID, static row => row.Text.ToString()));
                    break;
                case BossModuleInfo.GroupType.Hunt:
                case BossModuleInfo.GroupType.None:
                    break;
                default:
                    Add(Duty(module.GroupID, ""));
                    break;
            }
        }
        for (uint i = 0; i <= 5; ++i)
            Add(Official<ExVersion>(i, static row => row.Name.ToString()));
        foreach (var id in new uint[] { 2, 4, 5, 6, 7, 8, 9, 19, 20, 21, 28, 30, 37, 40 })
            Add(Official<ContentType>(id, static row => row.Name.ToString()));
        foreach (var id in new uint[] { 6, 8, 10 })
            Add(Official<CharaCardPlayStyle>(id, static row => row.Name.ToString()));
        foreach (var name in new[] { "Anemos", "Pagos", "Pyros", "Hydatos", "Bozja", "Zadnor" })
            Add(MetadataLabel(name));
        return names.ToString();
    }
}

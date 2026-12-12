using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.Diagnostics;
using System.IO;

namespace BossMod.RebornUI;

internal sealed class HomePage(DirectoryInfo? replayDir, Action<string> navigate)
{
    public const string DiscordUrl = "https://discord.gg/p54TZMPnC9";
    public const string GitHubUrl = "https://github.com/FFXIV-CombatReborn/BossmodReborn";
    public const string WikiUrl = "https://github.com/awgil/ffxiv_bossmod/wiki";

    private static readonly Vector4 DiscordColor = Color.FromComponents(88u, 101u, 242u).ToFloat4();

    private readonly record struct Feature(string Title, FontAwesomeIcon Icon, string Page, string Action, string[] Points);

    private readonly Feature[] _features =
    [
        new("雷達", FontAwesomeIcon.Bullseye, nameof(BossModuleConfig), "雷達設定",
        [
            "在小地圖上顯示玩家、首領、即將出現的範圍攻擊與其他機制。",
            "可直接看出即將出現的範圍攻擊是否會打到你。",
            "適用於「支援的副本」中列出的戰鬥。",
        ]),
        new("自動循環（上游不提供支援）", FontAwesomeIcon.Bolt, SettingsWindow.PresetsPage, "編輯預設",
        [
            "原版 BossMod 的自動循環系統。",
            "Combat Reborn 團隊不提供此功能的支援；為相容其他插件，仍會跟進原版 BossMod。",
        ]),
        new("技能冷卻規劃", FontAwesomeIcon.CalendarAlt, SettingsWindow.FightsPage, "支援的副本",
        [
            "為已支援的首領建立技能冷卻規劃。",
            "安排特定時間點使用技能，並支援與 Rotation Solver Reborn 搭配。",
        ]),
        new("自動走位", FontAwesomeIcon.Robot, nameof(AI.AIConfig), "自動走位設定",
        [
            "把角色移到該戰鬥模組在雷達上顯示的安全位置。",
            "「僅身位」只會移到目標側面或背面，不會處理副本機制。",
            "與不熟悉的玩家組隊時不建議使用。",
        ]),
        new("戰鬥回放", FontAwesomeIcon.Film, nameof(ReplayManagementConfig), "回放設定",
        [
            "用於建立副本模組、分析問題及規劃技能冷卻。",
            "需要協助時請附回放；若未匿名處理，回放會包含你的角色名稱。",
            "請在「戰鬥回放」開啟回放管理視窗或自動錄製。",
        ]),
    ];

    public void Draw()
    {
        var s = M3.Scheme;
        using (M3Card.Begin("home_intro", "BossMod Reborn", FontAwesomeIcon.None, s.Primary, M3CardStyle.Elevated))
        {
            var logoSize = 64f * M3.Scale;
            ImGui.Dummy(new(logoSize));
            RebornFoldWindow.DrawLogo(ImGui.GetWindowDrawList(), ImGui.GetItemRectMin(), logoSize);
            ImGui.SameLine(0f, M3.Space3);
            using (ImRaii.Group())
            {
                M3Text.Draw("BossMod Reborn (BMR) provides fight radars, automovement, and cooldown planning. Each feature can be turned on and off on its own, and support is available on the Combat Reborn Discord.", M3TextStyle.Body, true);
            }
            ImGui.Dummy(new(0f, M3.Space1));
            M3Widgets.Banner("##home_fork", "This is a fork of the original BossMod (VBM). Only ask for support on the Combat Reborn Discord, and don't load VBM and BMR at the same time: the consequences are unexplored and unsupported.",
                M3Severity.Warning, FontAwesomeIcon.ExclamationTriangle);
        }

        DrawFeatures();
        DrawLinks();
    }

    private void DrawFeatures()
    {
        var columns = ImGui.GetContentRegionAvail().X >= 620f * M3.Scale ? 2 : 1;
        using var table = ImRaii.Table("##home_features", columns, ImGuiTableFlags.SizingStretchSame);
        if (!table)
        {
            return;
        }

        for (var i = 0; i < _features.Length; ++i)
        {
            ImGui.TableNextColumn();
            ref readonly var feature = ref _features[i];
            using var card = M3Card.Begin($"home_feature_{i}", feature.Title, feature.Icon, M3.AccentFor(i));
            foreach (var point in feature.Points)
            {
                M3Text.Bullet(point, M3TextStyle.Muted, dot: M3.AccentFor(i));
            }

            ImGui.Dummy(new(0f, M3.Space1));
            if (M3Widgets.Button($"##home_open_{i}", feature.Action, M3ButtonStyle.Tonal, FontAwesomeIcon.ArrowRight))
            {
                navigate(feature.Page);
            }
        }
    }

    private void DrawLinks()
    {
        using var card = M3Card.Begin("home_links", "相關連結", FontAwesomeIcon.Link, M3.Scheme.Secondary);
        var error = "";
        var flow = new M3Flow();

        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Comments, "Combat Reborn Discord 社群"));
        if (M3Widgets.Button("##home_discord", "Combat Reborn Discord 社群", M3ButtonStyle.Filled, FontAwesomeIcon.Comments, accent: DiscordColor))
        {
            error = OpenLink(DiscordUrl);
        }

        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.CodeBranch, "GitHub"));
        if (M3Widgets.Button("##home_github", "GitHub", M3ButtonStyle.Tonal, FontAwesomeIcon.CodeBranch))
        {
            error = OpenLink(GitHubUrl);
        }

        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Book, "BossMod 維基"));
        if (M3Widgets.Button("##home_wiki", "BossMod 維基", M3ButtonStyle.Tonal, FontAwesomeIcon.Book))
        {
            error = OpenLink(WikiUrl);
        }

        flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.FolderOpen, "開啟回放資料夾"));
        if (M3Widgets.Button("##home_replays", "開啟回放資料夾", M3ButtonStyle.Outlined, FontAwesomeIcon.FolderOpen, enabled: replayDir != null, tooltip: replayDir?.FullName))
        {
            error = OpenDirectory(replayDir!);
        }

        if (error.Length > 0)
        {
            M3Snackbar.Show(error, severity: M3Severity.Error);
        }
    }

    public static string OpenLink(string link)
    {
        try
        {
            Process.Start(new ProcessStartInfo(link) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening link {link}: {e}");
            return $"Failed to open link '{link}', open it manually in the browser.";
        }
    }

    private static string OpenDirectory(DirectoryInfo dir)
    {
        if (!dir.Exists)
        {
            return $"Directory '{dir}' not found.";
        }

        try
        {
            Process.Start(new ProcessStartInfo(dir.FullName) { UseShellExecute = true });
            return "";
        }
        catch (Exception e)
        {
            Service.Log($"Error opening directory {dir}: {e}");
            return $"Failed to open folder '{dir}', open it manually.";
        }
    }
}

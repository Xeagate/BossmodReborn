using BossMod.AI;
using BossMod.Autorotation;
using BossMod.ClassShared;
using BossMod.Pathfinding;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal static class SettingsLayout
{
    public static readonly Action<ConfigNode, UITree, WorldState> NoCustom = static (_, _, _) => { };

    public sealed record class Node
    {
        public string? Name { get; init; }
        public FontAwesomeIcon Icon { get; init; }
        public string? Description { get; init; }
        public string[] Tags { get; init; } = [];
        public (M3Severity Severity, FontAwesomeIcon Icon, string Text)? Notice { get; init; }
        public Section[]? Sections { get; init; }
        public Dictionary<string, Field> Fields { get; init; } = [];
        public Action<ConfigNode, UITree, WorldState>? Custom { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionLead { get; init; }
        public Action<ConfigNode, string, UITree, WorldState>? SectionExtras { get; init; }
    }

    public sealed record class Section(string Label, FontAwesomeIcon Icon, string[] Fields, string? StripPrefix = null);

    public sealed record class Field(string? Label = null, string? Tooltip = null, string? Depends = null, string? Format = null, string[]? Options = null, float? Min = null, float? Max = null,
        M3ColorChoice[]? Choices = null, float Step = 0f, float Factor = 1f, Func<ConfigNode, bool>? EnabledWhen = null);

    private static readonly string[] _maturityOptions = ["Dummy (dev work only)", "Work in progress", "Contributed", "已驗證", "支援 AI"];

    private static readonly M3ColorChoice[] _accentChoices =
    [
        new("Reborn teal (default)", M3ColorMath.FromRgb(0x5BA7B7)),
        new("Ocean", M3ColorMath.FromRgb(0x2F6DB5)),
        new("Teal", M3ColorMath.FromRgb(0x00897B)),
        new("Forest", M3ColorMath.FromRgb(0x3E8E41)),
        new("Amber", M3ColorMath.FromRgb(0xC98A00)),
        new("Violet", M3ColorMath.FromRgb(0x7E57C2)),
        new("Crimson", M3.DefaultSeed),
    ];

    private const string ThemeSection = "主題";
    private const string AIMovementSection = "自動走位";
    private const string AIFollowingSection = "跟隨";
    private const string AIPresetSection = "AI 自動循環";

    private static bool FullMovement(ConfigNode node) => ((AIConfig)node).MovementMode == AIMovementMode.Full;

    private static bool PositionalsUsed(ConfigNode node) => node is AIConfig { MovementMode: AIMovementMode.PositionalOnly } or AIConfig { FollowTarget: true };

    private static void DrawResetSizes(InterfaceConfig config)
    {
        var isDefault = config.TextScale == 1f && config.ElementScale == 1f && config.PaddingScale == 1f && config.MotionScale == 1f;
        if (!M3Widgets.Button("##theme_reset_sizes", "重設尺寸", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: !isDefault))
        {
            return;
        }

        config.TextScale = 1f;
        config.ElementScale = 1f;
        config.PaddingScale = 1f;
        config.MotionScale = 1f;
        config.Modified.Fire();
    }

    public static Node? For(Type type) => _nodes.GetValueOrDefault(type);

    private static readonly Dictionary<Type, Node> _nodes = new()
    {
        [typeof(InterfaceConfig)] = new()
        {
            Icon = FontAwesomeIcon.PaintBrush,
            Description = "Accent color, sizes, spacing, animations and layout of the BossMod Reborn windows",
            Sections =
            [
                new(ThemeSection, FontAwesomeIcon.Palette,
                [
                    nameof(InterfaceConfig.AccentColor), nameof(InterfaceConfig.TextScale), nameof(InterfaceConfig.ElementScale), nameof(InterfaceConfig.PaddingScale),
                    nameof(InterfaceConfig.MotionScale), nameof(InterfaceConfig.CompactSettings), nameof(InterfaceConfig.InlineDescriptions), nameof(InterfaceConfig.IconSidebar),
                ]),
            ],
            Fields = new()
            {
                [nameof(InterfaceConfig.AccentColor)] = new(Choices: _accentChoices),
                [nameof(InterfaceConfig.TextScale)] = new(Format: "%.2fx", Step: 0.05f),
                [nameof(InterfaceConfig.ElementScale)] = new(Format: "%.2fx", Step: 0.05f),
                [nameof(InterfaceConfig.PaddingScale)] = new(Format: "%.2fx", Step: 0.05f),
                [nameof(InterfaceConfig.MotionScale)] = new(Format: "%.0f%", Step: 0.05f, Factor: 100f),
            },
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == ThemeSection && node is InterfaceConfig config)
                {
                    DrawResetSizes(config);
                }
            },
        },

        [typeof(BossModuleConfig)] = new()
        {
            Name = "雷達與提示",
            Icon = FontAwesomeIcon.Bullseye,
            Description = "The radar window, the hints shown with it, and what boss modules are allowed to do",
            Tags = ["boss modules and radar", "radar", "hints", "arena", "3d"],
            Sections =
            [
                new("首領模組", FontAwesomeIcon.PuzzlePiece, [nameof(BossModuleConfig.MinMaturity), nameof(BossModuleConfig.AllowAutomaticActions), nameof(BossModuleConfig.ShowDutyFinderIndicator), nameof(BossModuleConfig.MaxLoadDistance)]),
                new("雷達視窗", FontAwesomeIcon.WindowMaximize,
                [
                    nameof(BossModuleConfig.EnableRadar), nameof(BossModuleConfig.ShowDemo), nameof(BossModuleConfig.Lock), nameof(BossModuleConfig.TrishaMode),
                    nameof(BossModuleConfig.OpaqueArenaBackground), nameof(BossModuleConfig.ArenaScale), nameof(BossModuleConfig.RotateArena), nameof(BossModuleConfig.FlipArena),
                    nameof(BossModuleConfig.SlackForRotations),
                ]),
                new("雷達內容", FontAwesomeIcon.MapMarkedAlt,
                [
                    nameof(BossModuleConfig.ShowBorder), nameof(BossModuleConfig.ShowBorderRisk), nameof(BossModuleConfig.ShowOutlinesAndShadows), nameof(BossModuleConfig.ThicknessScale),
                    nameof(BossModuleConfig.ActorScale), nameof(BossModuleConfig.ShowCardinals), nameof(BossModuleConfig.CardinalsFontSize), nameof(BossModuleConfig.ShowWaymarks),
                    nameof(BossModuleConfig.WaymarkFontSize), nameof(BossModuleConfig.ShowSigns), nameof(BossModuleConfig.ShowIrrelevantPlayers), nameof(BossModuleConfig.ColorPlayersBasedOnRole),
                    nameof(BossModuleConfig.ShowFocusTargetPlayer), nameof(BossModuleConfig.ShowMeleeRangeIndicator),
                ]),
                new("提示", FontAwesomeIcon.CommentDots,
                [
                    nameof(BossModuleConfig.ShowPrePullHints), nameof(BossModuleConfig.HintsInSeparateWindow), nameof(BossModuleConfig.HintsInSeparateWindowTransparent),
                    nameof(BossModuleConfig.ShowMechanicTimers), nameof(BossModuleConfig.ShowGlobalHints), nameof(BossModuleConfig.ShowPlayerHints),
                    nameof(BossModuleConfig.BoldHintText), nameof(BossModuleConfig.HintTextOutline),
                ]),
                new("3D 場景投影", FontAwesomeIcon.Cube,
                [
                    nameof(BossModuleConfig.ProjectRadarInto3DWorld), nameof(BossModuleConfig.ShowActorTrianglesIn3DWorld), nameof(BossModuleConfig.EnableArenaOutlineIn3DWorld),
                    nameof(BossModuleConfig.EnableTextIconBillboards), nameof(BossModuleConfig.BillboardHeightOffset), nameof(BossModuleConfig.TextBillboardFontSize),
                    nameof(BossModuleConfig.IconBillboardFontSize),
                ]),
                new("畫面與場景", FontAwesomeIcon.Desktop, [nameof(BossModuleConfig.ShowScreenRiskBorder), nameof(BossModuleConfig.ScreenRiskBorderIntensity), nameof(BossModuleConfig.ShowWorldArrows)]),
            ],
            Fields = new()
            {
                [nameof(BossModuleConfig.MinMaturity)] = new(Options: _maturityOptions),
                [nameof(BossModuleConfig.MaxLoadDistance)] = new(Format: "%.0f y"),
                [nameof(BossModuleConfig.ArenaScale)] = new(Format: "%.2fx"),
                [nameof(BossModuleConfig.SlackForRotations)] = new(Format: "%.2fx"),
                [nameof(BossModuleConfig.ThicknessScale)] = new(Format: "%.2fx"),
                [nameof(BossModuleConfig.ActorScale)] = new(Format: "%.2fx"),
                [nameof(BossModuleConfig.ShowBorderRisk)] = new(Depends: nameof(BossModuleConfig.ShowBorder)),
                [nameof(BossModuleConfig.HintsInSeparateWindowTransparent)] = new(Depends: nameof(BossModuleConfig.HintsInSeparateWindow)),
                [nameof(BossModuleConfig.BillboardHeightOffset)] = new(Depends: nameof(BossModuleConfig.EnableTextIconBillboards), Format: "%.1f y"),
                [nameof(BossModuleConfig.TextBillboardFontSize)] = new(Depends: nameof(BossModuleConfig.EnableTextIconBillboards)),
                [nameof(BossModuleConfig.IconBillboardFontSize)] = new(Depends: nameof(BossModuleConfig.EnableTextIconBillboards)),
            },

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "雷達視窗" && M3Widgets.RowButton("雷達視窗位置###recenter", "移回中央",
                    "Moves the radar window back to the middle of the screen. Also available as /bmr radar reset.", icon: FontAwesomeIcon.Crosshairs))
                {
                    Service.BossModWindow?.RecenterWindow();
                }
                else if (section == "提示")
                {
                    var config = (BossModuleConfig)node;
                    ImGui.TextUnformatted("提示預覽");
                    using (ImRaii.PushColor(ImGuiCol.Text, Colors.TextColor11))
                        UIText.DrawHint("即將受到全體傷害", config);
                    using (ImRaii.PushColor(ImGuiCol.Text, Colors.Danger))
                        UIText.DrawHint("離開範圍攻擊區域！", config);
                    using (ImRaii.PushColor(ImGuiCol.Text, Colors.Safe))
                        UIText.DrawHint("位於安全位置", config);
                }
            },
        },

        [typeof(ModuleConfig)] = new()
        {
            Name = "副本設定",
            Icon = FontAwesomeIcon.SlidersH,
            Description = "Strategies, assignments and hints for individual fights",
            Tags = ["encounter-specific settings", "strategy"],
            Notice = (M3Severity.Info, FontAwesomeIcon.InfoCircle, "Strategies and hints for individual encounters. The same settings open from the cog button next to each fight in Supported fights."),
        },

        [typeof(PartyRolesConfig)] = new()
        {
            Name = "隊伍分工",
            Icon = FontAwesomeIcon.Users,
            Description = "Which party member plays which role, for encounter strategies that need it",
            Tags = ["party roles assignment", "mt", "ot", "h1", "h2"],
            Custom = static (node, _, ws) => PartyRolesPanel.Draw((PartyRolesConfig)node, ws),
        },

        [typeof(ColorConfig)] = new()
        {
            Name = "配色",
            Icon = FontAwesomeIcon.Palette,
            Description = "Colors used on the radar, in the cooldown planner and in debug views. Every color can be reset to its default",
            Tags = ["color scheme", "colour"],
            Sections =
            [
                new("場地", FontAwesomeIcon.Bullseye,
                [
                    nameof(ColorConfig.ArenaBackground), nameof(ColorConfig.ArenaBorder), nameof(ColorConfig.ArenaAOE), nameof(ColorConfig.ArenaSafeFromAOE), nameof(ColorConfig.ArenaDanger),
                    nameof(ColorConfig.ArenaSafe), nameof(ColorConfig.ArenaEnemy), nameof(ColorConfig.ArenaObject), nameof(ColorConfig.ArenaTrap), nameof(ColorConfig.ArenaLight),
                    nameof(ColorConfig.ArenaVulnerable), nameof(ColorConfig.ArenaFutureVulnerable), nameof(ColorConfig.ArenaMeleeRangeIndicator), nameof(ColorConfig.ArenaOther),
                    nameof(ColorConfig.Shadows),
                ], "Arena: "),
                new("玩家", FontAwesomeIcon.Users,
                [
                    nameof(ColorConfig.ArenaPC), nameof(ColorConfig.ArenaPlayerInteresting), nameof(ColorConfig.ArenaPlayerGeneric), nameof(ColorConfig.ArenaPlayerReallyGeneric),
                    nameof(ColorConfig.ArenaPlayerGenericTank), nameof(ColorConfig.ArenaPlayerGenericHealer), nameof(ColorConfig.ArenaPlayerGenericMelee),
                    nameof(ColorConfig.ArenaPlayerGenericCaster), nameof(ColorConfig.ArenaPlayerGenericPhysRanged), nameof(ColorConfig.ArenaPlayerGenericFocus),
                ], "Arena: "),
                new("標記", FontAwesomeIcon.MapMarkerAlt,
                [
                    nameof(ColorConfig.WaymarkA), nameof(ColorConfig.WaymarkB), nameof(ColorConfig.WaymarkC), nameof(ColorConfig.WaymarkD), nameof(ColorConfig.Waymark1),
                    nameof(ColorConfig.Waymark2), nameof(ColorConfig.Waymark3), nameof(ColorConfig.Waymark4), nameof(ColorConfig.CardinalN), nameof(ColorConfig.CardinalE),
                    nameof(ColorConfig.CardinalS), nameof(ColorConfig.CardinalW), nameof(ColorConfig.PositionalColors),
                ]),
                new("技能冷卻規劃", FontAwesomeIcon.CalendarAlt,
                [
                    nameof(ColorConfig.PlannerBackground), nameof(ColorConfig.PlannerBackgroundHighlight), nameof(ColorConfig.PlannerCooldown), nameof(ColorConfig.PlannerFallback),
                    nameof(ColorConfig.PlannerEffect), nameof(ColorConfig.PlannerWindow),
                ], "Planner: "),
                new("介面與偵錯", FontAwesomeIcon.Bug,
                [
                    nameof(ColorConfig.ButtonPushColor), nameof(ColorConfig.TextColors), nameof(ColorConfig.CollisionColors), nameof(ColorConfig.PathfindingColors),
                    nameof(ColorConfig.PathfindingColors5), nameof(ColorConfig.PathfindingColors6), nameof(ColorConfig.PathfindingColors7), nameof(ColorConfig.PathfindingColors8),
                ]),
            ],
        },

        [typeof(ActionTweaksConfig)] = new()
        {
            Icon = FontAwesomeIcon.Wrench,
            Description = "Changes to how actions are queued, targeted and executed, for manual play and autorotation alike",
            Sections =
            [
                new("技能", FontAwesomeIcon.Bolt,
                [
                    nameof(ActionTweaksConfig.RemoveAnimationLockDelay), nameof(ActionTweaksConfig.AnimationLockDelayMax), nameof(ActionTweaksConfig.RemoveCooldownDelay),
                    nameof(ActionTweaksConfig.UseManualQueue), nameof(ActionTweaksConfig.AutoAutos), nameof(ActionTweaksConfig.AutoDismount), nameof(ActionTweaksConfig.CancelCastOnDeadTarget),
                ]),
                new("移動", FontAwesomeIcon.Running,
                [
                    nameof(ActionTweaksConfig.PreventMovingWhileCasting), nameof(ActionTweaksConfig.MoveEscapeHatch), nameof(ActionTweaksConfig.PyreticThreshold),
                    nameof(ActionTweaksConfig.MisdirectionThreshold), nameof(ActionTweaksConfig.RestoreRotation), nameof(ActionTweaksConfig.DashSafety), nameof(ActionTweaksConfig.DashSafetyExtra),
                ]),
                new("目標選擇", FontAwesomeIcon.Crosshairs, [nameof(ActionTweaksConfig.PreferMouseover), nameof(ActionTweaksConfig.PreventForbiddenTargets), nameof(ActionTweaksConfig.GTMode)]),
            ],
            Fields = new()
            {
                [nameof(ActionTweaksConfig.AnimationLockDelayMax)] = new(Depends: nameof(ActionTweaksConfig.RemoveAnimationLockDelay)),
                [nameof(ActionTweaksConfig.MoveEscapeHatch)] = new(Tooltip: "While this is held, you can move even though movement while casting is prevented.", Depends: nameof(ActionTweaksConfig.PreventMovingWhileCasting)),
                [nameof(ActionTweaksConfig.PyreticThreshold)] = new("Pyretic safety threshold", "Prevents movement and action execution when pyretic-like mechanics are imminent. Set to 0 to disable, otherwise increase the threshold depending on your ping.", Format: "%.2f s"),
                [nameof(ActionTweaksConfig.MisdirectionThreshold)] = new("Auto misdirection threshold", "Prevents movement under misdirection if the angle between normal and misdirected movement is greater than this threshold. Set to 180 to disable.", Format: "%.0f°"),
                [nameof(ActionTweaksConfig.DashSafetyExtra)] = new(Depends: nameof(ActionTweaksConfig.DashSafety)),
            },

            Custom = NoCustom,
            SectionExtras = static (node, section, _, _) =>
            {
                if (section == "目標選擇")
                {
                    SmartTargetingRow((ActionTweaksConfig)node);
                }
            },
        },

        [typeof(SmartRotationConfig)] = new() { Icon = FontAwesomeIcon.Compass },
        [typeof(OutOfCombatActionsConfig)] = new()
        {
            Icon = FontAwesomeIcon.Walking,
            Fields = new() { [nameof(OutOfCombatActionsConfig.AutoPeloton)] = new(Depends: nameof(OutOfCombatActionsConfig.Enabled)) },
        },
        [typeof(SharedActionsConfig)] = new() { Icon = FontAwesomeIcon.ExchangeAlt },

        [typeof(AIConfig)] = new()
        {
            Icon = FontAwesomeIcon.Robot,
            Description = "The AI that follows a party member, moves to the safe spots the boss modules find, or only handles positionals",
            Tags = ["ai", "follow", "positional", "movement"],
            Sections =
            [
                new("介面", FontAwesomeIcon.Desktop, [nameof(AIConfig.DrawUI), nameof(AIConfig.ShowDTR), nameof(AIConfig.EchoToChat)]),
                new(AIMovementSection, FontAwesomeIcon.Robot,
                [
                    nameof(AIConfig.FollowSlot), nameof(AIConfig.MovementMode), nameof(AIConfig.ForbidMovement), nameof(AIConfig.ForbidAIMovementMounted),
                ]),
                new(AIFollowingSection, FontAwesomeIcon.Users,
                [
                    nameof(AIConfig.FollowDuringCombat), nameof(AIConfig.FollowDuringActiveBossModule), nameof(AIConfig.FollowOutOfCombat), nameof(AIConfig.MaxDistanceToSlot),
                    nameof(AIConfig.FocusTargetMaster), nameof(AIConfig.FollowTarget), nameof(AIConfig.MaxDistanceToTarget), nameof(AIConfig.MinDistance),
                ]),
                new("身位", FontAwesomeIcon.Crosshairs, [nameof(AIConfig.DesiredPositional), nameof(AIConfig.FollowRSRDesiredPositional)]),
                new("進階", FontAwesomeIcon.Cogs, [nameof(AIConfig.MoveDelay), nameof(AIConfig.PreferredDistance), nameof(AIConfig.DisableObstacleMaps), nameof(AIConfig.BroadcastToSlaves)]),
                new(AIPresetSection, FontAwesomeIcon.Bolt, [nameof(AIConfig.ForbidActions), nameof(AIConfig.ManualTarget), nameof(AIConfig.AutoAFK), nameof(AIConfig.AFKModeTimer)]),
            ],
            Fields = new()
            {
                [nameof(AIConfig.FollowDuringCombat)] = new(EnabledWhen: FullMovement),
                [nameof(AIConfig.FollowDuringActiveBossModule)] = new(Depends: nameof(AIConfig.FollowDuringCombat)),
                [nameof(AIConfig.FollowOutOfCombat)] = new(EnabledWhen: FullMovement),
                [nameof(AIConfig.MaxDistanceToSlot)] = new(Format: "%.1f y", Step: 0.1f, EnabledWhen: FullMovement),
                [nameof(AIConfig.FollowTarget)] = new(EnabledWhen: FullMovement),
                [nameof(AIConfig.MaxDistanceToTarget)] = new(Depends: nameof(AIConfig.FollowTarget), Format: "%.1f y", Step: 0.1f),
                [nameof(AIConfig.MinDistance)] = new(Depends: nameof(AIConfig.FollowTarget), Format: "%.1f y", Step: 0.1f),
                [nameof(AIConfig.DesiredPositional)] = new(EnabledWhen: PositionalsUsed),
                [nameof(AIConfig.FollowRSRDesiredPositional)] = new(EnabledWhen: PositionalsUsed),
                [nameof(AIConfig.AFKModeTimer)] = new(Depends: nameof(AIConfig.AutoAFK), Format: "%.0f s", Step: 1f),
                [nameof(AIConfig.MoveDelay)] = new(Format: "%.2f s", Step: 0.05f),
                [nameof(AIConfig.PreferredDistance)] = new(Format: "%.1f y", Step: 0.1f),
            },
            SectionLead = static (_, section, _, _) =>
            {
                if (AIManager.Instance is not { } ai)
                {
                    return;
                }

                if (section == AIMovementSection)
                {
                    AIControls.EnabledRow(ai, true);
                }
                else if (section == AIFollowingSection && !FullMovement(Service.Config.Get<AIConfig>()))
                {
                    M3Widgets.Banner("##ai_following_off", "Following is off while Movement is set to Positional only.", M3Severity.Info, FontAwesomeIcon.InfoCircle);
                    ImGui.Dummy(new(0f, M3.Space1));
                }
                else if (section == AIPresetSection)
                {
                    AIControls.PresetRow(ai, "A BossMod autorotation preset for the AI to run. Not supported by Combat Reborn; leave it on None when you use Rotation Solver Reborn.");
                }
            },
        },

        [typeof(AutorotationConfig)] = new()
        {
            Name = "自動循環",
            Icon = FontAwesomeIcon.Bolt,
            Description = "When BossMod's own autorotation runs and stops. Unsupported by Combat Reborn",
            Tags = ["unsupported", "rotation"],
            Notice = (M3Severity.Warning, FontAwesomeIcon.ExclamationTriangle, "BossMod's own autorotation is not supported by Combat Reborn. Please don't ask for help with it on the Combat Reborn Discord."),
            Sections =
            [
                new("介面", FontAwesomeIcon.Desktop,
                [
                    nameof(AutorotationConfig.ShowUI), nameof(AutorotationConfig.ShowDTR), nameof(AutorotationConfig.HideDefaultPresets), nameof(AutorotationConfig.ShowPositionals),
                    nameof(AutorotationConfig.FollowRSRDesiredPositional),
                ]),
                new("自動停止", FontAwesomeIcon.StopCircle,
                [
                    nameof(AutorotationConfig.ClearPresetOnDeath), nameof(AutorotationConfig.ClearPresetOnCombatEnd), nameof(AutorotationConfig.ClearPresetOnLuring),
                    nameof(AutorotationConfig.ClearForceDisableOnCombatEnd),
                ]),
                new("開怪保護", FontAwesomeIcon.ShieldAlt, [nameof(AutorotationConfig.EarlyPullThreshold), nameof(AutorotationConfig.PlannedPullSafety)]),
            ],
            Fields = new() { [nameof(AutorotationConfig.EarlyPullThreshold)] = new(Format: "%.1f s") },
        },

        [typeof(ZoneModuleConfig)] = new()
        {
            Name = "副本自動化",
            Icon = FontAwesomeIcon.Route,
            Description = "Zone modules that can play through quest battles and solo duties",
            Tags = ["full duty automation", "zone", "quest"],
            Sections =
            [
                new("一般", FontAwesomeIcon.None, [nameof(ZoneModuleConfig.MinMaturity), nameof(ZoneModuleConfig.EnableQuestBattles), nameof(ZoneModuleConfig.UseDash)]),
                new("顯示", FontAwesomeIcon.WindowMaximize, [nameof(ZoneModuleConfig.ShowWaypoints), nameof(ZoneModuleConfig.Lock), nameof(ZoneModuleConfig.TransparentMode)]),
            ],
            Fields = new() { [nameof(ZoneModuleConfig.MinMaturity)] = new(Options: _maturityOptions) },
        },

        [typeof(ReplayManagementConfig)] = new()
        {
            Icon = FontAwesomeIcon.Film,
            Description = "Recording fights for bug reports, module development and cooldown planning",
            Tags = ["record", "log"],
            Sections =
            [
                new("錄製", FontAwesomeIcon.Video,
                [
                    nameof(ReplayManagementConfig.ShowUI), nameof(ReplayManagementConfig.ImportantDutyAlert), nameof(ReplayManagementConfig.AutoRecord), nameof(ReplayManagementConfig.AutoARR),
                    nameof(ReplayManagementConfig.Anonymize), nameof(ReplayManagementConfig.MaxReplays), nameof(ReplayManagementConfig.WorldLogFormat),
                ]),
                new("封包", FontAwesomeIcon.NetworkWired,
                [
                    nameof(ReplayManagementConfig.RecordServerPackets), nameof(ReplayManagementConfig.FilterNoisyServerPackets), nameof(ReplayManagementConfig.DumpServerPackets), nameof(ReplayManagementConfig.DumpServerPacketsPlayerOnly),
                    nameof(ReplayManagementConfig.DumpClientPackets),
                ]),
            ],
            Fields = new()
            {
                [nameof(ReplayManagementConfig.MaxReplays)] = new(Tooltip: "0 keeps every replay."),
                [nameof(ReplayManagementConfig.FilterNoisyServerPackets)] = new(Depends: nameof(ReplayManagementConfig.RecordServerPackets)),
                [nameof(ReplayManagementConfig.DumpServerPacketsPlayerOnly)] = new(Depends: nameof(ReplayManagementConfig.DumpServerPackets)),
            },
        },

        [typeof(DeveloperConfig)] = new()
        {
            Name = "開發者",
            Icon = FontAwesomeIcon.Code,
            Description = "Settings for people working on BossMod Reborn itself",
            Tags = ["developer settings", "obstacle"],
            Fields = new() { [nameof(DeveloperConfig.MapSourcePath)] = new(Depends: nameof(DeveloperConfig.MapLoadFromSource)) },
        },
    };

    private static void SmartTargetingRow(ActionTweaksConfig config)
    {
        var rsrEnabled = ActionTweaksConfig.IsRSREnabled();
        const string supporting = "If the usual (mouseover/primary) target is not valid for an action, select the next best target automatically (e.g. co-tank for Shirk).";
        var row = M3SettingRow.Begin("Smart ability targeting", rsrEnabled ? $"{supporting}\nDo not use with Rotation Solver Reborn, which is currently loaded." : $"{supporting}\nDo not use with Rotation Solver Reborn.",
            M3Widgets.SwitchSize(), rsrEnabled ? M3.Scheme.Error : null);
        ImGui.SetCursorScreenPos(row.ControlPosition);
        if (M3Widgets.Switch("##SmartTargeting", ref config.SmartTargeting))
        {
            config.Modified.Fire();
        }
        M3SettingRow.End(row);
    }
}

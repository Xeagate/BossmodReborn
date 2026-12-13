using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Autorotation;

public static class UIStrategyValue
{
    private static readonly (string Name, float Value)[] PriorityBaselines =
    [
        ("極低", ActionQueue.Priority.VeryLow),
        ("低", ActionQueue.Priority.Low),
        ("中", ActionQueue.Priority.Medium),
        ("高", ActionQueue.Priority.High),
        ("極高", ActionQueue.Priority.VeryHigh),
    ];

    // Match both the strategy type and the exact registered spell. Never infer IDs from
    // option position: e.g. a utility track may also contain a no-action entry.
    private static ActionID MultiAction(Type optionType, string text) => text switch
    {
        "Use Sheltron" when optionType == typeof(ClassPLDUtility.ShelOption) => ActionID.MakeSpell(PLD.AID.Sheltron),
        "Use Holy Sheltron" when optionType == typeof(ClassPLDUtility.ShelOption) => ActionID.MakeSpell(PLD.AID.HolySheltron),
        "Use Intervention" when optionType == typeof(ClassPLDUtility.ShelOption) => ActionID.MakeSpell(PLD.AID.Intervention),
        "Use Sentinel" when optionType == typeof(ClassPLDUtility.SentOption) => ActionID.MakeSpell(PLD.AID.Sentinel),
        "Use Guardian" when optionType == typeof(ClassPLDUtility.SentOption) => ActionID.MakeSpell(PLD.AID.Guardian),
        "Use Vengeance" when optionType == typeof(ClassWARUtility.VengOption) => ActionID.MakeSpell(WAR.AID.Vengeance),
        "Use Damnation" when optionType == typeof(ClassWARUtility.VengOption) => ActionID.MakeSpell(WAR.AID.Damnation),
        "Use Bloodwhetting" when optionType == typeof(ClassWARUtility.BWOption) => ActionID.MakeSpell(WAR.AID.Bloodwhetting),
        "Use Raw Intuition" when optionType == typeof(ClassWARUtility.BWOption) => ActionID.MakeSpell(WAR.AID.RawIntuition),
        "Use Nascent Flash" when optionType == typeof(ClassWARUtility.BWOption) => ActionID.MakeSpell(WAR.AID.NascentFlash),
        "Use Shadow Wall" when optionType == typeof(ClassDRKUtility.WallOption) => ActionID.MakeSpell(DRK.AID.ShadowWall),
        "Use Shadowed Vigil" when optionType == typeof(ClassDRKUtility.WallOption) => ActionID.MakeSpell(DRK.AID.ShadowedVigil),
        "Use Cure" when optionType == typeof(ClassWHMUtility.CureOption) => ActionID.MakeSpell(WHM.AID.Cure),
        "Use Cure II" when optionType == typeof(ClassWHMUtility.CureOption) => ActionID.MakeSpell(WHM.AID.CureII),
        "Use Cure III" when optionType == typeof(ClassWHMUtility.CureOption) => ActionID.MakeSpell(WHM.AID.CureIII),
        "Use Medica II" when optionType == typeof(ClassWHMUtility.MedicaOption) => ActionID.MakeSpell(WHM.AID.MedicaII),
        "Use Medica III" when optionType == typeof(ClassWHMUtility.MedicaOption) => ActionID.MakeSpell(WHM.AID.MedicaIII),
        "Use Heart of Stone" when optionType == typeof(ClassGNBUtility.HoCOption) => ActionID.MakeSpell(GNB.AID.HeartOfStone),
        "Use Heart of Corundum" when optionType == typeof(ClassGNBUtility.HoCOption) => ActionID.MakeSpell(GNB.AID.HeartOfCorundum),
        "Use Liturgy of the Bell" when optionType == typeof(ClassWHMUtility.LiturgyOption) => ActionID.MakeSpell(WHM.AID.LiturgyOfTheBell),
        "Use Liturgy of the Bell End" when optionType == typeof(ClassWHMUtility.LiturgyOption) => ActionID.MakeSpell(WHM.AID.LiturgyOfTheBellEnd),
        _ => default
    };

    // Presentation only: keep internal names, enum values and priorities unchanged.
    // A label alone is not sufficient: require the exact spell in this track's metadata.
    // Only direct single-spell labels declared by the standard strategy tracks are eligible.
    private static ActionID TrackAction(StrategyConfig cfg)
    {
        if (cfg is not StrategyConfigTrack track || track.AssociatedActions.Count == 0)
            return default;

        // A family track may carry upgrades or follow-ups. Match the complete declared
        // sequence, not just the English heading or the first action in the list.
        if (track.AssociatedActions.Count > 1)
        {
            var ids = track.AssociatedActions;
            bool Matches(params ReadOnlySpan<ActionID> declared) => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ids).SequenceEqual(declared);
            return cfg.DisplayName switch
            {
                "Dia" when Matches(ActionID.MakeSpell(WHM.AID.Dia), ActionID.MakeSpell(WHM.AID.AeroII), ActionID.MakeSpell(WHM.AID.Aero)) => ids[0],
                "Reawaken" when Matches(ActionID.MakeSpell(VPR.AID.Reawaken), ActionID.MakeSpell(VPR.AID.FirstGeneration), ActionID.MakeSpell(VPR.AID.SecondGeneration), ActionID.MakeSpell(VPR.AID.ThirdGeneration), ActionID.MakeSpell(VPR.AID.FourthGeneration), ActionID.MakeSpell(VPR.AID.Ouroboros)) => ids[0],
                "Eukrasian Dosis" when Matches(ActionID.MakeSpell(SGE.AID.Eukrasia), ActionID.MakeSpell(SGE.AID.EukrasianDosis), ActionID.MakeSpell(SGE.AID.EukrasianDosisII), ActionID.MakeSpell(SGE.AID.EukrasianDosisIII), ActionID.MakeSpell(SGE.AID.EukrasianDyskrasia)) => ids[1],
                "Phlegma" when Matches(ActionID.MakeSpell(SGE.AID.Phlegma), ActionID.MakeSpell(SGE.AID.PhlegmaII), ActionID.MakeSpell(SGE.AID.PhlegmaIII)) => ids[0],
                "Toxikon" when Matches(ActionID.MakeSpell(SGE.AID.Toxikon), ActionID.MakeSpell(SGE.AID.ToxikonII)) => ids[0],
                "Sheltron" when Matches(ActionID.MakeSpell(PLD.AID.Sheltron), ActionID.MakeSpell(PLD.AID.HolySheltron)) => ids[0],
                "Automaton Queen" when Matches(ActionID.MakeSpell(MCH.AID.AutomatonQueen), ActionID.MakeSpell(MCH.AID.RookAutoturret), ActionID.MakeSpell(MCH.AID.QueenOverdrive), ActionID.MakeSpell(MCH.AID.RookOverdrive)) => ids[0],
                "Dragonfire Dive" when Matches(ActionID.MakeSpell(DRG.AID.DragonfireDive), ActionID.MakeSpell(DRG.AID.RiseOfTheDragon)) => ids[0],
                "Stardiver" when Matches(ActionID.MakeSpell(DRG.AID.Stardiver), ActionID.MakeSpell(DRG.AID.Starcross)) => ids[0],
                "Fan Dance" when Matches(ActionID.MakeSpell(DNC.AID.FanDance), ActionID.MakeSpell(DNC.AID.FanDanceII)) => ids[0],
                "Atonement" when Matches(ActionID.MakeSpell(PLD.AID.Atonement), ActionID.MakeSpell(PLD.AID.Supplication), ActionID.MakeSpell(PLD.AID.Sepulchre)) => ids[0],
                "Bloodfest" when Matches(ActionID.MakeSpell(GNB.AID.Bloodfest), ActionID.MakeSpell(GNB.AID.NoMercy)) => ids[0],
                "Edge of Shadow" when Matches(ActionID.MakeSpell(DRK.AID.EdgeOfDarkness), ActionID.MakeSpell(DRK.AID.EdgeOfShadow), ActionID.MakeSpell(DRK.AID.FloodOfDarkness), ActionID.MakeSpell(DRK.AID.FloodOfShadow)) => ids[1],
                "Bloodspiller" when Matches(ActionID.MakeSpell(DRK.AID.Bloodspiller), ActionID.MakeSpell(DRK.AID.Quietus)) => ids[0],
                "Delirium" when Matches(ActionID.MakeSpell(DRK.AID.BloodWeapon), ActionID.MakeSpell(DRK.AID.Delirium)) => ids[1],
                "Salted Earth" when Matches(ActionID.MakeSpell(DRK.AID.SaltedEarth), ActionID.MakeSpell(DRK.AID.SaltAndDarkness)) => ids[0],
                "Carve & Spit" when Matches(ActionID.MakeSpell(DRK.AID.CarveAndSpit), ActionID.MakeSpell(DRK.AID.AbyssalDrain)) => ids[0],
                "Queen" when Matches(ActionID.MakeSpell(MCH.AID.AutomatonQueen), ActionID.MakeSpell(MCH.AID.RookAutoturret)) => ids[0],
                "Tech Step" when Matches(ActionID.MakeSpell(DNC.AID.TechnicalStep), ActionID.MakeSpell(DNC.AID.SingleTechnicalFinish), ActionID.MakeSpell(DNC.AID.DoubleTechnicalFinish), ActionID.MakeSpell(DNC.AID.TripleTechnicalFinish), ActionID.MakeSpell(DNC.AID.QuadrupleTechnicalFinish), ActionID.MakeSpell(DNC.AID.SingleTechnicalFinish2), ActionID.MakeSpell(DNC.AID.DoubleTechnicalFinish2), ActionID.MakeSpell(DNC.AID.TripleTechnicalFinish2), ActionID.MakeSpell(DNC.AID.QuadrupleTechnicalFinish2)) => ids[0],
                "Soul Slice" when Matches(ActionID.MakeSpell(RPR.AID.SoulSlice), ActionID.MakeSpell(RPR.AID.SoulScythe)) => ids[0],
                "Chain Stratagem" when Matches(ActionID.MakeSpell(SCH.AID.ChainStratagem), ActionID.MakeSpell(SCH.AID.Dissipation)) => ids[0],
                _ => default
            };
        }

        var spell = cfg.DisplayName switch
        {
            "Reawaken" => ActionID.MakeSpell(VPR.AID.Reawaken),
            "Gyoten" => ActionID.MakeSpell(SAM.AID.HissatsuGyoten),
            "Yaten" => ActionID.MakeSpell(SAM.AID.HissatsuYaten),
            "Holy Spirit" => ActionID.MakeSpell(PLD.AID.HolySpirit),
            "Unmend" => ActionID.MakeSpell(DRK.AID.Unmend),
            "Living Shadow" => ActionID.MakeSpell(DRK.AID.LivingShadow),
            "Disesteem" => ActionID.MakeSpell(DRK.AID.Disesteem),
            "Shadowbringer" => ActionID.MakeSpell(DRK.AID.Shadowbringer),
            "Forked Raiju" => ActionID.MakeSpell(NIN.AID.ForkedRaiju),
            "Riddle of Fire" => ActionID.MakeSpell(MNK.AID.RiddleOfFire),
            "Fire's Reply" => ActionID.MakeSpell(MNK.AID.FiresReply),
            "Riddle of Wind" => ActionID.MakeSpell(MNK.AID.RiddleOfWind),
            "Wind's Reply" => ActionID.MakeSpell(MNK.AID.WindsReply),
            "Perfect Balance" => ActionID.MakeSpell(MNK.AID.PerfectBalance),
            "Six-Sided Star" => ActionID.MakeSpell(MNK.AID.SixSidedStar),
            "Form Shift" => ActionID.MakeSpell(MNK.AID.FormShift),
            "Thunderclap" => ActionID.MakeSpell(MNK.AID.Thunderclap),
            "Divination" => ActionID.MakeSpell(AST.AID.Divination),
            "Variant Ultimatum" => ActionID.MakeSpell(ClassShared.AID.VariantUltimatum),
            "Variant Eagle Eye Shot" => ActionID.MakeSpell(ClassShared.AID.VariantEagleEyeShot),
            "Arms' Length" => ActionID.MakeSpell(ClassShared.AID.ArmsLength),
            "Head Graze" => ActionID.MakeSpell(ClassShared.AID.HeadGraze),
            "Second Wind" => ActionID.MakeSpell(ClassShared.AID.SecondWind),
            "Feint" => ActionID.MakeSpell(ClassShared.AID.Feint),
            "Addle" => ActionID.MakeSpell(ClassShared.AID.Addle),
            "Ley Lines" => ActionID.MakeSpell(BLM.AID.LeyLines),
            "Manafont" => ActionID.MakeSpell(BLM.AID.Manafont),
            "Amplifier" => ActionID.MakeSpell(BLM.AID.Amplifier),
            "Manaward" => ActionID.MakeSpell(BLM.AID.Manaward),
            "Triplecast" => ActionID.MakeSpell(BLM.AID.Triplecast),
            "Swiftcast" => ActionID.MakeSpell(ClassShared.AID.Swiftcast),
            "Aetherial Manipulation" => ActionID.MakeSpell(BLM.AID.AetherialManipulation),
            "Technical Step" => ActionID.MakeSpell(DNC.AID.TechnicalStep),
            "Devilment" => ActionID.MakeSpell(DNC.AID.Devilment),
            "Flourish" => ActionID.MakeSpell(DNC.AID.Flourish),
            "Curing Waltz" => ActionID.MakeSpell(DNC.AID.CuringWaltz),
            "Peloton" => ActionID.MakeSpell(DNC.AID.Peloton),
            "Lance Charge" => ActionID.MakeSpell(DRG.AID.LanceCharge),
            "Battle Litany" => ActionID.MakeSpell(DRG.AID.BattleLitany),
            "Life Surge" => ActionID.MakeSpell(DRG.AID.LifeSurge),
            "Wyrmwind Thrust" => ActionID.MakeSpell(DRG.AID.WyrmwindThrust),
            "Piercing Talon" => ActionID.MakeSpell(DRG.AID.PiercingTalon),
            "True North" => ActionID.MakeSpell(ClassShared.AID.TrueNorth),
            "Winged Glide" => ActionID.MakeSpell(DRG.AID.WingedGlide),
            "Barrel Stabilizer" => ActionID.MakeSpell(MCH.AID.BarrelStabilizer),
            "Wildfire" => ActionID.MakeSpell(MCH.AID.Wildfire),
            "Hypercharge" => ActionID.MakeSpell(MCH.AID.Hypercharge),
            "Reassemble" => ActionID.MakeSpell(MCH.AID.Reassemble),
            "Flamethrower" => ActionID.MakeSpell(MCH.AID.Flamethrower),
            "Starry Muse" => ActionID.MakeSpell(PCT.AID.StarryMuse),
            "Striking Muse" => ActionID.MakeSpell(PCT.AID.StrikingMuse),
            "Subtractive Palette" => ActionID.MakeSpell(PCT.AID.SubtractivePalette),
            "Lucid Dreaming" => ActionID.MakeSpell(ClassShared.AID.LucidDreaming),
            "Fight or Flight" => ActionID.MakeSpell(PLD.AID.FightOrFlight),
            "Goring Blade" => ActionID.MakeSpell(PLD.AID.GoringBlade),
            "Intervene" => ActionID.MakeSpell(PLD.AID.Intervene),
            "Arcane Circle" => ActionID.MakeSpell(RPR.AID.ArcaneCircle),
            "Enshroud" => ActionID.MakeSpell(RPR.AID.Enshroud),
            "Communio" => ActionID.MakeSpell(RPR.AID.Communio),
            "Perfectio" => ActionID.MakeSpell(RPR.AID.Perfectio),
            "Gluttony" => ActionID.MakeSpell(RPR.AID.Gluttony),
            "Plentiful Harvest" => ActionID.MakeSpell(RPR.AID.PlentifulHarvest),
            "Harvest Moon" => ActionID.MakeSpell(RPR.AID.HarvestMoon),
            "Harpe" => ActionID.MakeSpell(RPR.AID.Harpe),
            "Arcane Crest" => ActionID.MakeSpell(RPR.AID.ArcaneCrest),
            "Soulsow" => ActionID.MakeSpell(RPR.AID.Soulsow),
            "Hell's Ingress" => ActionID.MakeSpell(RPR.AID.HellsIngress),
            "Meikyo Shisui" => ActionID.MakeSpell(SAM.AID.MeikyoShisui),
            "Ikishoten" => ActionID.MakeSpell(SAM.AID.Ikishoten),
            "Higanbana" => ActionID.MakeSpell(SAM.AID.Higanbana),
            "Shoha" => ActionID.MakeSpell(SAM.AID.Shoha),
            "Enpi" => ActionID.MakeSpell(SAM.AID.Enpi),
            "Meditate" => ActionID.MakeSpell(SAM.AID.Meditate),
            "Psyche" => ActionID.MakeSpell(SGE.AID.Psyche),
            "Pneuma" => ActionID.MakeSpell(SGE.AID.Pneuma),
            "Kardia" => ActionID.MakeSpell(SGE.AID.Kardia),
            "Soteria" => ActionID.MakeSpell(SGE.AID.Soteria),
            "Rhizomata" => ActionID.MakeSpell(SGE.AID.Rhizomata),
            "Druochole" => ActionID.MakeSpell(SGE.AID.Druochole),
            "Icarus" => ActionID.MakeSpell(SGE.AID.Icarus),
            "Serpent's Ire" => ActionID.MakeSpell(VPR.AID.SerpentsIre),
            "Uncoiled Fury" => ActionID.MakeSpell(VPR.AID.UncoiledFury),
            "Writhing Snap" => ActionID.MakeSpell(VPR.AID.WrithingSnap),
            "Slither" => ActionID.MakeSpell(VPR.AID.Slither),
            "Presence of Mind" => ActionID.MakeSpell(WHM.AID.PresenceOfMind),
            "Glare IV" => ActionID.MakeSpell(WHM.AID.GlareIV),
            "Assize" => ActionID.MakeSpell(WHM.AID.Assize),
            "Afflatus Misery" => ActionID.MakeSpell(WHM.AID.AfflatusMisery),
            _ => default
        };
        return spell.ID != 0 && track.AssociatedActions[0] == spell ? spell : default;
    }

    // A paired label describes two specific actions, not necessarily the first two entries:
    // e.g. the MCH track includes older levels; WHM lists Rapture before Solace.
    private static string? PairedTrackText(StrategyConfigTrack track, Func<ActionID, string?> lookup)
    {
        if (track.AssociatedActions.Count < 2)
            return null;

        (ActionID left, ActionID right) = track.DisplayName switch
        {
            "Standard Step / Finishing Move" => (ActionID.MakeSpell(DNC.AID.StandardStep), ActionID.MakeSpell(DNC.AID.FinishingMove)),
            "Geirskogul / Nastrond" => (ActionID.MakeSpell(DRG.AID.Geirskogul), ActionID.MakeSpell(DRG.AID.Nastrond)),
            "Jump / High Jump" => (ActionID.MakeSpell(DRG.AID.Jump), ActionID.MakeSpell(DRG.AID.HighJump)),
            "Double Check / Checkmate" => (ActionID.MakeSpell(MCH.AID.DoubleCheck), ActionID.MakeSpell(MCH.AID.Checkmate)),
            "Holy in White / Comet in Black" => (ActionID.MakeSpell(PCT.AID.HolyInWhite), ActionID.MakeSpell(PCT.AID.CometInBlack)),
            "Tempera Coat / Grassa" => (ActionID.MakeSpell(PCT.AID.TemperaCoat), ActionID.MakeSpell(PCT.AID.TemperaGrassa)),
            "Requiescat / Imperator" => (ActionID.MakeSpell(PLD.AID.Requiescat), ActionID.MakeSpell(PLD.AID.Imperator)),
            "Circle of Scorn / Expiacion" => (ActionID.MakeSpell(PLD.AID.CircleOfScorn), ActionID.MakeSpell(PLD.AID.Expiacion)),
            "Shadow of Death / Whorl of Death" => (ActionID.MakeSpell(RPR.AID.ShadowofDeath), ActionID.MakeSpell(RPR.AID.WhorlofDeath)),
            "Blood Stalk / Grim Swathe" => (ActionID.MakeSpell(RPR.AID.BloodStalk), ActionID.MakeSpell(RPR.AID.GrimSwathe)),
            "Soul Slice / Soul Scythe" => (ActionID.MakeSpell(RPR.AID.SoulSlice), ActionID.MakeSpell(RPR.AID.SoulScythe)),
            "Ogi Namikiri / Zanshin" => (ActionID.MakeSpell(SAM.AID.OgiNamikiri), ActionID.MakeSpell(SAM.AID.Zanshin)),
            "Senei / Guren" => (ActionID.MakeSpell(SAM.AID.HissatsuSenei), ActionID.MakeSpell(SAM.AID.HissatsuGuren)),
            "Shinten / Kyuten" => (ActionID.MakeSpell(SAM.AID.HissatsuShinten), ActionID.MakeSpell(SAM.AID.HissatsuKyuten)),
            "Third Eye / Tengentsu" => (ActionID.MakeSpell(SAM.AID.ThirdEye), ActionID.MakeSpell(SAM.AID.Tengentsu)),
            "Vicewinder / Vicepit" => (ActionID.MakeSpell(VPR.AID.Vicewinder), ActionID.MakeSpell(VPR.AID.Vicepit)),
            "Afflatus Solace / Rapture" => (ActionID.MakeSpell(WHM.AID.AfflatusSolace), ActionID.MakeSpell(WHM.AID.AfflatusRapture)),
            _ => (default, default)
        };
        if (left.ID == 0 || right.ID == 0 || !track.AssociatedActions.Contains(left) || !track.AssociatedActions.Contains(right))
            return null;

        var divider = track.DisplayName.IndexOf(" / ", StringComparison.Ordinal);
        var first = lookup(left) ?? $"{track.DisplayName[..divider]}（待核）";
        var second = lookup(right) ?? $"{track.DisplayName[(divider + 3)..]}（待核）";
        return $"{first}／{second}";
    }

    internal static string TrackText(StrategyConfig cfg)
    {
        if (cfg.DisplayName.Length == 0)
            return cfg.InternalName;

        if (cfg is StrategyConfigTrack track && PairedTrackText(track, BossMod.RebornUI.OfficialTraditionalNames.ActionName) is { } pair)
            return pair;

        var action = TrackAction(cfg);
        return action.ID == 0 ? BossMod.RebornUI.TraditionalChineseUi.Translate(cfg.DisplayName)
            : BossMod.RebornUI.OfficialTraditionalNames.ActionName(action) ?? $"{cfg.DisplayName}（待核）";
    }

    internal static string OptionText(StrategyConfigTrack cfg, string text)
    {
        if (cfg.AssociatedActions.Count > 1)
        {
            var action = MultiAction(cfg.OptionEnum, text);
            if (action.ID != 0 && cfg.AssociatedActions.Contains(action))
                return $"施放 {BossMod.RebornUI.OfficialTraditionalNames.ActionName(action) ?? text[4..]}";
        }
        if (cfg.AssociatedActions.Count == 1)
        {
            if (cfg.OptionEnum == typeof(GenericUtility.SimpleOption) && text.StartsWith("Use ", StringComparison.Ordinal))
                return $"施放 {BossMod.RebornUI.OfficialTraditionalNames.ActionName(cfg.AssociatedActions[0]) ?? text[4..]}";
            if (cfg.OptionEnum == typeof(RoleTankUtility.ReprisalOption) && (text is "Use Reprisal (10s)" or "Use Reprisal (15s)"))
            {
                var name = BossMod.RebornUI.OfficialTraditionalNames.ActionName(cfg.AssociatedActions[0]) ?? "Reprisal";
                return $"施放 {name}（{(text == "Use Reprisal (10s)" ? 10 : 15)} 秒）";
            }
        }
        return text switch
        {
            "Standard usage: in burst, or to prevent overwriting buff" => "一般用法：爆發期間使用，或在增益即將被覆蓋時使用",
            "Use both charges in burst" => "爆發期間用掉兩層充能",
            "Use one charge in burst" => "爆發期間使用一層充能",
            "Only use when out of melee range" => "只在近戰範圍外使用",
            "Allow breaking combo if number of targets changes" => "目標數量改變時允許中斷連擊",
            "Use ~3s before predicted damage" => "預計受到傷害前約 3 秒使用",
            "Use 4s before predicted damage" => "預計受到傷害前 4 秒使用",
            "Apply shield to matching party members, if missing; ensure shield lasts until plan entry end" => "為符合條件且沒有護盾的隊員施加護盾，確保護盾持續至規劃項目結束",
            "Ensure specified targets are full HP by plan entry end" => "在規劃項目結束前將指定目標的 HP 補滿",
            "Faces the Forward direction relative to the Character" => "朝角色前方",
            "Faces the Backward direction relative to the Character" => "朝角色後方",
            "Faces the Forward direction relative to the Camera" => "朝鏡頭前方",
            "Faces the Backward direction relative to the Camera" => "朝鏡頭後方",
            "Use while outside melee range" or "Use as gapcloser if outside melee range" => "在近戰範圍外時施放",
            "Use while outside melee range; conserve one charge" => "在近戰範圍外時施放，保留一層充能",
            "Use as gapcloser if outside melee range; conserves 1 charge for manual usage" => "在近戰範圍外時施放，保留一層充能供手動使用",
            "Do not use automatically" => "不自動施放",
            "Do not touch stance" => "不變更坦克姿態",
            "Use stance if not already active" => "尚未開啟坦克姿態時啟用",
            "Remove stance if active" => "已開啟坦克姿態時解除",
            "Use LB3 if available" => "可用時施放 LB3",
            "Use LB2/3 if available" => "可用時施放 LB2 或 LB3",
            "Use any LB if available" => "可用時施放任一等級的 LB",
            "Use LB2 if available, but not LB3" => "只施放 LB2，不施放 LB3",
            "Use LB1 if available, but not LB2+" => "只施放 LB1，不施放 LB2 以上",
            "Use LB1/2 if available, but not LB3" => "只施放 LB1 或 LB2，不施放 LB3",
            "Use player's target" => "使用玩家目前的目標",
            "Automatically pick best target for all actions" => "自動為所有技能選擇最佳目標",
            "Automatically pick best target; player target must be hit" => "自動選擇最佳目標，且必須命中玩家的目標",
            "Automatically pick best target; if player has a target, hit it" => "自動選擇最佳目標；若玩家有目標，須命中該目標",
            "Use AOE rotation if beneficial" => "範圍攻擊較有利時使用範圍循環",
            "Use single-target rotation" => "使用單體循環",
            "Always use AOE rotation, even on one target" => "即使只有一個目標，也使用範圍循環",
            "Use single-target rotation; do not use ANY actions that can hit multiple targets" => "使用單體循環，禁用所有可命中多個目標的技能",
            "Summon fairy if missing" => "小仙女不在場時召喚",
            "Dismiss fairy if summoned" => "小仙女在場時遣返",
            "Use on a low-HP or otherwise random ally if it's about to overcap" => "即將溢出時，優先對 HP 偏低的隊友使用，否則隨機選一人",
            "Don't automatically use" => "不自動使用",
            "Use if it would hit any target" => "能命中任一目標時使用",
            "Use if it would hit all targets" => "能命中所有目標時使用",
            "Only use during raid buffs" => "只在團隊增益期間使用",
            "Use dives according to standard rotation" => "依標準循環使用跳躍技能",
            "Only use dives that do not change your position" => "只使用不會改變自身位置的跳躍技能",
            "Do not use either" => "兩招都不使用",
            "Keep GCD rolling" => "保持 GCD 運轉",
            "Delay GCD until end of current plan entry" => "延後 GCD，直到目前的規劃項目結束",
            "Use standard rotation" => "依標準循環使用",
            "Use ~4 GCDs before next buff window" => "在下個增益時段前約 4 個 GCD 使用",
            "Use out of combat or if no enemies are nearby" => "非戰鬥時或附近沒有敵人時使用",
            "Use out of combat, or if no enemies are in melee range" => "非戰鬥時或近戰範圍內沒有敵人時使用",
            "Use in opener, or on cooldown (unless downtime would interrupt it)" => "起手或冷卻完畢時使用，除非會被無法輸出的時段打斷",
            "Use ASAP, as long as a GCD has been used first (for early opener)" => "先打出一個 GCD 後盡快使用（提早起手）",
            "Use as soon as multiple targets can be hit" => "能命中多個目標時立刻使用",
            "Automatically use during burst window" => "在爆發時段內自動使用",
            "Use ASAP (early weave)" => "盡快使用（前段插入）",
            "Use ASAP (late weave)" => "盡快使用（後段插入）",
            "Use when outside melee range" => "超出近戰範圍時使用",
            "Hold until multiple targets will be hit" => "保留到能命中多個目標時",
            "Use on cooldown, unless it would overcap gauge" => "冷卻完成就使用，除非會使資源溢出",
            "Use ASAP, even if it would overcap gauge" => "盡快使用，即使會使資源溢出",
            "Use in raid buffs" => "在團隊增益期間使用",
            "Save for melee downtime" => "保留至近戰無法輸出時",
            "Refresh every 60s according to standard rotation" => "按標準循環每 60 秒更新一次",
            "Apply to target ASAP, regardless of remaining duration" => "不論剩餘時間，盡快對目標施加效果",
            "Use when out of range" => "超出範圍時使用",
            "Use every minute or so" => "約每分鐘使用一次",
            "Use ASAP, unless already active" => "盡快使用，已有此效果時除外",
            "Use if charges are capped" => "充能已滿時使用",
            "Standard opener, with haste buff before damage buff" => "標準起手，先套用加速再套用傷害增益",
            "Choose based on job DPS" => "依職業輸出選擇",
            "Do not automatically choose" => "不自動選擇",
            "Use on a specific party member" => "對指定隊友使用",
            "Summon at 50+ gauge" => "資源達 50 以上時召喚",
            "Summon at full gauge" => "資源滿時召喚",
            "Only summon during raid buffs, regardless of gauge" => "不論資源多寡，只在團隊增益期間召喚",
            "Do not summon" => "不召喚",
            "Use ASAP; delay in opener until tools are used" => "盡快使用，起手時等工具技能用完再施放",
            "Automatic usage, but save 3000 MP for TBN" => "自動使用，但為 TBN 保留 3000 MP",
            "Use ASAP, but save 3000 MP for TBN" => "盡快使用，但為 TBN 保留 3000 MP",
            "Use as a ranged GCD, or if raid buffs are about to expire" => "當作遠程 GCD 使用，或在團隊增益即將結束時使用",
            "Use during burst, only if multiple targets will be hit" => "只在爆發期間且能命中多個目標時使用",
            "Use ASAP, if multiple targets will be hit" => "能命中多個目標時盡快使用",
            "Automatically choose action; use on cooldown" => "自動選擇技能，冷卻完成就使用",
            "Use both charges during raid buffs" => "團隊增益期間用掉兩層充能",
            "Use one charge during raid buffs" => "團隊增益期間使用一層充能",
            "Use one charge ASAP" => "盡快使用一層充能",
            _ => BossMod.RebornUI.TraditionalChineseUi.Translate(text)
        };
    }

    private static string Criterion(StrategyEnemySelection value) => value switch
    {
        StrategyEnemySelection.Closest => "距離最近",
        StrategyEnemySelection.LowestCurHP => "目前 HP 最低",
        StrategyEnemySelection.HighestCurHP => "目前 HP 最高",
        StrategyEnemySelection.LowestMaxHP => "最大 HP 最低",
        StrategyEnemySelection.HighestMaxHP => "最大 HP 最高",
        _ => value.ToString()
    };

    public static List<string> Preview(StrategyValue value, StrategyConfigTrack cfg, BossModuleRegistry.Info? moduleInfo)
    {
        switch (value)
        {
            case StrategyValueTrack t:
                var opt = cfg.Options[t.Option];
                return [
                    $"選項：{OptionText(cfg, opt.UIName)}",
                    $"備註：{value.Comment}",
                    $"優先度：{(float.IsNaN(t.PriorityOverride) ? $"預設（{opt.DefaultPriority:f}）" : t.PriorityOverride.ToString("f"))}",
                    $"目標：{PreviewTarget(t, moduleInfo)}"
                ];
            default:
                return [];
        }
    }

    public static string PreviewTarget(StrategyValueTrack value, BossModuleRegistry.Info? moduleInfo)
    {
        var targetDetails = value.Target switch
        {
            StrategyTarget.PartyByAssignment => ((PartyRolesConfig.Assignment)value.TargetParam).ToString(),
            StrategyTarget.PartyWithLowestHP or StrategyTarget.PartyByFilter => PreviewParam((StrategyPartyFiltering)value.TargetParam),
            StrategyTarget.EnemyWithHighestPriority => Criterion((StrategyEnemySelection)value.TargetParam),
            StrategyTarget.EnemyByOID => $"{(moduleInfo?.ObjectIDType != null ? GeneratedEnumMetadata.ValueByRaw(moduleInfo.ObjectIDType, (uint)value.TargetParam).ToString() : "???")} (0x{value.TargetParam:X})",
            StrategyTarget.PointWaymark => $"{(Waymark)value.TargetParam}",
            _ => ""
        };
        var offsetDetails = value.Target == StrategyTarget.PointAbsolute ? $" {value.Offset1}x{value.Offset2}" : value.Offset1 != 0 ? $" + R{value.Offset1}，方向={value.Offset2}" : "";
        var targetLabel = TargetLabel(value.Target);
        return (targetDetails.Length > 0 ? $"{targetLabel}（{targetDetails}）" : targetLabel) + offsetDetails;
    }

    public static bool DrawEditor(StrategyValue value, StrategyConfigTrack cfg, BossModuleRegistry.Info? moduleInfo, int? level)
    {
        var modified = false;
        if (value is StrategyValueTrack tr)
        {
            modified |= DrawEditorTrackOption(tr, cfg, level);
            modified |= ImGui.InputText("備註###Comment", ref value.Comment, 512);
            modified |= DrawEditorPriority(tr);
            modified |= DrawEditorTarget(tr, cfg.Options[tr.Option].SupportedTargets, moduleInfo);
        }
        return modified;
    }

    public static bool DrawEditorTrackOption(StrategyValueTrack value, StrategyConfigTrack cfg, int? level, string label = "Option")
    {
        var modified = false;
        using (var combo = ImRaii.Combo(label == "Option" ? "選項###Option" : label, OptionText(cfg, cfg.Options[value.Option].UIName)))
        {
            if (combo)
            {
                for (var i = 0; i < cfg.Options.Count; ++i)
                {
                    var opt = cfg.Options[i];
                    if (level < opt.MinLevel || level > opt.MaxLevel)
                        continue; // filter out options outside our level

                    if (ImGui.Selectable($"{OptionText(cfg, opt.UIName)}###{opt.UIName}", i == value.Option))
                    {
                        modified = true;
                        value.Option = i;
                    }
                }
            }
        }
        return modified;
    }

    public static bool DrawEditorPriority(StrategyValueTrack value)
    {
        var modified = false;
        var overridePriority = !float.IsNaN(value.PriorityOverride);
        if (ImGui.Checkbox("覆寫優先度###Override priority", ref overridePriority))
        {
            modified = true;
            value.PriorityOverride = overridePriority ? ActionQueue.Priority.Low : float.NaN;
        }
        ImGui.SameLine();
        UIMisc.HelpMarker("""
            自訂這個技能的優先度，系統會和其他候選技能比較。
            建議先選一個基準值，再以小幅加減區分同一級的技能。
            * 極低（1000）：沒有其他技能可用時才會施放。
            * 低（2000）：不延誤輸出技能時才會施放；必要時可延後使用不會溢出的第二次充能。
            * 中（3000）：在下一個可用的插技空檔施放，不延誤共用冷卻技能或關鍵插技。通常每個共用冷卻週期至少有一個空檔。
            * 高（4000）：在下一個可用的插技空檔施放，不延誤共用冷卻技能，但設定不當可能打亂循環。
            * 極高（5000）：盡快施放，必要時會延誤共用冷卻技能。
            """);

        if (overridePriority)
        {
            var priority = value.PriorityOverride;
            var upperBound = Array.FindIndex(PriorityBaselines, b => b.Value > priority);
            var baselineIndex = upperBound switch
            {
                -1 => PriorityBaselines.Length - 1,
                0 => 0,
                _ => upperBound - 1
            };
            var priorityDelta = value.PriorityOverride - PriorityBaselines[baselineIndex].Value;

            using var indent = ImRaii.PushIndent();
            ImGui.SetNextItemWidth(100);
            using (var combo = ImRaii.Combo("###baseline", PriorityBaselines[baselineIndex].Name))
            {
                if (combo)
                {
                    for (var i = 0; i < PriorityBaselines.Length; ++i)
                    {
                        if (ImGui.Selectable(PriorityBaselines[i].Name, i == baselineIndex))
                        {
                            modified = true;
                            value.PriorityOverride = PriorityBaselines[i].Value + priorityDelta;
                        }
                    }
                }
            }
            ImGui.SameLine();
            ImGui.TextUnformatted("+");
            ImGui.SameLine();
            if (ImGui.InputFloat("###delta", ref priorityDelta))
            {
                modified = true;
                value.PriorityOverride = PriorityBaselines[baselineIndex].Value + priorityDelta;
            }
        }

        return modified;
    }

    public static bool DrawEditorTarget(StrategyValueTrack value, ActionTargets supportedTargets, BossModuleRegistry.Info? moduleInfo)
    {
        var modified = false;
        using (var combo = ImRaii.Combo("目標###Target", TargetLabel(value.Target)))
        {
            if (combo)
            {
                for (var i = StrategyTarget.Automatic; i < StrategyTarget.Count; ++i)
                {
                    if (AllowTarget(i, supportedTargets, moduleInfo) && ImGui.Selectable($"{TargetLabel(i)}###{i}", i == value.Target))
                    {
                        value.Target = i;
                        value.TargetParam = 0;
                        modified = true;
                    }
                }
            }
        }

        using var indent = ImRaii.PushIndent();
        switch (value.Target)
        {
            case StrategyTarget.PartyByAssignment:
                modified |= DrawEditorTargetParamCombo<PartyRolesConfig.Assignment>(ref value.TargetParam, "###Assignment");
                ImGui.SameLine();
                ImGui.TextUnformatted("隊伍定位");
                break;
            case StrategyTarget.PartyWithLowestHP:
            case StrategyTarget.PartyByFilter:
                if ((supportedTargets & ActionTargets.Self) != 0)
                {
                    modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.IncludeSelf, "包含自己###Allow self", false);
                }
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeTanks, "包含坦克###Allow tanks", true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeHealers, "包含治療職###Allow healers", true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeMelee, "包含近戰###Allow melee", true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeRanged, "包含遠程###Allow ranged", true);
                modified |= DrawEditorTargetParamFlags(ref value.TargetParam, StrategyPartyFiltering.ExcludeNoPredictedDamage, "僅限預計還會受到傷害###Only if more damage is expected", false);
                break;
            case StrategyTarget.EnemyWithHighestPriority:
                modified |= DrawEditorTargetParamCombo<StrategyEnemySelection>(ref value.TargetParam, "###Criterion", Criterion);
                ImGui.SameLine();
                ImGui.TextUnformatted("選擇條件");
                break;
            case StrategyTarget.EnemyByOID:
                if (moduleInfo?.ObjectIDType != null)
                {
                    var v = GeneratedEnumMetadata.ValueByRaw(moduleInfo.ObjectIDType, (uint)value.TargetParam);
                    if (UICombo.Enum("OID", moduleInfo.ObjectIDType, ref v))
                    {
                        value.TargetParam = (int)(uint)(object)v;
                        modified = true;
                    }
                }
                break;
            case StrategyTarget.PointWaymark:
                var wm = (Waymark)value.TargetParam;
                if (UICombo.Enum("Waymark", ref wm))
                {
                    value.TargetParam = (int)wm;
                    modified = true;
                }
                break;
        }

        if ((supportedTargets & ActionTargets.Area) != 0)
        {
            if (value.Target == StrategyTarget.PointAbsolute)
            {
                modified |= ImGui.InputFloat("X", ref value.Offset1);
                modified |= ImGui.InputFloat("Z", ref value.Offset2);
            }
            else
            {
                modified |= ImGui.DragFloat("偏移距離###Offset", ref value.Offset1, 0.1f, 0, 30);
                modified |= ImGui.DragFloat("方向###Direction", ref value.Offset2, 1, -180, 180);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip($"單位為度。0° 朝南，逆時針增加（90° 朝東、180° 朝北、−90° 朝西）。");
            }
        }

        return modified;
    }

    private static string TargetLabel(StrategyTarget target) => target switch
    {
        StrategyTarget.Automatic => "自動選擇",
        StrategyTarget.Self => "自己",
        StrategyTarget.PartyByAssignment => "依隊伍定位選人",
        StrategyTarget.PartyWithLowestHP => "隊伍中生命值最低者",
        StrategyTarget.PartyByFilter => "依條件篩選隊員",
        StrategyTarget.EnemyWithHighestPriority => "依優先條件選敵",
        StrategyTarget.EnemyByOID => "依物件識別碼選敵",
        StrategyTarget.PointAbsolute => "場地絕對座標",
        StrategyTarget.PointCenter => "以場地中心為基準",
        StrategyTarget.PointWaymark => "以場地標記為基準",
        _ => target.ToString()
    };

    public static bool AllowTarget(StrategyTarget t, ActionTargets supported, BossModuleRegistry.Info? moduleInfo) => (supported & ActionTargets.Area) != 0 || t switch
    {
        StrategyTarget.Self => (supported & ActionTargets.Self) != 0,
        StrategyTarget.PartyByAssignment => (supported & ActionTargets.Party) != 0,
        StrategyTarget.PartyWithLowestHP => (supported & ActionTargets.Party) != 0,
        StrategyTarget.EnemyWithHighestPriority => (supported & ActionTargets.Hostile) != 0,
        StrategyTarget.EnemyByOID => (supported & ActionTargets.Hostile) != 0 && moduleInfo != null,
        StrategyTarget.PointAbsolute or StrategyTarget.PointCenter or StrategyTarget.PointWaymark => false,
        _ => true
    };

    private static string PreviewParam(StrategyPartyFiltering pf)
    {
        string excludeIfSet(StrategyPartyFiltering flag, string value) => (pf & flag) != 0 ? $"，排除{value}" : "";
        return $"{((pf & StrategyPartyFiltering.IncludeSelf) != 0 ? "包含" : "排除")}自己"
            + excludeIfSet(StrategyPartyFiltering.ExcludeTanks, "坦克")
            + excludeIfSet(StrategyPartyFiltering.ExcludeHealers, "治療職")
            + excludeIfSet(StrategyPartyFiltering.ExcludeMelee, "近戰")
            + excludeIfSet(StrategyPartyFiltering.ExcludeRanged, "遠程")
            + excludeIfSet(StrategyPartyFiltering.ExcludeNoPredictedDamage, "預計不會受到傷害的玩家");
    }

    private static bool DrawEditorTargetParamCombo<E>(ref int current, string text, Func<E, string>? print = null) where E : struct, Enum
    {
        var value = (E)(object)current;
        if (!UICombo.Enum(text, ref value, print))
            return false;
        current = (int)(object)value;
        return true;
    }

    private static bool DrawEditorTargetParamFlags(ref int current, StrategyPartyFiltering flag, string text, bool inverted)
    {
        var isChecked = (((StrategyPartyFiltering)current) & flag) != 0 != inverted;
        if (!ImGui.Checkbox(text, ref isChecked))
            return false;
        current ^= (int)flag;
        return true;
    }
}

[AttributeUsage(AttributeTargets.Enum)]
public sealed class RendererAttribute(Type type) : Attribute
{
    public Type Type => type;
}

public sealed class RendererFactory
{
    private static RendererFactory? _instance;
    private readonly Dictionary<Type, IStrategyRenderer> _dict = [];

    public static bool Draw(StrategyContext context, StrategyConfig config, ref StrategyValue value)
    {
        var inst = (_instance ??= new()).Get(config.Renderer);

        ImGui.TableNextRow();
        using var _ = ImRaii.PushId(config.InternalName);
        ImGui.TableNextColumn();
        ImGui.AlignTextToFramePadding();
        inst.DrawLabel(context, config);
        ImGui.TableNextColumn();
        return inst.DrawValue(context, config, ref value);
    }

    private IStrategyRenderer Get(Type t) => _dict.TryGetValue(t, out var r) ? r : (_dict[t] = GeneratedFactories.CreateStrategyRenderer(t));
}

public interface IStrategyRenderer
{
    public void DrawLabel(StrategyContext context, StrategyConfig config);
    public bool DrawValue(StrategyContext context, StrategyConfig config, ref StrategyValue value);
}

public class TrackRenderer : IStrategyRenderer
{
    public virtual void DrawLabel(StrategyContext context, StrategyConfig config) => ImGui.TextWrapped(UIStrategyValue.TrackText(config));
    public bool DrawValue(StrategyContext context, StrategyConfig config, ref StrategyValue value)
    {
        var v = (StrategyValueTrack)value;
        if (DrawValue(context, (StrategyConfigTrack)config, ref v))
        {
            value = v;
            return true;
        }
        return false;
    }

    public virtual bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        string print(int ix) => UIStrategyValue.OptionText(config, config.Options[ix].DisplayName.Length > 0
            ? config.Options[ix].DisplayName
            : UICombo.EnumString(config.OptionEnum, (Enum)GeneratedEnumMetadata.Values(config.OptionEnum).GetValue(ix)!));
        bool filter(int ix) => (config.Options[ix].Context & context) != StrategyContext.None;

        return UICombo.EnumIndex(
            "",
            config.OptionEnum,
            ref value.Option,
            print,
            filter
        );
    }
}

public sealed class FloatRenderer : IStrategyRenderer
{
    public void DrawLabel(StrategyContext context, StrategyConfig config) => ImGui.TextWrapped(UIStrategyValue.TrackText(config));
    public bool DrawValue(StrategyContext context, StrategyConfig config, ref StrategyValue value)
    {
        var cfg = (StrategyConfigFloat)config;
        var f = ((StrategyValueFloat)value).Value;
        ImGui.SetNextItemWidth(200 * ImGuiHelpers.GlobalScale);
        if (cfg.Drag)
        {
            if (ImGui.SliderFloat("", ref f, cfg.MinValue, cfg.MaxValue))
            {
                value = new StrategyValueFloat() { Value = f };
                return true;
            }
        }
        else
        {
            if (ImGui.InputFloat("", ref f, cfg.Speed))
            {
                value = new StrategyValueFloat() { Value = f };
                return true;
            }
        }

        return false;
    }
}

public sealed class IntRenderer : IStrategyRenderer
{
    public void DrawLabel(StrategyContext context, StrategyConfig config) => ImGui.TextWrapped(UIStrategyValue.TrackText(config));
    public bool DrawValue(StrategyContext context, StrategyConfig config, ref StrategyValue value)
    {
        var cfg = (StrategyConfigInt)config;
        var f = ((StrategyValueInt)value).Value;
        ImGui.SetNextItemWidth(200 * ImGuiHelpers.GlobalScale);
        if (cfg.Drag)
        {
            if (ImGui.SliderLong("", ref f, cfg.MinValue, cfg.MaxValue))
            {
                value = new StrategyValueInt() { Value = f };
                return true;
            }
        }
        else
        {
            if (ImGui.InputLong("", ref f, (long)cfg.Speed))
            {
                value = new StrategyValueInt() { Value = f };
                return true;
            }
        }

        return false;
    }
}

public sealed class FakeFloatRenderer : TrackRenderer
{
    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var cur = (value.Option + 10) / 10f;
        var isOnHitbox = value.Option == 0;
        var modified = false;
        using (ImRaii.Disabled(isOnHitbox))
        {
            if (ImGui.SliderFloat("", ref cur, 1.1f, 30, "%.1f"))
            {
                value.Option = (int)(cur * 10f - 10f);
                modified = true;
            }
        }
        if (ImGui.Checkbox("停在目標判定圈邊緣###Stay on edge of hitbox", ref isOnHitbox))
        {
            value.Option = isOnHitbox ? 0 : 1;
            modified = true;
        }
        return modified;
    }
}

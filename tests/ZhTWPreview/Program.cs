using System.Reflection;
using System.Runtime.Loader;
using BossMod;
using BossMod.Autorotation;

AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev", name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};

static void Equal(string expected, string actual)
{
    if (expected != actual)
        throw new InvalidOperationException($"Expected '{expected}', got '{actual}'");
}

// Use the shipping assembly's display entry points, not a duplicate translation table.
var ui = typeof(UIStrategyValue).Assembly.GetType("BossMod.RebornUI.TraditionalChineseUi", true)!;
var translate = ui.GetMethod("TranslateHint", BindingFlags.Public | BindingFlags.Static)!.CreateDelegate<Func<string, string>>();
Equal("全團傷害（剩餘 3.4 秒）", translate("Raidwide 3.4s left"));
Equal("打斷或擊暈 測試目標！（全團傷害）（剩餘 10,2 秒）", translate("Interrupt/stun 測試目標! (Raidwide) 10,2s left"));
Equal("打斷！", translate("Interrupt!"));
Equal("擊暈 Enemy A！", translate("Stun Enemy A!"));
Equal("停止移動與所有動作！", translate("Stop everything!"));
Equal("Custom 2xs left", translate("Custom 2xs left"));
Equal("Unknown!", translate("Unknown!"));
Equal("s left", translate("s left"));

static string Preview(StrategyConfigTrack track, string source)
{
    track.Options.Clear();
    track.Options.Add(new StrategyOption("test", source));
    var result = UIStrategyValue.Preview(new StrategyValueTrack { Option = 0 }, track, null);
    Equal(source, track.Options[0].DisplayName);
    return result[0];
}

// No game sheets in CI: must keep the supplied skill name, not guess a translation.
var pld = new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "test", "", 0, typeof(TrackRenderer));
pld.AssociatedActions.Add(ActionID.MakeSpell(BossMod.PLD.AID.HolySheltron));
pld.AssociatedActions.Add(ActionID.MakeSpell(BossMod.PLD.AID.Sheltron));
Equal("選項：施放 Sheltron", Preview(pld, "Use Sheltron"));
Equal("選項：施放 Holy Sheltron", Preview(pld, "Use Holy Sheltron"));
Equal("選項：Use Intervention", Preview(pld, "Use Intervention")); // action not on this track
Equal("選項：Use Cure", Preview(pld, "Use Cure")); // wrong option type
Equal("選項：不自動施放", Preview(pld, "Do not use automatically"));
static void CheckAction(Type type, ActionID id, string source)
{
    var track = new StrategyConfigTrack(type, "test", "", 0, typeof(TrackRenderer));
    track.AssociatedActions.Add(default);
    track.AssociatedActions.Add(id);
    Equal("選項：施放 " + source[4..], Preview(track, source));
    track.AssociatedActions[1] = default;
    Equal("選項：" + source, Preview(track, source));
}
CheckAction(typeof(ClassPLDUtility.ShelOption), ActionID.MakeSpell(BossMod.PLD.AID.Sheltron), "Use Sheltron");
CheckAction(typeof(ClassPLDUtility.ShelOption), ActionID.MakeSpell(BossMod.PLD.AID.HolySheltron), "Use Holy Sheltron");
CheckAction(typeof(ClassPLDUtility.ShelOption), ActionID.MakeSpell(BossMod.PLD.AID.Intervention), "Use Intervention");
CheckAction(typeof(ClassPLDUtility.SentOption), ActionID.MakeSpell(BossMod.PLD.AID.Sentinel), "Use Sentinel");
CheckAction(typeof(ClassPLDUtility.SentOption), ActionID.MakeSpell(BossMod.PLD.AID.Guardian), "Use Guardian");
CheckAction(typeof(ClassWARUtility.VengOption), ActionID.MakeSpell(BossMod.WAR.AID.Vengeance), "Use Vengeance");
CheckAction(typeof(ClassWARUtility.VengOption), ActionID.MakeSpell(BossMod.WAR.AID.Damnation), "Use Damnation");
CheckAction(typeof(ClassWARUtility.BWOption), ActionID.MakeSpell(BossMod.WAR.AID.Bloodwhetting), "Use Bloodwhetting");
CheckAction(typeof(ClassWARUtility.BWOption), ActionID.MakeSpell(BossMod.WAR.AID.RawIntuition), "Use Raw Intuition");
CheckAction(typeof(ClassWARUtility.BWOption), ActionID.MakeSpell(BossMod.WAR.AID.NascentFlash), "Use Nascent Flash");
CheckAction(typeof(ClassDRKUtility.WallOption), ActionID.MakeSpell(BossMod.DRK.AID.ShadowWall), "Use Shadow Wall");
CheckAction(typeof(ClassDRKUtility.WallOption), ActionID.MakeSpell(BossMod.DRK.AID.ShadowedVigil), "Use Shadowed Vigil");
CheckAction(typeof(ClassWHMUtility.CureOption), ActionID.MakeSpell(BossMod.WHM.AID.Cure), "Use Cure");
CheckAction(typeof(ClassWHMUtility.CureOption), ActionID.MakeSpell(BossMod.WHM.AID.CureII), "Use Cure II");
CheckAction(typeof(ClassWHMUtility.CureOption), ActionID.MakeSpell(BossMod.WHM.AID.CureIII), "Use Cure III");
CheckAction(typeof(ClassWHMUtility.MedicaOption), ActionID.MakeSpell(BossMod.WHM.AID.MedicaII), "Use Medica II");
CheckAction(typeof(ClassWHMUtility.MedicaOption), ActionID.MakeSpell(BossMod.WHM.AID.MedicaIII), "Use Medica III");
CheckAction(typeof(ClassGNBUtility.HoCOption), ActionID.MakeSpell(BossMod.GNB.AID.HeartOfStone), "Use Heart of Stone");
CheckAction(typeof(ClassGNBUtility.HoCOption), ActionID.MakeSpell(BossMod.GNB.AID.HeartOfCorundum), "Use Heart of Corundum");
CheckAction(typeof(ClassWHMUtility.LiturgyOption), ActionID.MakeSpell(BossMod.WHM.AID.LiturgyOfTheBell), "Use Liturgy of the Bell");
CheckAction(typeof(ClassWHMUtility.LiturgyOption), ActionID.MakeSpell(BossMod.WHM.AID.LiturgyOfTheBellEnd), "Use Liturgy of the Bell End");
Console.WriteLine("Passed: 8 encounter text cases and 47 planner previews; source options unchanged.");

// Exercise the shipped display lookup with a failing optional language data source.
// No client, game installation, user config or live duty is used in these cases.
var translated = typeof(ModuleViewer).Assembly.GetType("BossMod.RebornUI.OfficialTraditionalNames", true)!;
var dutyLookup = translated.GetMethod("ReadDutyName", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<uint, Func<uint, string?>, Action<Exception>, string>>();
var duty = translated.GetMethod("Duty", BindingFlags.Static | BindingFlags.Public)!.CreateDelegate<Func<uint, string?>>();
var reportDuty = translated.GetMethod("ReportIndexDutyFallback", BindingFlags.Static | BindingFlags.Public)!.CreateDelegate<Func<uint, string?>>();
var warnings = new List<Exception>();
Equal("已核對", dutyLookup(280, row => row == 280 ? "已核對" : throw new InvalidOperationException(), warnings.Add));
Equal("", dutyLookup(280, _ => null, warnings.Add));
Equal("", dutyLookup(280, _ => "   ", warnings.Add));
Equal("", dutyLookup(280, _ => throw new NullReferenceException("missing optional row data"), warnings.Add));
Equal("", dutyLookup(280, _ => throw new FileNotFoundException("missing language file"), warnings.Add));
if (warnings.Count != 2 || warnings[0] is not NullReferenceException || warnings[1] is not FileNotFoundException)
    throw new InvalidOperationException("Unexpected optional lookup diagnostics");
try
{
    dutyLookup(280, _ => throw new ArgumentException("unrelated bug"), warnings.Add);
    throw new InvalidOperationException("Unrelated failure was swallowed.");
}
catch (ArgumentException ex) when (ex.Message == "unrelated bug") { }
Equal("絕 巴哈姆特殲滅戰", duty(280) ?? reportDuty(280) ?? "wrong fallback");
Equal("original", duty(uint.MaxValue) ?? reportDuty(uint.MaxValue) ?? "original");
Console.WriteLine("Passed: 8 optional duty name/fallback cases; no in-game UI exercised.");

// Verify deserialization with the actual Dalamud distribution, without loading a game.
var dalamud = Assembly.Load("Dalamud");
var manifestType = dalamud.GetType("Dalamud.Plugin.Internal.Types.Manifest.RemotePluginManifest", throwOnError: true)!;
var jsonType = Assembly.Load("Newtonsoft.Json").GetType("Newtonsoft.Json.JsonConvert", true)!;
var deserialize = jsonType.GetMethod("DeserializeObject", [typeof(string), typeof(Type)])!;
var list = (System.Collections.IList)deserialize.Invoke(null, [File.ReadAllText("tests/ZhTWPreview/repo.json"), typeof(List<>).MakeGenericType(manifestType)])!;
if (list.Count != 1) throw new InvalidOperationException("Expected a single plugin");
object Field(string key) => manifestType.GetProperty(key)!.GetValue(list[0])!;
Equal("BossModReborn", (string)Field("InternalName"));
Equal("BossMod Reborn（繁中預覽）", (string)Field("Name"));
Equal("0.1.0.9", Field("AssemblyVersion").ToString()!);
Equal("15", Field("DalamudApiLevel").ToString()!);
Equal("https://github.com/Xeagate/BossmodReborn/releases/download/0.1.0.9/latest.zip", Field("DownloadLinkInstall").ToString()!);
Equal(Field("DownloadLinkInstall").ToString()!, Field("DownloadLinkUpdate").ToString()!);
var repo = "https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json";
bool IsUpgrade(string installedId, string source, string installedVersion) =>
    installedId == (string)Field("InternalName") && source == repo &&
    Convert.ToInt32(Field("DalamudApiLevel")) == 15 && !Convert.ToBoolean(Field("IsTestingExclusive")) &&
    (Version)Field("AssemblyVersion") > Version.Parse(installedVersion);
if (!IsUpgrade("BossModReborn", repo, "0.1.0.8")
    || IsUpgrade("BossModReborn", repo, "0.1.0.9")
    || IsUpgrade("BossModReborn", repo, "7.5.8.15")
    || IsUpgrade("BossModReborn", "other-source", "0.1.0.8")
    || IsUpgrade("OtherPlugin", repo, "0.1.0.8"))
    throw new InvalidOperationException("Bad source, API or version filtering.");
Console.WriteLine("Passed: Dalamud RemotePluginManifest and 5 update eligibility simulations.");

// Display-only tests against the shipping assembly. These do not construct a game UI.
var label = ui.GetMethod("Translate", BindingFlags.Public | BindingFlags.Static)!.CreateDelegate<Func<string, string>>();
var trackText = typeof(UIStrategyValue).GetMethod("TrackText", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<StrategyConfig, string>>();
Equal("你正在攻擊無敵目標！", translate("Attacking invincible target!"));
Equal("即將被擊退到牆上！", translate("About to be knocked into wall!"));
Equal("魔法易傷，不要踩塔", translate("Magic Vuln - avoid towers"));
Equal("看向雕像！", translate("LOOK AT Statue!"));
Equal("背對雕像！", translate("LOOK AWAY from Statue!"));
Equal("北側分攤死刑", translate("Stack North (Shared TB)"));
Equal("引導雷射！", translate("Bait laser!"));
Equal("逆時針", translate("counterclockwise"));
Equal("順時針", translate("clockwise"));
Equal("集合分攤直線攻擊！（剩餘 4.3 秒）", translate("Stack for the line! 4.3s left"));
Equal("隊友 A: Spread!", translate("隊友 A: Spread!"));
Equal("Late bait #123", translate("Late bait #123"));
Equal("以鏡頭為準，向後", label("Camera-relative, backwards"));
Equal("場地：一般安全區域", label("Arena: typical safe zone"));
Equal("路徑搜尋偵錯顏色 6", label("Pathfinding debug colors 6"));
Equal("自動避開視線", label("Automatically avoid gazes"));
Equal("側面", label("Flank"));
Equal("背面", label("Rear"));
Equal("正面", label("Front"));
Equal("Only used by AI!", label("Only used by AI!"));
var displayTrack = new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "OriginalKey", "Targeting", 0, typeof(TrackRenderer));
Equal("目標選擇", trackText(displayTrack));
Equal("OriginalKey", displayTrack.InternalName);
Equal("Targeting", displayTrack.DisplayName);
Equal("Targeting", trackText(new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "Targeting", "", 0, typeof(TrackRenderer))));
Equal("選項：不使用", Preview(displayTrack, "Do not use"));
Equal("選項：自動", Preview(displayTrack, "Automatic"));
Equal("選項：停用", Preview(displayTrack, "Disabled"));
Equal("選項：UserPresetName", Preview(displayTrack, "UserPresetName"));
Console.WriteLine("Passed: 12 module prompts, 8 settings strings, 4 track and 4 strategy display cases.");

var mchDisplay = new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "WF", "Wildfire", 0, typeof(TrackRenderer));
mchDisplay.AssociatedActions.Add(ActionID.MakeSpell(BossMod.MCH.AID.Wildfire));
Equal("Wildfire（待核）", trackText(mchDisplay)); // no game sheet in CI
mchDisplay.AssociatedActions[0] = ActionID.MakeSpell(BossMod.PLD.AID.Sheltron);
Equal("Wildfire", trackText(mchDisplay)); // unrelated action is not silently substituted
mchDisplay.AssociatedActions.Add(ActionID.MakeSpell(BossMod.MCH.AID.Wildfire));
Equal("Wildfire", trackText(mchDisplay)); // do not collapse a multi-spell track
Equal("選項：電量達 100 時召喚", Preview(mchDisplay, "Summon at 100 Battery"));
Equal("選項：電量達 50 以上時召喚", Preview(mchDisplay, "Summon at 50+ Battery"));
Equal("選項：配合團隊增益召喚", Preview(mchDisplay, "Summon with raid buffs"));
Console.WriteLine("Passed: 3 spell-track guards and 3 battery option previews.");

var tabCaption = typeof(ConfigUI).GetMethod("TabCaption", BindingFlags.Static | BindingFlags.NonPublic)!
    .CreateDelegate<Func<string, string>>();
Equal("支援的副本###Supported fights", tabCaption("Supported fights"));
Equal("文字指令###Slash commands", tabCaption("Slash commands"));
Equal("循環預設方案###Autorotation presets", tabCaption("Autorotation presets"));
Equal("Other Plugin Settings", tabCaption("Other Plugin Settings"));
Console.WriteLine("Passed: 4 classic tab caption and lookup checks.");

Equal("遠離龍！", translate("Move away from dragons!"));
Equal("死刑：單吃", translate("Tankbuster: solo"));
Equal("死刑：分攤", translate("Tankbuster: shared"));
Equal("承接玩家的螢幕攻擊！", translate("Soak player monitor!"));
Equal("避開玩家的螢幕攻擊！", translate("GTFO from player monitor!"));
Equal("選項：治療所有人", Preview(displayTrack, "Heal everyone"));
Equal("選項：MP 低於 30% 時", Preview(displayTrack, "If MP is below 30%"));
Equal("顯示平台編號", label("Show platform numbers"));
Equal("扇形（順時針）", label("Cone (CW)"));
Equal("扇形（逆時針）", label("Cone (CCW)"));
Console.WriteLine("Passed: 5 additional Ultimate hints, 2 strategy options and 3 encounter settings.");

Equal("立即減傷！", translate("Mitigate NOW!"));
Equal("靠近連線對象！", translate("Move closer to tether partner!"));
Equal("遠離連線對象！", translate("Move away from tether partner!"));
Equal("首領即將反彈所有魔法傷害！", translate("Boss will reflect all magic damage!"));
Equal("首領正在反彈所有魔法傷害！", translate("Boss reflects all magic damage!"));
Equal("在光束中停止移動與所有動作！", translate("Stop everything while in beam!"));
Equal("接著分攤", translate("Next: stack"));
Equal("接著分散", translate("Next: spread"));
Console.WriteLine("Passed: 8 fixed encounter hints including directional and state pairs.");

Equal("選項：能命中任一目標時使用", Preview(displayTrack, "Use if it would hit any target"));
Equal("選項：能命中所有目標時使用", Preview(displayTrack, "Use if it would hit all targets"));
Equal("選項：保持 GCD 運轉", Preview(displayTrack, "Keep GCD rolling"));
Equal("選項：延後 GCD，直到目前的規劃項目結束", Preview(displayTrack, "Delay GCD until end of current plan entry"));
Equal("選項：冷卻完成就使用，除非會使資源溢出", Preview(displayTrack, "Use on cooldown, unless it would overcap gauge"));
Equal("選項：盡快使用，即使會使資源溢出", Preview(displayTrack, "Use ASAP, even if it would overcap gauge"));
Equal("選項：資源達 50 以上時召喚", Preview(displayTrack, "Summon at 50+ gauge"));
Equal("選項：團隊增益期間用掉兩層充能", Preview(displayTrack, "Use both charges during raid buffs"));
Equal("選項：團隊增益期間使用一層充能", Preview(displayTrack, "Use one charge during raid buffs"));
Equal("選項：盡快使用，但為 TBN 保留 3000 MP", Preview(displayTrack, "Use ASAP, but save 3000 MP for TBN"));
Equal("選項：Use ASAP, but save 3400 MP for TBN", Preview(displayTrack, "Use ASAP, but save 3400 MP for TBN"));
Equal("Keep GCD rolling", translate("Keep GCD rolling"));
var keepNote = UIStrategyValue.Preview(new StrategyValueTrack { Option = 0, Comment = "Use both charges during raid buffs" }, displayTrack, null);
Equal("備註：Use both charges during raid buffs", keepNote[1]);
Console.WriteLine("Passed: 13 option, context and user-comment checks.");

var pairedLabel = typeof(UIStrategyValue).GetMethod("PairedTrackText", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<StrategyConfigTrack, Func<ActionID, string?>, string?>>();
void CheckPair(string name, ActionID first, ActionID second, params ActionID[] ids)
{
    var track = new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "NoRename", name, 0, typeof(TrackRenderer));
    foreach (var id in ids)
        track.AssociatedActions.Add(id);

    var halves = name.Split(" / ");
    Equal($"{halves[0]}（待核）／{halves[1]}（待核）", trackText(track));
    Equal("第一個／第二個", pairedLabel(track, id => id == first ? "第一個" : id == second ? "第二個" : throw new InvalidOperationException())!);
    Equal($"第一個／{halves[1]}（待核）", pairedLabel(track, id => id == first ? "第一個" : null)!);
    Equal(name, track.DisplayName);
    Equal("NoRename", track.InternalName);
    if (!track.AssociatedActions.SequenceEqual(ids))
        throw new InvalidOperationException("Display changed the original action sequence.");
    track.AssociatedActions[Array.IndexOf(ids, second)] = default;
    Equal(name, trackText(track));
    if (pairedLabel(track, _ => throw new InvalidOperationException("Unexpected game sheet lookup")) != null)
        throw new InvalidOperationException("Mismatched skill pair was accepted.");
}

CheckPair("Standard Step / Finishing Move", ActionID.MakeSpell(BossMod.DNC.AID.StandardStep), ActionID.MakeSpell(BossMod.DNC.AID.FinishingMove), ActionID.MakeSpell(BossMod.DNC.AID.StandardStep), ActionID.MakeSpell(BossMod.DNC.AID.FinishingMove));
CheckPair("Geirskogul / Nastrond", ActionID.MakeSpell(BossMod.DRG.AID.Geirskogul), ActionID.MakeSpell(BossMod.DRG.AID.Nastrond), ActionID.MakeSpell(BossMod.DRG.AID.Geirskogul), ActionID.MakeSpell(BossMod.DRG.AID.Nastrond));
CheckPair("Jump / High Jump", ActionID.MakeSpell(BossMod.DRG.AID.Jump), ActionID.MakeSpell(BossMod.DRG.AID.HighJump), ActionID.MakeSpell(BossMod.DRG.AID.Jump), ActionID.MakeSpell(BossMod.DRG.AID.HighJump), ActionID.MakeSpell(BossMod.DRG.AID.MirageDive));
CheckPair("Double Check / Checkmate", ActionID.MakeSpell(BossMod.MCH.AID.DoubleCheck), ActionID.MakeSpell(BossMod.MCH.AID.Checkmate), ActionID.MakeSpell(BossMod.MCH.AID.GaussRound), ActionID.MakeSpell(BossMod.MCH.AID.Ricochet), ActionID.MakeSpell(BossMod.MCH.AID.DoubleCheck), ActionID.MakeSpell(BossMod.MCH.AID.Checkmate));
CheckPair("Holy in White / Comet in Black", ActionID.MakeSpell(BossMod.PCT.AID.HolyInWhite), ActionID.MakeSpell(BossMod.PCT.AID.CometInBlack), ActionID.MakeSpell(BossMod.PCT.AID.HolyInWhite), ActionID.MakeSpell(BossMod.PCT.AID.CometInBlack));
CheckPair("Tempera Coat / Grassa", ActionID.MakeSpell(BossMod.PCT.AID.TemperaCoat), ActionID.MakeSpell(BossMod.PCT.AID.TemperaGrassa), ActionID.MakeSpell(BossMod.PCT.AID.TemperaCoat), ActionID.MakeSpell(BossMod.PCT.AID.TemperaGrassa));
CheckPair("Requiescat / Imperator", ActionID.MakeSpell(BossMod.PLD.AID.Requiescat), ActionID.MakeSpell(BossMod.PLD.AID.Imperator), ActionID.MakeSpell(BossMod.PLD.AID.Requiescat), ActionID.MakeSpell(BossMod.PLD.AID.Imperator));
CheckPair("Circle of Scorn / Expiacion", ActionID.MakeSpell(BossMod.PLD.AID.CircleOfScorn), ActionID.MakeSpell(BossMod.PLD.AID.Expiacion), ActionID.MakeSpell(BossMod.PLD.AID.CircleOfScorn), ActionID.MakeSpell(BossMod.PLD.AID.SpiritsWithin), ActionID.MakeSpell(BossMod.PLD.AID.Expiacion));
CheckPair("Shadow of Death / Whorl of Death", ActionID.MakeSpell(BossMod.RPR.AID.ShadowofDeath), ActionID.MakeSpell(BossMod.RPR.AID.WhorlofDeath), ActionID.MakeSpell(BossMod.RPR.AID.ShadowofDeath), ActionID.MakeSpell(BossMod.RPR.AID.WhorlofDeath));
CheckPair("Blood Stalk / Grim Swathe", ActionID.MakeSpell(BossMod.RPR.AID.BloodStalk), ActionID.MakeSpell(BossMod.RPR.AID.GrimSwathe), ActionID.MakeSpell(BossMod.RPR.AID.BloodStalk), ActionID.MakeSpell(BossMod.RPR.AID.GrimSwathe));
CheckPair("Soul Slice / Soul Scythe", ActionID.MakeSpell(BossMod.RPR.AID.SoulSlice), ActionID.MakeSpell(BossMod.RPR.AID.SoulScythe), ActionID.MakeSpell(BossMod.RPR.AID.SoulSlice), ActionID.MakeSpell(BossMod.RPR.AID.SoulScythe));
CheckPair("Ogi Namikiri / Zanshin", ActionID.MakeSpell(BossMod.SAM.AID.OgiNamikiri), ActionID.MakeSpell(BossMod.SAM.AID.Zanshin), ActionID.MakeSpell(BossMod.SAM.AID.OgiNamikiri), ActionID.MakeSpell(BossMod.SAM.AID.Zanshin));
CheckPair("Senei / Guren", ActionID.MakeSpell(BossMod.SAM.AID.HissatsuSenei), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuGuren), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuSenei), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuGuren));
CheckPair("Shinten / Kyuten", ActionID.MakeSpell(BossMod.SAM.AID.HissatsuShinten), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuKyuten), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuShinten), ActionID.MakeSpell(BossMod.SAM.AID.HissatsuKyuten));
CheckPair("Third Eye / Tengentsu", ActionID.MakeSpell(BossMod.SAM.AID.ThirdEye), ActionID.MakeSpell(BossMod.SAM.AID.Tengentsu), ActionID.MakeSpell(BossMod.SAM.AID.ThirdEye), ActionID.MakeSpell(BossMod.SAM.AID.Tengentsu));
CheckPair("Vicewinder / Vicepit", ActionID.MakeSpell(BossMod.VPR.AID.Vicewinder), ActionID.MakeSpell(BossMod.VPR.AID.Vicepit), ActionID.MakeSpell(BossMod.VPR.AID.Vicewinder), ActionID.MakeSpell(BossMod.VPR.AID.Vicepit));
CheckPair("Afflatus Solace / Rapture", ActionID.MakeSpell(BossMod.WHM.AID.AfflatusSolace), ActionID.MakeSpell(BossMod.WHM.AID.AfflatusRapture), ActionID.MakeSpell(BossMod.WHM.AID.AfflatusRapture), ActionID.MakeSpell(BossMod.WHM.AID.AfflatusSolace));
Console.WriteLine("Passed: 17 paired track renderers, including WHM reversed order, MCH level upgrades, partial sheet and ID mismatch.");

Equal("解除自己身上的負面效果！（Doom）", translate("Cleanse yourself! (Doom)."));
Equal("你受到「doomed」影響，盡快解除！", translate("You were doomed! Get cleansed fast."));
Equal("解除 Rain Night 的負面效果！（Doom）", translate("Cleanse Rain Night! (Doom)"));
Equal("解除 天空·晨曦 的負面效果！", translate("Cleanse 天空·晨曦!"));
Equal("驅散 Tankbuster 的增益！", translate("Dispel Tankbuster!"));
Equal("選取 標記①！", translate("Target 標記①!"));
Equal("Rain 即將受到重擊！", translate("Big hit on Rain!"));
Equal("死刑目標：雷雲", translate("Tankbuster on 雷雲"));
Equal("搭檔：Moon in Rain（剩餘 8 秒）", translate("Partner: Moon in Rain in 8s"));
Equal("1,5 秒後擊退", translate("Knockback in 1,5s"));
Equal("0.0 秒後受擊", translate("Hit in 0.0s"));
Equal("0.3 秒後向前閃避", translate("Dodge forward in 0.3s"));
Equal("11.2 秒後向後閃避", translate("Dodge backward in 11.2s"));
Equal("6.1 秒後地磚碎裂", translate("Cell breaks in 6.1s"));
Equal("死刑 ×4", translate("Tankbuster x4"));
Equal("死刑 ×4（剩餘 3.1 秒）", translate("Tankbuster x4 3.1s left"));
Equal("盡量減少移動！（5/8 層）", translate("Minimize movement! 5/8 stacks"));
Equal("Wave Cannon 排隊位置：第 8 位（由西往東）", translate("Wave Cannon conga spot #8 (W->E)"));
Equal("Limit Cut 第 3 號：站到綠色標記", translate("Limit Cut #3: Stand on green spot"));
Equal("你的順序：3，目前順序：2", translate("Your order: 3, current order: 2"));
Equal("順序：5，位置：1", translate("Order: 5, position: 1"));
Equal("順序：7", translate("Order: 7"));
Equal("引導順序：3", translate("Bait order: 3"));
Equal("聚光燈順序：5", translate("Spotlight order: 5"));
Equal("打破順序：1", translate("Break order: 1"));
Equal("跳躍順序：2", translate("Jump order: 2"));
Equal("剩餘層數：0", translate("Remaining stacks: 0"));
Equal("範圍內的隊友人數：02", translate("Allies in radius: 02"));
Equal("組別：2", translate("Group: 2"));
Equal("旋轉：逆時針", translate("Rotation: CCW"));
Equal("旋轉：順時針", translate("Rotation: CW"));
Equal("順序：擊退 → 範圍攻擊", translate("Order: Knockback -> AOE"));
Equal("順序：範圍攻擊 → 擊退", translate("Order: AOE -> Knockback"));
Equal("踩分配給你的塔（左側）！", translate("Soak assigned tower (Left)!"));
Equal("踩分配給你的塔（右側）！", translate("Soak assigned tower (Right)!"));
Equal("負面效果順序：分散 → 分攤", translate("Debuff order: Spread -> Stack"));
Equal("負面效果順序：分攤 → 分散", translate("Debuff order: Stack -> Spread"));
Equal("Target !", translate("Target !"));
Equal("Dispel !", translate("Dispel !"));
Equal("My Target Rain!", translate("My Target Rain!"));
Equal("Cleanse Rain! (Doom", translate("Cleanse Rain! (Doom"));
Equal("Order: 1.0", translate("Order: 1.0"));
Equal("Order: ???", translate("Order: ???"));
Equal("Bait order: ", translate("Bait order: "));
Equal("Hit in 7s", translate("Hit in 7s"));
Equal("Hit in .0s", translate("Hit in .0s"));
Equal("Hit in 3.01s", translate("Hit in 3.01s"));
Equal("Dodge forward in 2.xs", translate("Dodge forward in 2.xs"));
Equal("Dodge backward in 2.8s XYZ", translate("Dodge backward in 2.8s XYZ"));
Equal("Partner: Rain in 2.1s", translate("Partner: Rain in 2.1s"));
Equal("Your order: 2, current order: -1", translate("Your order: 2, current order: -1"));
Equal("Tankbuster x", translate("Tankbuster x"));
Equal("Your order: {0}, current order: {1}", translate("Your order: {0}, current order: {1}"));
Equal("Wave Cannon conga spot #2 (E->W)", translate("Wave Cannon conga spot #2 (E->W)"));
Equal("Cleanse Rain\nMoon!", translate("Cleanse Rain\nMoon!"));
Equal("Group: {party}", translate("Group: {party}"));
Equal("Tankbuster x4.5", translate("Tankbuster x4.5"));
Console.WriteLine("Passed: 57 generated text, direction, actor, clock, and malformed/custom hint cases.");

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
Equal("0.1.0.12", Field("AssemblyVersion").ToString()!);
Equal("15", Field("DalamudApiLevel").ToString()!);
Equal("https://github.com/Xeagate/BossmodReborn/releases/download/0.1.0.12/latest.zip", Field("DownloadLinkInstall").ToString()!);
Equal(Field("DownloadLinkInstall").ToString()!, Field("DownloadLinkUpdate").ToString()!);
var repo = "https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json";
bool IsUpgrade(string installedId, string source, string installedVersion) =>
    installedId == (string)Field("InternalName") && source == repo &&
    Convert.ToInt32(Field("DalamudApiLevel")) == 15 && !Convert.ToBoolean(Field("IsTestingExclusive")) &&
    (Version)Field("AssemblyVersion") > Version.Parse(installedVersion);
if (!IsUpgrade("BossModReborn", repo, "0.1.0.11")
    || IsUpgrade("BossModReborn", repo, "0.1.0.12")
    || IsUpgrade("BossModReborn", repo, "7.5.8.15")
    || IsUpgrade("BossModReborn", "other-source", "0.1.0.9")
    || IsUpgrade("OtherPlugin", repo, "0.1.0.9"))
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


// Pinned IDs from the action definitions. The fake track exercises the same
// rendering entry point with no client sheets and without invoking player logic.
var trackAction = typeof(UIStrategyValue).GetMethod("TrackAction", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<StrategyConfig, ActionID>>();
void CheckTrack(string name, uint expected, params uint[] ids)
{
    var track = new StrategyConfigTrack(typeof(ClassPLDUtility.ShelOption), "Stable", name, 0, typeof(TrackRenderer));
    foreach (var id in ids)
        track.AssociatedActions.Add(new ActionID(ActionType.Spell, id));
    if (trackAction(track) != new ActionID(ActionType.Spell, expected))
        throw new InvalidOperationException($"Unexpected label ID for {name}");
    Equal(name + "（待核）", trackText(track));
    Equal("Stable", track.InternalName);
    Equal(name, track.DisplayName);
    track.AssociatedActions[^1] = default;
    Equal(name, trackText(track));
}
CheckTrack("Dia", 16532, 16532, 132, 121);
CheckTrack("Reawaken", 34626, 34626, 34627, 34628, 34629, 34630, 34631);
CheckTrack("Reawaken", 34626, 34626);
CheckTrack("Eukrasian Dosis", 24293, 24290, 24293, 24308, 24314, 37032);
CheckTrack("Phlegma", 24289, 24289, 24307, 24313);
CheckTrack("Toxikon", 24304, 24304, 24316);
CheckTrack("Gyoten", 7492, 7492);
CheckTrack("Yaten", 7493, 7493);
CheckTrack("Sheltron", 3542, 3542, 25746);
CheckTrack("Automaton Queen", 16501, 16501, 2864, 16502, 7415);
CheckTrack("Dragonfire Dive", 96, 96, 36953);
CheckTrack("Stardiver", 16480, 16480, 36956);
CheckTrack("Fan Dance", 16007, 16007, 16008);
CheckTrack("Holy Spirit", 7384, 7384);
CheckTrack("Atonement", 16460, 16460, 36918, 36919);
CheckTrack("Bloodfest", 16164, 16164, 16138);
CheckTrack("Unmend", 3624, 3624);
CheckTrack("Living Shadow", 16472, 16472);
CheckTrack("Disesteem", 36932, 36932);
CheckTrack("Edge of Shadow", 16470, 16467, 16470, 16466, 16469);
CheckTrack("Bloodspiller", 7392, 7392, 7391);
CheckTrack("Delirium", 7390, 3625, 7390);
CheckTrack("Salted Earth", 3639, 3639, 25755);
CheckTrack("Shadowbringer", 25757, 25757);
CheckTrack("Carve & Spit", 3643, 3643, 3641);
CheckTrack("Queen", 16501, 16501, 2864);
CheckTrack("Tech Step", 15998, 15998, 16193, 16194, 16195, 16196, 33215, 33216, 33217, 33218);
CheckTrack("Soul Slice", 24380, 24380, 24381);
CheckTrack("Forked Raiju", 25777, 25777);
CheckTrack("Riddle of Fire", 7395, 7395);
CheckTrack("Fire's Reply", 36950, 36950);
CheckTrack("Riddle of Wind", 25766, 25766);
CheckTrack("Wind's Reply", 36949, 36949);
CheckTrack("Perfect Balance", 69, 69);
CheckTrack("Six-Sided Star", 16476, 16476);
CheckTrack("Form Shift", 4262, 4262);
CheckTrack("Thunderclap", 25762, 25762);
CheckTrack("Chain Stratagem", 7436, 7436, 3587);
CheckTrack("Divination", 16552, 16552);
CheckTrack("Variant Ultimatum", 29730, 29730);
CheckTrack("Variant Eagle Eye Shot", 46942, 46942);
CheckTrack("Arms' Length", 7548, 7548);
CheckTrack("Head Graze", 7551, 7551);
CheckTrack("Second Wind", 7541, 7541);
CheckTrack("Feint", 7549, 7549);
CheckTrack("Addle", 7560, 7560);
Equal("選項：一般用法：爆發期間使用，或在增益即將被覆蓋時使用", Preview(displayTrack, "Standard usage: in burst, or to prevent overwriting buff"));
Equal("選項：爆發期間用掉兩層充能", Preview(displayTrack, "Use both charges in burst"));
Equal("選項：爆發期間使用一層充能", Preview(displayTrack, "Use one charge in burst"));
Equal("選項：只在近戰範圍外使用", Preview(displayTrack, "Only use when out of melee range"));
Equal("選項：目標數量改變時允許中斷連擊", Preview(displayTrack, "Allow breaking combo if number of targets changes"));
Equal("選項：預計受到傷害前約 3 秒使用", Preview(displayTrack, "Use ~3s before predicted damage"));
Equal("選項：預計受到傷害前 4 秒使用", Preview(displayTrack, "Use 4s before predicted damage"));
Equal("選項：為符合條件且沒有護盾的隊員施加護盾，確保護盾持續至規劃項目結束", Preview(displayTrack, "Apply shield to matching party members, if missing; ensure shield lasts until plan entry end"));
Equal("選項：在規劃項目結束前將指定目標的 HP 補滿", Preview(displayTrack, "Ensure specified targets are full HP by plan entry end"));
Equal("選項：Use 5s before predicted damage", Preview(displayTrack, "Use 5s before predicted damage"));
Equal("從沒有護盾的一側攻擊！", translate("Attack from unshielded side!"));
Equal("負責浮空塔的人站到雕像下！", translate("Stand under a statue if assigned for floating towers!"));
Equal("引導扇形攻擊！", translate("Bait the cone AOEs!"));
Equal("引導死刑！", translate("Bait tankbusters!"));
Equal("留在兩名坦克之間！", translate("Stay between tanks!"));
Equal("保持距離！", translate("Stay away!"));
Equal("離首領太遠！", translate("Too far from boss!"));
Equal("別慌！踩塔判定後 3.8 秒才開始判定範圍攻擊。", translate("Don't panic! AOEs start resolving 3.8s after towers."));
Equal("前往指定位置！", translate("Go to correct spot!"));
Equal("在近處或遠處引導！", translate("Bait close or far!"));
Equal("遠離橋面，分別前往不同島嶼！", translate("Stay away from bridges and go to different islands!"));
Equal("留在橋上！", translate("Stay on bridges!"));
Equal("打斷施放環形攻擊的敵人！", translate("Interrupt donut caster!"));
Equal("打斷施放十字攻擊的敵人！", translate("Interrupt cross caster!"));
Equal("靠近與你連線的牆！", translate("Stay close to tethered wall!"));
Equal("靠近與你連線的牆，必要時將仇恨交給另一名坦克！", translate("Stay close to tethered wall or pass aggro to co-tank if needed!"));
Equal("靠近搭檔！", translate("Stay close to partner!"));
Equal("遠離搭檔！", translate("Stay away from partner!"));
Equal("將地板圈引到場邊", translate("Bait puddle to edge"));
Equal("讓引導的攻擊穿過球體！", translate("Bait through orb!"));
Equal("將攻擊引離球體！", translate("Bait away from orb!"));
Equal("分成兩組，各自分攤", translate("Stack in light parties"));
Equal("離開蛇身盤繞的區域！", translate("Get out of the snake coil!"));
Equal("前往中央！", translate("Go to center!"));
Equal("前往對面的塔！", translate("Go to opposite tower!"));
Equal("分散並避開扇形攻擊！", translate("Spread and avoid cone!"));
Equal("分散並接下扇形攻擊！", translate("Spread and get hit by cone!"));
Equal("踩錯塔了！", translate("Wrong tower!"));
Equal("離開水面！", translate("Get out of water!"));
Equal("在水中集合分攤！", translate("Stack in the water!"));
Equal("在衝鋒路徑上集合分攤！", translate("Stack inside charge!"));
Equal("前往指定格子！", translate("Go to correct cell!"));
Equal("避開其他人引導的攻擊！", translate("GTFO from other bait!"));
Equal("將攻擊引離其他塔！", translate("Bait away from other towers!"));
Equal("分散到不同格子！", translate("Spread on different squares!"));
Equal("離開禁止進入的顏色區域！", translate("GTFO from forbidden color!"));
Equal("各自留在不同區段！", translate("Stay on different segments!"));
Equal("前往安全的一側！", translate("Go to safe side!"));
Equal("避開斜向範圍攻擊！", translate("GTFO from diagonal aoe!"));
Equal("避開火焰範圍攻擊！", translate("GTFO from fire aoe!"));
Equal("與另一名坦克分攤", translate("Stack with co-tank"));
Equal("前往場邊", translate("Go to edge"));
Equal("遠離引導黑洞的人！", translate("GTFO from black hole baiter!"));
Equal("全體攻擊 ×3", translate("Raidwide x3"));
Equal("分攤與擊退", translate("Stack and knockback"));
Equal("跳躍點名你，遠離隊伍！", translate("Jump on you: move away from the party!"));
Equal("全體攻擊後，八角形外的地板會致命", translate("Raidwide, then the floor outside the octagon is lethal"));
Equal("前往低溫象限！", translate("Go to a cold quadrant!"));
Equal("前往高溫象限！", translate("Go to a hot quadrant!"));
Equal("分散並接下扇形攻擊！（剩餘 2.3 秒）", translate("Spread and get hit by cone! 2.3s left"));
Equal("ABC: Go to center!", translate("ABC: Go to center!"));
Console.WriteLine("Passed: 46 action sequences, 9 planner choices, 49 encounter hints, fallback and timing cases.");

Equal("P1 Graven Image 1：攻略方式", label("P1 Graven Image 1 strategy"));
Equal("由西向東依序排列", label("Conga order is West to East"));
Equal("Kefka Bin（北美）", label("Kefka Bin (NA)"));
Equal("P1 Graven Image 3：攻略方式", label("P1 Graven Image 3 strategy"));
Equal("P2 Forsaken：攻略方式", label("P2 Forsaken strategy"));
Equal("P2 Trine：攻略方式", label("P2 Trine strategy"));
Equal("P3 Crystals：攻略方式", label("P3 Crystals strategy"));
Equal("順時針", label("Clockwise"));
Equal("逆時針", label("Counter-Clockwise"));
Equal("朝外", label("Outward"));
Equal("Kefka Bin（北美）：第 1 組左／第 2 組右", label("Kefka Bin (NA) - G1 Left / G2 Right"));
Equal("P4 Kefka Says：機制提示", label("P4 Kefka Says hints"));
Equal("P5 Maddening Orchestra：第二波引導優先順序（左 → 中 → 右）", label("P5 Maddening Orchestra Wave 2 bait priority (Left -> Mid -> Right)"));
Equal("P1 RevoltingRuinIII：一律以場地正北為基準？", label("P1 RevoltingRuinIII always around true north?"));
Equal("負責第一次引導 Hyperdrive 的坦克", label("Tank assigned to bait the first Hyperdrive"));
Equal("P1 Bound of Faith（小隊連線）：分組與補位優先順序（數字小者補位）", label("P1 Bound of Faith (light party tethers): group assignments & flex priority (lower number flexes)"));
Equal("P1 Explosions：補塔順序（數字小者往北）", label("P1 Explosions: tower fill priority (lower number goes north)"));
Equal("P2 Diamond Dust：坦補移往逆時針方向的斜角", label("P2 Diamond Dust: supports go to CCW intercardinal"));
Equal("P2 Light Rampant：排隊站位（數字小者靠西，假設順時針旋轉）", label("P2 Light Rampant: conga spots (lower numbers to the west, assume CW rotation)"));
Equal("P3 Apocalypse：第 1 組自北逆時針、第 2 組自東北順時針，衝突時數字小者補位", label("P3 Apocalypse: assignments (G1 CCW from N, G2 CW from NE, in case of conflict 'lower' number flexes)"));
Equal("P4 Darklit Dragonsong：優先度較低者站在較順時針側，最低優先度的坦補踩北塔", label("P4 Darklit Dragonsong: assignments (lower prio stays more clockwise, lowest prio support takes N tower)"));
Equal("P4 Crystallize Time：爪子站位分配（優先度較低者往西）", label("P4 Crystallize Time: assignments for claws (lower prio goes west)"));
Equal("P2 Mirror Mirror：第一次扇形分散站位（從首領望向藍鏡）", label("P2 Mirror Mirror: spread spots for first proteans (looking from boss toward blue mirror)"));
Equal("P3 Apocalypse：第 1 組第一次黑水方向（第 2 組相反）", label("P3 Apocalypse: dark water 1 direction for group 1 (group 2 is opposite)"));
Equal("P5 Polarizing Strikes：引導順序", label("P5 Polarizing Strikes: bait order"));
Equal("僅供 AI 使用的設定", label("AI-only settings"));
Equal("攻略設定", label("Strategy Settings"));
Equal("AI 設定", label("AI Settings"));
Equal("P4 Kefka Says hints - personal", label("P4 Kefka Says hints - personal"));
var choices = ui.GetMethod("DisplayChoices", BindingFlags.NonPublic | BindingFlags.Static)!
    .CreateDelegate<Func<string[], string[]>>();
void VerifyPair(string left, string right, string off, string on)
{
    string[] source = [left, right];
    var display = choices(source);
    Equal(off, display[0]);
    Equal(on, display[1]);
    Equal(left, source[0]);
    Equal(right, source[1]);
    string[] reversed = [right, left];
    if (!ReferenceEquals(reversed, choices(reversed)))
        throw new InvalidOperationException("Unexpected replacement of a differently ordered pair.");
}
VerifyPair("Supports CW, DD CCW", "Supports CCW, DD CW", "坦補順時針，輸出逆時針", "坦補逆時針，輸出順時針");
VerifyPair("CW", "CCW", "順時針", "逆時針");
VerifyPair("DD", "Supports", "輸出", "坦補");
VerifyPair("MT", "OT", "主坦（MT）", "副坦（OT）");
Equal("MT", choices(["MT", "OT", "other"])[0]);
Console.WriteLine("Passed: 28 DMU/FRU captions and tooltips, 4 ordered Boolean choices, unknown and custom cases.");

// M09S–M12S display-only hints; use the real production formatter delegate above.
Equal("離蝙蝠太遠了！", translate("Too far from bat!"));
Equal("再拉長一點連線！", translate("Stretch tether further!"));
Equal("火屬性負面效果", translate("Fire debuff"));
Equal("水屬性負面效果", translate("Water debuff"));
Equal("全隊集合分攤", translate("Party stack"));
Equal("分散扇形引導，留在環形攻擊內圈的安全區", translate("Spread cones, stay in donut"));
Equal("正方向安全", translate("Cardinals Safe"));
Equal("斜方向安全", translate("Intercardinals Safe"));
Equal("不要引導火屬性攻擊！", translate("Avoid baiting fire!"));
Equal("不要引導暗屬性攻擊！", translate("Avoid baiting dark!"));
Equal("接下正確的連線！", translate("Grab correct tether!"));
Equal("接下來：由西往東掃擊", translate("Next: Cleave West -> East"));
Equal("接下來：由東往西掃擊", translate("Next: Cleave East -> West"));
Equal("接下來：由西往東擊退", translate("Next: Knockback West -> East"));
Equal("接下來：由東往西擊退", translate("Next: Knockback East -> West"));
Equal("分配：火屬性", translate("Assignment: Fire"));
Equal("分配：暗屬性", translate("Assignment: Dark"));
Equal("踩首領的第 1 座塔", translate("Soak Boss Tower #1"));
Equal("踩首領的第 2 座塔", translate("Soak Boss Tower #2"));
Equal("踩首領的第 3 座塔", translate("Soak Boss Tower #3"));
Equal("踩首領的第 4 座塔", translate("Soak Boss Tower #4"));
Equal("踩鎖鏈的第 1 座塔", translate("Soak Chain Tower #1"));
Equal("踩鎖鏈的第 2 座塔", translate("Soak Chain Tower #2"));
Equal("踩鎖鏈的第 3 座塔", translate("Soak Chain Tower #3"));
Equal("踩鎖鏈的第 4 座塔", translate("Soak Chain Tower #4"));
Equal("小怪朝北，坦補", translate("Add facing North, Support"));
Equal("小怪朝北，輸出", translate("Add facing North, DPS"));
Equal("小怪朝東，坦補", translate("Add facing East, Support"));
Equal("小怪朝東，輸出", translate("Add facing East, DPS"));
Equal("小怪朝南，坦補", translate("Add facing South, Support"));
Equal("小怪朝南，輸出", translate("Add facing South, DPS"));
Equal("小怪朝西，坦補", translate("Add facing West, Support"));
Equal("小怪朝西，輸出", translate("Add facing West, DPS"));
Equal("全隊集合分攤（剩餘 02,5 秒）", translate("Party stack 02,5s left"));
Equal("分成兩組，各自分攤", translate("Stack in light parties"));
Equal("Soak Boss Tower #5", translate("Soak Boss Tower #5"));
Equal("Add facing ?, Support", translate("Add facing ?, Support"));
Equal("Assignment: Other", translate("Assignment: Other"));
Equal("清除 既有中文", translate("清除 既有中文"));
Console.WriteLine("Passed: 33 exact Savage hints and 6 countdown, fallback, and compatibility checks.");

// Classic encounter browser uses this display lookup for maturity descriptions.
Equal("僅供開發使用的測試模組。", label("Dummy modules, dev work only."));
Equal("仍在開發，功能可能不完整或有嚴重錯誤。", label("Work in progress; might be incomplete or have severe bugs."));
Equal("未經插件作者驗證的第三方模組，可能正常運作，也可能與其他模組的行為不一致。", label("Third-party contributed module that wasn't verified by the plugin author; might be working fine, might have any sorts of inconsistencies with other modules - YMMV."));
Equal("由插件作者開發，或經完整驗證的第三方模組。", label("First-party module created by the plugin author, or a third-party contributed module that was thoroughly verified."));
Equal("已驗證可配合 AI 正常運作的模組。", label("Module that has been verified to work well with AI enabled."));
Console.WriteLine("Passed: 5 classic encounter maturity descriptions via the production display lookup.");

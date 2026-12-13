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
Equal("0.1.0.7", Field("AssemblyVersion").ToString()!);
Equal("15", Field("DalamudApiLevel").ToString()!);
Equal("https://github.com/Xeagate/BossmodReborn/releases/download/0.1.0.7/latest.zip", Field("DownloadLinkInstall").ToString()!);
Equal(Field("DownloadLinkInstall").ToString()!, Field("DownloadLinkUpdate").ToString()!);
var repo = "https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json";
bool IsUpgrade(string installedId, string source, string installedVersion) =>
    installedId == (string)Field("InternalName") && source == repo &&
    Convert.ToInt32(Field("DalamudApiLevel")) == 15 && !Convert.ToBoolean(Field("IsTestingExclusive")) &&
    (Version)Field("AssemblyVersion") > Version.Parse(installedVersion);
if (!IsUpgrade("BossModReborn", repo, "0.1.0.6")
    || IsUpgrade("BossModReborn", repo, "0.1.0.7")
    || IsUpgrade("BossModReborn", repo, "7.5.8.15")
    || IsUpgrade("BossModReborn", "other-source", "0.1.0.6")
    || IsUpgrade("OtherPlugin", repo, "0.1.0.6"))
    throw new InvalidOperationException("Bad source, API or version filtering.");
Console.WriteLine("Passed: Dalamud RemotePluginManifest and 5 update eligibility simulations.");

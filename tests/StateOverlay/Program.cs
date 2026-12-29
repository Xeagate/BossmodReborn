global using System.Text;
using System.Text.Json;
using System.Globalization;
using BossMod;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var a = new StateMachine.State { ID=1, Name="Boss appears", Duration=29.4f };
var b = new StateMachine.State { ID=2, Name="Stack", Duration=2 };
var c = new StateMachine.State { ID=3, Name="Tankbuster hit 1", Duration=1, EndHint=StateMachine.StateHint.GroupWithNext };
var d = new StateMachine.State { ID=4, Name="Tankbuster hint 3", Duration=1 };
var e = new StateMachine.State { ID=5, Name="Exaflares 1", Duration=1 };
a.NextStates=[b]; b.NextStates=[c]; c.NextStates=[d]; d.NextStates=[e];
var m = new StateMachine([new(a,"P5")]); var t = DateTime.UnixEpoch; m.Start(t);
void Draw(string now, string then) { UIText.Lines.Clear(); m.Draw(); if (!UIText.Lines.SequenceEqual(new[]{now,then})) throw new Exception(string.Join(" | ",UIText.Lines)); }
Draw("Cur: Boss appears in 29.4s","Then: Stack ---> Tankbuster hit 1 + Tankbuster hint 3 ---> Exaflares 1");
Loc.Chinese(); Draw("目前：王出現（29.4 秒後）","接續：分攤 ---> 坦克重擊第 1 下 + 坦克重擊第 3 下 ---> 地火 1");
m.Update(t.AddSeconds(1)); Draw("目前：王出現（28.4 秒後）","接續：分攤 ---> 坦克重擊第 1 下 + 坦克重擊第 3 下 ---> 地火 1");
if (a.Name!="Boss appears" || m.BuildStateChain(b," ---> ")!="Stack ---> Tankbuster hit 1 + Tankbuster hint 3 ---> Exaflares 1") throw new Exception("raw name changed");
Loc.English(); Draw("Cur: Boss appears in 28.4s","Then: Stack ---> Tankbuster hit 1 + Tankbuster hint 3 ---> Exaflares 1");
m.Reset(); Draw("Cur: Inactive",""); Loc.Chinese(); Draw("目前：未開始","");
Console.WriteLine("PASS: live language refresh, active timer, future grouped mechanics, unchanged raw state, inactive fallback.");
namespace BossMod { public class Service { public static void Log(string s) {} } public class BossModule { public static object WindowConfig=new(); } public class UIText { public static List<string> Lines=[]; public static void DrawHint(string s, object x)=>Lines.Add(s); } public class Loc { public static int Version; static Dictionary<string,string>? table; public static string StateT(string s)=>table?.GetValueOrDefault(s)??s; public static string StateF(string s, params object?[] args)=>string.Format(CultureInfo.CurrentCulture,StateT(s),args); public static void Chinese(){table=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"StateOverlay.zh-Hant.json"))); Version++;} public static void English(){table=null;Version++;} } }

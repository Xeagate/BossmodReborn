from pathlib import Path
import json,re
root=Path(__file__).resolve().parents[2]
def src(p):return (root/p).read_text(encoding="utf-8-sig")
table=json.loads(src("Localization/SupportedDuties.zh-Hant.json"))
expected={"BNpcName":952,"CharaCardPlayStyle":3,"ContentFinderCondition":414,"ContentType":10,"DynamicEvent":43,"ExVersion":6,"Fate":62,"GoldSaucerTextData":1,"Quest":90,"QuestGenre":90}
assert {k:len(v) for k,v in table.items()}==expected
assert sum(expected.values())==1671
for sheet,rows in table.items():
    assert all(k.isdigit() and re.search(r"[\u3400-\u9fff]",v) and 0<len(v)<=160 and "\n" not in v and "\r" not in v and "<" not in v for k,v in rows.items()),sheet
assert table["ContentFinderCondition"]["539"]=="絕 究極武器破壞作戰"
assert "1094" not in table["ContentFinderCondition"]
assert "13351" not in table["BNpcName"]
assert table["BNpcName"]["11298"]=="沙利亞克"
official=src("BossMod/Localization/OfficialTraditionalDisplayNames.cs")
assert "GetExcelSheet<T>(Language.ChineseTraditional)" in official
assert "sheet?.Language == Language.ChineseTraditional" in official
assert "OfflineTraditionalDutyNames.Lookup(nameof(ContentFinderCondition), id)" in official
assert "QuestGenre" in official
assert "OfflineTraditionalDutyNames.CollectGlyphText()" in official
assert "return official!" in official
assert "MarkOriginal(Loc.T(fallback))" in official
assert "Language.English" in src("BossMod/Plugin/Service.cs")
viewer=src("BossMod/UI/Settings/ModuleViewer.cs")
assert "DisplayName = Loc.Current == UILanguage.ChineseTraditional" in viewer
assert 'SearchName = $"{originalName} [{info.ModuleType.Name}]"' in viewer
assert 'EnableID = $"##enable-module-{info.PrimaryActorOID:X8}"' in viewer
assert 'ConfigID = $"{typeName}_cfg"' in viewer
assert "OfficialTraditionalDisplayNames.QuestGenre" in viewer
fights=src("BossMod/UI/Settings/SupportedFights.cs")
assert "group.Info.SearchName.Contains" in fights and "mod.SearchName.Contains" in fights and "mod.DisplayName.Contains" in fights
home=src("BossMod/UI/Settings/HomePage.cs")
assert "Enumerable" not in src("BossMod/Localization/OfflineTraditionalDutyNames.cs")
assert "M3CardStyle.Elevated" in home and "M3TextStyle.Heading" in home and "M3TextStyle.Body" in home
assert "_navigate(feature.Page)" in home and "feature.Points[i]" in home
print("PASS: 1,671 pinned Taiwan-client ID/name pairs; missing names explicitly marked; original/Chinese search, stable IDs and homepage routes preserved.")

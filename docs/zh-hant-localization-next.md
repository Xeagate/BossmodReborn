# 繁中獨立版：副本名稱、主題、設定及中文字型下一候選（未發布）
基線為正式 7.5.8.36 原始碼樹 3cb1c605fd21b3c80ce1925118b56b8e0154a54f。正式發布與其下載索引不變；另行測試候選。

## 副本、首領、職能分類
- 原因：ModuleViewer 先前呼叫 Service.LuminaSheet/LuminaRow，該服務固定使用英語遊戲資料；副本設定視窗標題也直接使用類型名稱 + config。不能直接更改全域英文資料服務，因其他邏輯有既有資料相依。
- 新增 OfficialTraditionalDisplayNames 顯示專用查詢，以已核對的原始 row ID 讀取 Language.ChineseTraditional，且資料表回傳 Language.ChineseTraditional 才採用。支援 ContentFinderCondition、BNpcName、Quest、Fate、DynamicEvent、GoldSaucerTextData、ExVersion、ContentType、CharaCardPlayStyle。舊英文資料列、group ID/sort、技能／機制、配置欄位及持久化鍵不變。英文搜尋文字仍保留於隱藏搜尋欄位，群組名稱隨語言版本重新快取。
- 原版 .13 已有六個繁中戰報索引副本備援，依 docs/zh-tw-name-provenance.md 的 CFC GroupID 證據：280、539、694、788、908、1006；來源 https://ranking.xivtc.com/#enc=ultimate_bahamut 。只在官方繁中資料表缺失時顯示，不是官方資料表證據。無可信配對者保留原文，不發明官方名稱。
- 六個區域設定名稱從原模組 ZoneModuleInfo 已確認 CFC ID：Anemos 283、Pagos 581、Pyros 598、Hydatos 639、Bozja 735、Zadnor 778。只有官方繁中資料列真的可讀時才替換顯示。其他專名（例如 Garuda/Ifrit/Titan）沒有已驗證該畫面對應資料列，不冒充官方譯名。
- 副本設定標題改為繁中「副本設定：{0}」加已核對的首領顯示名稱；原 ImGui ID 在 ### 後保留 ModuleType.Name config。套用副本列表、規劃器和隊伍視窗可見名稱，非 UI 的原版 BNpcName helper 保留。
- 404 項字面 metadata 候選中 3 項是 M09S 已註解設定，不是可見控制項；排除後 401 項可用 metadata 鍵全部存在。機制文字仍有專名與策略識別，未把翻譯當成機制修改。

## 主題與外觀
- 精確 RebornMaterial 7.5.8.28 原始碼 df5c52e2de3f6053cf01830c64d556ee12a10bd8 顯示標準主題色 7 款：Ocean/Teal/Forest/Amber/Violet/Crimson/Graphite，以及預設 Teal 與自訂色提示之前未套用語系。加入對應繁中詞彙；以 RebornMaterial 本插件 Tooltip Handler 翻譯可見提示，維持原字串鍵與 RGBA 色值、按鈕狀態不變。
- 89 個與英文完全相同的舊 locale 值：7 個描述性混合標籤補繁中（保留格式欄位及策略代碼），67 個新增 locale 鍵覆蓋主題色／自訂色／設定／群組分類。新總計 1684 鍵、1602 翻譯、82 舊保留，其中 6 個區域專名接上述官方資料列動態顯示，3 個首領專名等待可信資料列；其餘是方向、角色代碼、實體鍵帽、策略作者／團隊／網站／縮寫、格式範本或模組名稱。未將無可信來源的專名宣稱為官方譯名。額外英文值仍作其他語言 fallback。

## 固定中文字型開啟行為
- 精確 RebornMaterial 套件原始碼 M3Fonts.Resolve：建立指定像素鍵的非同步字型 handle，未載入前回傳最近可用字型（另一尺寸）或當前 ImGui 字型；handle 轉為可用後文字尺寸與測量突然變化。M3Fonts.SetExtraGlyphs 在集合改變時清掉快取。來源 https://github.com/LTS-FFXIV/RebornMaterial/blob/df5c52e2de3f6053cf01830c64d556ee12a10bd8/RebornMaterial/M3Fonts.cs 。
- 插件自身 UI 先建立字型所需繁中語系字連同已確認的動態顯示名字，啟動／語系變更時一次預載。每次字型世代先預暖本插件的 Body 與 11 個 M3 typography 像素尺寸（未超過庫原本 12 個 game-font 快取容量），比對實際像素與「繁」「體」「設」三字 glyph；連續兩幀完全符合才顯示 M3 設定視窗。保留使用者選擇文字比例及 Dalamud DPI；拉動文字比例時不在每個滑桿 tick 重建，放開才提交；指定 DPI、語言或本插件 default-font 更新才重新暖機。五秒未完成時保留可開啟設定的既有 fallback 並記錄警告，避免永久卡死；此例外可能仍有尺寸切換，需實機驗證。沒有變更全域 ImGui 樣式／字型設定／遊戲字型／其他插件；不影響原生戰鬥、提示判斷或雷達資料路徑。
- 僅離線政策測試與編譯可驗；台版實際官方資料表覆蓋數、啟動時的字型 handle 時間與視窗視覺穩定性仍需本機實測。

## 兩版同裝限制
- API15 公開 IExposedPlugin 只有 IsLoaded，沒有可靠 IsEnabled、Loading 或啟動前攔截；IDalamudPluginInterface.InstalledPlugins 及 ActivePluginsChanged 的公開事件種類為 Loaded、Unloaded、Update、AutoUpdate（均非載入前通知）。可查 https://github.com/goatcorp/Dalamud/blob/master/Dalamud/Plugin/PluginListInvalidationKind.cs 及 IDalamudPluginInterface.cs。停用的原版與已啟用但尚未初始化的原版在異步啟動時無法可靠區別，僅看 IsLoaded 會引入同時啟動 native hook 的時窗。因此保留正式版拒絕同裝的安全規則，不用反射讀私人啟用狀態、不改原版設定或自動關閉原版，也未承諾同裝只啟用一套已可用。可保留兩條來源，先卸載目前版（保留設定備份）再換另一版。

- 候選版本建議 7.5.8.3601（上游 7.5.8.36，加本地修訂 01）；下個上游 7.5.8.37 映射 7.5.8.3700，避免與實際官方版本混淆。公開版仍為 7.5.8.36。自訂副本 GUI 3 處也補上即時 Loc.T，保留排序值與策略專名；新增四個翻譯。預設字型事件於同一準備期間不重設 5 秒期限。

- 顯示品牌統一 Xaiver BossMod，描述註明 BossMod Reborn 繁體中文獨立版，內部識別、IPC、原作者 BSD 3-Clause、配置路徑完全不變。字型準備例外時允許原有 fallback 畫面，不會封鎖設定。

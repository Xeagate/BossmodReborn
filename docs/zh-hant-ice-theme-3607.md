# 7.5.8.3607 冰晶銀紫・特別版與 Xaiver B.M.R 圖示

上游 7.5.8.36；3606 長英文圖示候選未正式發布。本版採用文文認可的 Xaiver B.M.R 短字標圖示，PNG8 256×256 SHA256 `b8d9361163b52ddc92d8e53101815fb727b3000ea4907742b9c88b7a95fac5cf`、Git blob `7221f3867ec90053afcf45aab5ac7fe86bff74d2`。插件顯示名稱仍為 Xaiver BossMod Reborn 小夜版，版本化 icon URL 為 https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/packages/7.5.8.3607/icon.png，正式發布才與 feed 同時可見。

## 和既有主題不同，且不覆蓋選擇

新增預設 Material 色票「冰晶銀紫・特別版」與醒目的套用按鈕；只有選中它才出現淺色版開關。深色預設，淺色偏好獨立保留。回到舊主題或選自訂色，原主題仍採原先深色；不改既有色票、字級/間距/透明度、設定路徑、遊戲／其他插件的字型或全域樣式。M3 實際 seed #87BCE8，深色 Primary #92CEFF、Tertiary #D2BAF1、銀白 OnSurface #DFE3E7；淺色 Surface #F6FAFE、Primary #00639D、Tertiary #685383，具可讀性而非將所有文字染成紫色。此為原 RebornMaterial 7.5.8.28 的 seeded Material 配色，未修改第三方函式庫。

實際 RebornMaterial DLL 的純色彩函式測試：預設及七種既有色票＋特別版（九種），深淺各一、對比度 0%、10%、100%，八個內文/標題/按鈕等角色對比，共 432 項。所有比值至少 4.70:1；特別版深色最低 6.98:1，淺色 4.96:1。測試為不透明角色，非任意自訂色及透明遊戲背景。

## 預設與安全接續

新設定及舊版「未儲存 AccentColor」的未自訂設定由新 field default 繼承冰晶銀紫深色。原 Native ConfigRoot 讀取 Values.AccentColor 會將該欄標記為 Stored，連明確選回舊預設的值也會保存；顯式舊青藍、任何自訂色都不被覆寫。既有舊青藍色票保留，名稱改為「經典青藍」，新冰晶銀紫最前且標為預設。用戶後續選其他色經原 DetectChanges/Serialize 保存，重新開啟不會再被重設。沒有每次啟動的重複遷移程式、沒有寫入用戶設定檔的外部操作。CI 另以實際 BMR ConfigRoot 六組合成 JSON 進行新預設、舊未設定、舊明確設定、自訂色、淺色偏好及變更後保存再讀入驗證。

## 字體與窄窗檢查

沿用 3603 的本插件繁中專用比例 12/11；小標 11→12 logical px、標題 19→約 21px，正文跟隨玩家自訂字體與 DPI，按鈕原 M3 FitText 自適應文字高度，首頁卡片保留完整說明。配色選擇不修改字體、也不進字型準備重置條件。Noto Sans CJK TC 代用字型實測：12/17/21 px 的「繁體中文設定」墨框寬為72/102/126，高為14/17/21；「支援的副本」在三種尺寸寬60/85/105px。長品牌字串 21px 寬約297.5px，窄窗採既有實際 ImGui 測寬、換行及分列邏輯，按鈕文字及內文不透明。離線示意比較特別版深色寬窗、淺色窄窗和原青藍窄窗；並非玩家實機畫面，實際 Dalamud 字形與背景仍待驗證。

不改副本邏輯、IPC、獨立識別、設定保護、原作者 BSD 3-Clause 授權。後續 upstream 更新需重新對照基線並驗證。

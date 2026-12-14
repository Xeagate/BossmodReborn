# BossMod Reborn 繁中預覽 0.1.0.11

這是 Xeagate 的 Windows／Dalamud API 15 預覽版，不是上游正式版。


- 補譯絕妖星與絕伊甸的 90 個設定文字對照，涵蓋站位、擊退、補塔、引導及分攤等說明。沒有官方繁中名稱依據的機制保留原文。
- 在傳統及新版介面補譯 4 組職責／方向選單，保留原選項順序、自訂文字與底層值。
- 保留既有副本提示、規劃器、技能名稱查詢及移動接管介面；不改戰鬥、移動、技能判定或設定格式。
- 通過 Windows／API 15 離線建置、文字與選單測試，以及封包檢查。尚未進遊戲驗證字型、排版與副本顯示；其餘部分副本、分組表格和專名仍有原文。

## 衛月安裝或更新

已從此來源安裝 0.1.0.10 或更早預覽版：在 `/xlplugins` 重新整理，確認來源為 Xeagate，再更新「BossMod Reborn（繁中預覽）」。訂閱資料有快取，可能需等幾分鐘再重新整理。

`https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json`

第一次使用：在 `/xlsettings` → 實驗性功能 → 自訂插件庫，加入上述網址並儲存，再由 `/xlplugins` 安裝。與原版、開發 DLL 同為 `BossModReborn`，**不可同時載入**。其他來源不會自動換裝或降版；切換前請先備份設定，停用並移除原版（保留設定）或移除手動開發路徑。還原時先停用並移除預覽版，再裝回原來源並視需要從備份復原。

[原始專案](https://github.com/FFXIV-CombatReborn/BossmodReborn)；包內保留原授權聲明。

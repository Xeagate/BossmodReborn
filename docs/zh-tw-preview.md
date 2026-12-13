# BossMod Reborn 繁中預覽 0.1.0.6

這是 Xeagate 的 Windows／Dalamud API 15 預覽版，不是上游正式版。

- 改善「支援的副本」讀取繁中名稱時的容錯。開啟副本清單不再先載入技能名稱表。遇到選用的繁中資料表、名稱或相關行資料無法讀取時，會用已核對的戰報索引或原名顯示。
- 未改副本判定、技能或移動行為。部分文字仍為原文。**雖通過離線測試，但尚未在遊戲內確認原本的空值錯誤是否已排除。** 更新後請重開「支援的副本」。若仍出錯，請僅提供衛月日誌中 `[RebornUI] Exception while drawing page fights` 與接下來數行 BossMod 堆疊；帳號與路徑可遮蔽。

## 衛月安裝或更新

已從以下來源安裝 0.1.0.5：在 `/xlplugins` 重新整理，選擇「BossMod Reborn（繁中預覽）」更新。發行後訂閱資料可能需稍等重新整理。

`https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json`

第一次使用：在 `/xlsettings` → 實驗性功能 → 自訂插件庫，加入上述網址並儲存，再由 `/xlplugins` 確認來源為 Xeagate 後安裝。與原版、開發 DLL 同為 `BossModReborn`，**不可同時載入**。其他來源不會自動換裝或降版；切換前先備份設定，停用並移除原版（不要刪設定）或移除手動開發路徑。還原時先停用並移除預覽版，再裝回原來源並視需要從備份復原。

[原始專案](https://github.com/FFXIV-CombatReborn/BossmodReborn)；本發行包附原授權聲明。

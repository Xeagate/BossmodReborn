# BossMod Reborn 繁中預覽 0.1.0.7

這是 Xeagate 的 Windows／Dalamud API 15 預覽版，不是上游正式版。

- 保留 0.1.0.6 的「支援的副本」繁中名稱備援。
- 新增供相容 Xaiver 使用的完整移動接管介面，不會自行啟用。只在原生 AI 閒置、符合交戰與安全條件，且取得本次專屬權杖時允許接管。只導航、不施放技能或衝刺，不修改原本的移動、跟隨或技能設定。
- 這個版本只是提供接管介面；須等相容 Xaiver 正式版另行更新才能從 Xaiver 使用。已完成離線測試與建置，尚未進遊戲驗證。

## 衛月安裝或更新

已從此來源安裝 0.1.0.6：在 `/xlplugins` 重新整理，確認來源為 Xeagate，再更新「BossMod Reborn（繁中預覽）」。訂閱資料有快取，可能需等幾分鐘再重新整理。

`https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json`

第一次使用：在 `/xlsettings` → 實驗性功能 → 自訂插件庫，加入上述網址並儲存，再由 `/xlplugins` 安裝。與原版、開發 DLL 同為 `BossModReborn`，**不可同時載入**。其他來源不會自動換裝或降版；切換前請先備份設定，停用並移除原版（保留設定）或移除手動開發路徑。還原時先停用並移除預覽版，再裝回原來源並視需要從備份復原。

[原始專案](https://github.com/FFXIV-CombatReborn/BossmodReborn)；包內保留原授權聲明。

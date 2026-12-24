# 7.5.8.36 繁中獨立識別跟版候選
- 官方最新正式版：7.5.8.36，2026-12-23 15:17:40 UTC，來源 https://github.com/FFXIV-CombatReborn/BossmodReborn/releases/tag/7.5.8.36 ，精確提交 `eeefd107636588a7d0918438088d45a226c3495d`；官方修正模組與原生 hook、Crowdin 語系更新（PR #1439、#1440）。
- 基於獨立識別 .35 候選 `adf9ea2f655dc69a3e319c39bcb00c41bb8dd8d0`，直接合併官方 .36 提交；保留官方 217 檔案變動，不在舊候選只改版本號。衝突兩檔：`Plugin.cs` 保留獨立版的啟動衝突檢查、命名空間、遷移與唯一釋放，並採用 .36 的 nullable-safe 和 framework-thread 資源釋放；`zh-Hant.json` 按新版英文鍵集保留既有譯文、補上三個更名鍵。
- 新版共 1,617 個語系鍵，1,528 個已翻繁中，89 項保留原有專名／縮寫／策略代碼，與上游英文鍵集一致。新版增修：進入副本時自動分配角色與晚到隊員、其偏好說明、障礙地圖正確路徑。
- 沿用 `XaiverBossModReborn` 的獨立組件／manifest、命名空間 IPC、資料夾、設定檔及命令，不新增原版 `BossMod.*` IPC 別名。遷移與不共存原則參照 [獨立識別候選文件](independent-zh-hant-id.md)。
- 正式發布需等實機及 Xaiver 新前綴相容確認；需要替換舊繁中來源的同名 feed 項目，而不是在兩個舊同名項目旁增加第三筆。原版 feed 不動。本次不發布、不操作現用遊戲。

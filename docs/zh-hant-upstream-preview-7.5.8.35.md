# 7.5.8.35 繁中／Xaiver 相容性候選版

- 上游：7.5.8.35 (12c1739e3c33bd25f737bfb4966cb24b09154a8e)；上一候選版：958ebac7492a6f7f0a4e2fd367abbbc1f76138d2。
- 保留既有六項 Xaiver 租約與安全 IPC，沿用上游配置新增的正式/暫時設定介面。
- 舊 Configuration IPC 僅對既有 AIConfig 布林讀取保留 True/False 大小寫及舊別名；新 Config.Get 原樣保留。Xaiver 的 FollowSlot 整數、MovementMode/DesiredPositional 列舉、MoveDelay 數值讀取不必轉換；MinDistance、MaxDistanceToTarget 不仿造舊值。
- 舊 ForbidActions 字段的 false 不視為允許施放；除非有有效的現代明確設定，匯入舊格式採預設不允許。ManualTarget 與 DisableObstacleMaps 舊欄位僅在缺少有效現代設定時移轉。保持各角色距離與不相關欄位。
- 離線測試：181 項實際 C# 檢查，包含舊格式遷移、原始備份位元組、原子寫入及合成標準 JSON 重新讀取、降版復原；23 項移動原始碼稽核及配置稽核。這不代表已驗證完整原生 ConfigRoot、客戶端載入、實戰技能或 IPC 長期租約互動。
- 繁中 1,617 個對應鍵，1,528 個翻譯、89 個保留術語及代碼，與上游鍵集相同。
- 不覆蓋正式 .13、未讀取或修改現用設定、未發布。

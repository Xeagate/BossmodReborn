# 候選對照：BMR upstream 7.5.8.34 + Xaiver 7f31fdc
本分支在 ed730bd 六個 IPC 候選基礎，修復舊 Xaiver config IPC 欄位別名，不修改遊戲、自動移動邏輯、JSON schema 或公開 feed。

- `AIConfig.ForbidActions` ←→ `AllowActions`（反向）；`ManualTarget` ←→ `ManualTarget2`（同向）；`DisableObstacleMaps` ←→ `UseObstacleMaps`（反向）。精確名稱限定，讀、寫及暫存寫統一走原生 ConsoleCommand／SetTransient，讀取鍵獨立轉換，錯誤原樣返回。

- 舊全局距離 MinDistance/MaxDistanceToTarget 無法無損對應新版 per-role DistanceThresholds，明確拒絕讀寫舊欄位；原生分職責設定保持不變。Xaiver 舊面板需適配方可編輯。未覆寫新語系、內部值或 persisted config 轉換。

- ABI 核對：Xaiver 7f31fdc fullVersion=1，三個 Guid ownership 呼叫與 BMR 一致；heartbeat 250ms，相對 TTL 1500ms；Stop -1/exception 保留 token 後續清除，0/1 才放棄；provider 卸載移除 native lease。BMR 理由 1–5 對應 consumer 診斷，0 是無已確認 veto，非安全許可。Xaiver 在 Framework.Update 中更新 Full 路徑，先檢查原生狀態/aoe 再讀 action veto。

- 已知還需 Xaiver 消費端修補清理回報：StopOwnedMovement 必須等全部暫存欄位還原。配置檔轉換需另在本機備份比較：上游 V13 遷移 ForbidActions2，但舊 .13 實際為 ForbidActions；不應因此自動開啟動作。ManualTarget 舊預設與新版不同，需由使用者確認。

- 未實機，沒有證明遊戲內時序、實際 IPC 註冊、失敗復原畫面、per-role UI 或整套配對使用效果。此候選只供 Windows/API15 離線驗證，不得合併或發佈。

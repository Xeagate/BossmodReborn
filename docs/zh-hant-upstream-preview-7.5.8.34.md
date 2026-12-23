# 7.5.8.34 繁中資料候選（未發行）

上游固定 tag：7.5.8.34 / 2b65158d18c15c8f6f6ebc3009ed14f73a8cc824。來源英語清單有 1,599 個鍵；保留 467 筆舊有精確對照，另補譯 1,049 筆可辨識文字，合計 1,516 個譯值。其餘 83 個原值刻意保留，包括操作鍵、職責代碼、策略專名及未經確認的官方專有名詞。未改動鍵、格式參數及任何戰鬥、移動、配置或發行邏輯。這是語系資料覆蓋率，不等於所有遊戲畫面都已驗收。

仍需遊戲實機確認文字、字型、版面與官方技能/地名。公開繁中 .13 / Xaiver 配對版不變。新上游缺少六個自訂 IPC；其原本位置/新版對應為：

- Hints.ShouldHoldExternalActionForGaze、Hints.GetExternalActionBlockReason：舊 Framework/IPCProvider.cs，現拆分到 Integrations/IPCProvider.Hints.cs。ActionManagerEx 移至 Game/ActionManagerEx.cs；Plugin/Plugin.cs 建構 IPCProvider 時不再傳入 ActionManagerEx。SmartRotationTweak 已移至 Automation/Actions/Tweaks，並去除舊 NormalMovement.Instance 的朝向判定；若移植須沿新版判定來源做唯讀查詢；PreventForbiddenTargets2 與 ApplicationDelay(ActionID) 也已變更，不可照貼舊程式。
- AI.ExternalMovement.Version／TryStart／Refresh／Stop：新 Integrations/IPCProvider.Movement.cs 與 Automation/Movement/AIManager.cs。新版 MovementModeOverride / EffectiveMovementMode、Preset / AIPresetModules 及 AutomovementHost 生命週期均不等於舊版。在安全性測試確認前，不可暴露可成功認領的偽相容端點。需保留 GUID 所有權、框架執行緒、逾時、角色/區域/預設變動回收、手動覆寫、非戰鬥/死亡/PvP 等既有守衛，以及不修改持久化設定或接管非自身導航的條件；獨立回歸後才可考慮配對發布。此次未移植任何這些端點。

僅供 Windows/API15 離線驗證，請勿合併或上架。

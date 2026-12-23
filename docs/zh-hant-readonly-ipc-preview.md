# 7.5.8.34 Xaiver 唯讀 IPC 候選（不發布）
延續繁中資料候選 e7b61231，新增兩個 .13 既有 ABI 名稱：Hints.ShouldHoldExternalActionForGaze 與 Hints.GetExternalActionBlockReason。
- 機制判定讀取新版 SmartRotationTweak 的原生布林與 activation deadline、ActionManagerEx 的原生 hints、已調整 ActionID 的施法時間、PreventForbiddenTargets2 及既有 AllowExecute 判斷；不變更原有 GetSafeRotation 或 FinishActionGather，不寫設定、送招、佇列、朝向、移動。
- 僅在 framework update thread 且 caller 傳入相同存活本機角色時查詢。無效 caller、未確定 action 不走 native 施法時間查詢。無法確認目標或地面座標時不猜測。既有 ABI 0 為無已確認 veto，不代表許可送招；1–5 順序保留。以此約束對外查詢，避免以不明資料偽造限制。
- 測試覆蓋純函式角色限制、gaze 布林 gate、veto 優先序與邊界，精確 Windows/API15 套件檢查確認兩個 IPC 名稱存在、四個 movement lease 名稱不存在。
- 此候選尚未進遊戲，不可合併或更新 feed。四個 movement lease IPC 仍待獨立移植，不能用原生 override 偽裝所有權租約。

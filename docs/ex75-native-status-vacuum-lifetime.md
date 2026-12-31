# EX75 恩歐殲殛戰：原生生命週期獨立修補候選

基底：正式 Xaiver B.M.R 7.5.8.3907，af011359be53b70e4a74fe06a70fbe86e03685df / 5fd619b7b967f36b8e92bafbb9369197f599748b。參考 [AEAssist #411 對應公開提交](https://github.com/AEAssistDev/AEAssist/commit/831d66f6beb0bb323f99627ae0a66e2009560293)，僅作問題定位，沒有引用私人 replay、複製 AE 求解器、策略、距離或計時常數。

## 2941：原生狀態
正式版 `GazeOfTheVoidSoaks` 原本 OnStatusGain 依 party slot 快取 ExpireAt，失去狀態不清理。原生 [ActorState.OpStatus](https://github.com/Xeagate/BossmodReborn/blob/af011359be53b70e4a74fe06a70fbe86e03685df/BossMod/World/ActorState.cs#L810-L847) 在原 slot 寫入之前派送 loss，在寫入之後派送 gain/refresh；[BossModule](https://github.com/Xeagate/BossmodReborn/blob/af011359be53b70e4a74fe06a70fbe86e03685df/BossMod/Encounters/BossModule.cs#L993-L1015) 傳入原生 status by-ref。因此不用回呼手動清掉整個 slot，直接在 AddHints/AddAIHints/DrawArenaForeground 的現有判斷讀取實際 Actor.Statuses 陣列，掃描全部 2941，保留已知 ExpireAt>CurrentTime；存在但不明 ExpireAt 時不放行。只有實際 native table 已移除所有仍有效 2941（或已知時限已過）才恢復；不猜測預先解除時間。IsVulnerable(slot) 使用當前 Raid[slot] 實際 Actor；CanSoak 使用當前 actor。不同來源、重疊、刷新、換人、先前不明來源不互相影響。既有 role/key、順時針組隊、AID/形狀不變。

## 50001：原生同實例漩渦
正式版 AID.VacuumExplode=50001 註明 OID.VoidVacuum=0x4DC4 自身 1.5s 圓範圍；舊 VacuumAOE 只讀 stationary/render/center，未讀死亡也沒記錄 ActionEffect。只在既有 BossModule 原生 [OnActorCastEvent](https://github.com/Xeagate/BossmodReborn/blob/af011359be53b70e4a74fe06a70fbe86e03685df/BossMod/Encounters/BossModule.cs#L1035-L1044) 派送的 spell event（不是 CastFinished）確認 caster OID、非零 InstanceID 與目前 WorldState.Actors.Find 同一參考，記錄該 actor；保留舊 render、center、last-frame movement 條件，額外排除已死/已銷毀、已非當前 registry actor，及該精確已引爆 helper。不用座標/5 秒/推測時間，也不移除旁邊或新實例的圓。追蹤存於同一 Ex8Enuo module 而非重建的 VacuumAOE component，P1 開始重設，跨同一場 P1→Adds→P2 保留；OnActorDestroyed 及 registry 參考替換清除，死旗暫時變動不提早解鎖。正式 BossModuleManager wipe/ZoneInit ForceUnload 釋放 module；本候選不新增事件訂閱或移動/Sprint 規則。

## 驗收
`python tests/Ex75NativeLifetime/verify.py` 實際抽取候選 GazeOfTheVoidSoaks、VacuumAOE、Ex8Enuo、Enums 生產程式碼，搭配遵循正式 WorldState 操作順序的 mock host；同樣腳本 `--baseline` 從精確 .3907 tag 讀取原碼。新 39/39、舊 25/39（14 具體失敗），包含 Orb 實際 DrawArenaForeground 顏色與 Vacuum base source selector。不是真實遊戲或未公開 ACT/FFLogs 日誌。既有順時針配對已在本版，AE Game8 專屬策略、熔毀延遲清障與追蹤 405 預站位/Sprint 行為不移植，Rotation 既有 EX75 49975/50049 讀條錨點不動，Draw 無此 EX75 專屬固定模組，不新增規則。

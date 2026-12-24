# 繁中 BossMod 獨立識別驗證候選
- 本機已驗證的繁中 7.5.8.35 基線：`0d2cb6117`（上游 `12c1739e3c33bd25f737bfb4966cb24b09154a8e`），非目前公開 .13，也不冒稱原版 7.5.8.36。原始 BSD 3-Clause 及第三方 MIT 版權聲明均保留並隨候選封包配送，原作者 The Combat Reborn Team 不更名。
- 安裝名稱、組件名稱、DLL／JSON、下載檔全部為 `XaiverBossModReborn`；原版為 `BossModReborn`。正式發布標籤改用 `xaiver-bmr-X.X.X.X`，下載檔明確獨立，原本一般數字標籤不會發布獨立版。兩個更新來源可以同時存在；目標是避免同 InternalName 導致覆蓋、更新循環與重裝。
- **一次只允許安裝其中一個插件**。在移除原版前，先由使用者保留原版設定；初次啟動獨立版時，若原版仍安裝（即使尚未載入或停用），拒絕初始化，避免非同步啟動競爭。若執行期間另行安裝原版，事件／畫面入口會停止運作並嘗試完整解除本版的 IPC、指令與原生資源；Dalamud API 沒有對原版安裝前的攔截能力，因此切換版本時請先關閉／解除安裝本版再裝原版，不要同一遊戲工作階段同時啟動。拒絕時不修改原版、不自行卸載。
- 自原版配置檔 `pluginConfigs/BossModReborn.json` 複製到 `pluginConfigs/XaiverBossModReborn.json`。僅在新配置尚不存在時進行，驗證來源是 JSON 物件，原始資料位元組不變，臨時檔原子移動且不允許覆蓋。另複製舊 `autorot` 的預設和規劃資料（若新資料夾不存在），不合併既有新設定；不搬移舊資料、不複製 Replay、快取、憑證。若原版解除安裝時把原配置刪除，就不能自動遷移，須先備份。既有自行指定的外部 replay 路徑等仍由使用者設定，不主動更改。
- IPC 完整命名空間為 `XaiverBossModReborn.` + 原 endpoint 後綴；`XaiverBossModReborn.Provider.Identity` 回傳獨立識別。六個自訂 endpoint：`Hints.ShouldHoldExternalActionForGaze`、`Hints.GetExternalActionBlockReason`、`AI.ExternalMovement.Version`、`AI.ExternalMovement.TryStart`、`AI.ExternalMovement.Refresh`、`AI.ExternalMovement.Stop`。一般 Config、AI、Hints、Timeline、Plan、Preset 等 endpoint 的後綴與簽章保留，事件命名亦分離；沒有註冊 `BossMod.*` 別名。
- Xaiver 消費端需在插件清單只看到已載入的獨立版時選擇此前綴並驗證 Provider.Identity。原版才使用 `BossMod.`；兩版同時存在或不確定時 fail closed，不混用兩組呼叫。其他依賴原版 IPC 名稱的第三方插件也須相容調整，未自動移植。
- 獨立指令 `/xbmr`、`/xbmrai`，DTR 及主要 UI 識別分離。預設繁體中文，保留已存使用者的語言選擇。內部 C# 類型及已存在的設定欄位名稱不變，以保存資料序列化；保留原內嵌地圖資源名稱及 Replay 安全機制。
- 離線測試含原設定 JSON、預設及計畫資料複製、拒絕非法來源、拒絕改寫舊檔、重跑不覆蓋新檔、兩種識別同裝、未知插件清單拒絕、不同 IPC 命名。真正 Windows/Dalamud 原版卸載、保留配置、獨立版載入、IPC 搭配 Xaiver 仍需實機驗證。

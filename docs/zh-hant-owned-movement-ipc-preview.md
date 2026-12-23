# 7.5.8.34 獨立 4 個 ownership lease IPC 候選
延續唯讀 2 IPC 候選；本候選是離線驗證用，未上架／未實機。沿用 .13 的同一 ABI，Version=1、TryStart(Guid) bool、Refresh(Guid) bool、Stop(Guid) int (1 自己已停止／0 非持有者或已移除／-1 非 framework thread)。唯一持有者為不可預測 GUID；TTL 1,500ms，逾時不得重新整理租約，先釋放舊行為才能新 claim。
- 新版 AIManager 以自己獨立的 AIBehaviour 實例認領，僅允許空閒控制器、沒有預設或已知外部導航/手動輸入/模式覆寫，且在生存、戰鬥中、非坐騎非飛行、非 PvP、非過場、本地角色與區域有效。每幀與 heartbeat 都驗證；角色/區域/設定變更、搶占、手動停止、預設切換與 Dispose 釋放。
- 行為使用私有 Full 模式，原本 EffectiveMovementMode/MovementModeOverride 不改；不用 AIPresetModules，不切目標、不設定焦點、不採用互動目標、不加入 Sprint/技能佇列。只經既有 AIController / 原生路徑決策，保留原生機制移動/施法保護；未改正常非 lease 行為。
- End 不寫入全域設定、不改冷卻計畫、不清除別人的導航/預設/hints；僅在該實例仍為目前 Beh 時清控制器。新版 Dispose 的 generation 機制使舊 path 結果失效。若在 frame 之外由合法 framework caller 停止，現有 HintExecutor 於下一幀消除上一幀的輸入（沒有改寫共享資料）。另外每次查詢已公開的 NavReborn/vnav 共享旗標，以避免原生 discovery cache 延遲；查詢例外即拒絕。仍只有 native 已公開的 NavReborn/vnav path、MovementModeOverride、手動輸入及 hint source 能做競爭檢查，不推測未知第三方插件內部狀態。
- 離線矩陣：空 GUID/其他 caller/錯執行緒/過期/重取/逆向時間、各 eligibility gate、精確行為所有權、清除 config 風險、手動/外部導航/預設/區域/死亡/過場/PvP/飛行模式、失效路徑、無技能/焦點/Sprint 佇列。Windows API15 CI 會執行純函式測試、實際原始碼 wiring 稽核及 6 IPC DLL 名稱檢查。
- 未實測：Dalamud 事件順序、真正外部插件接管時序、角色/區域切換、過場、TTL 邊界、滑步/技能與實戰走位、真實 client/game 資料。不能以離線測試替代實機驗收；公開 .13 不變。

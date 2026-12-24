# 7.5.8.3604 支援的副本／首頁卡片（上游 7.5.8.36）

## 名稱來源、優先順序與限制

資料來源：[thewakingsands/ffxiv-datamining-tc](https://github.com/thewakingsands/ffxiv-datamining-tc/tree/8adc04cbe4eb469017025a80d9a439451805523d)，固定 commit `8adc04cbe4eb469017025a80d9a439451805523d`（2026-11-17，來源客戶端版本註記 `2026.11.05.0000.0000`）。這是社群公開的**臺服客戶端資料拆包**，不是官方運營網站或實機 API；不宣稱與玩家目前安裝的語系版本一致。只取實際顯示所需的 ID／短名稱，不包含整份 CSV、任務敘述、完整遊戲資料或未用名稱。

已核對下載 CSV 的 Git blob SHA：
- ContentFinderCondition `21e7fb55211de7e02b90c7917ef36a7e5913f3b9`
- BNpcName `f3dde726a268b4b4d423ada742e84b728bbb219b`
- Fate `f27ffaf4489dded13452a3447de0f2673e953fd4`
- Quest `cc9ce5c192371e3b957876756d7a7634fd4e4cce`（Quest.Name 與 JournalGenre 分開取值）
- JournalGenre `c9b3b25f41f5d00c2c0325f25f3ef78bdff28f0a`
- DynamicEvent `eee2781d8302686a61adbeb99b78512a5fdf62bc`
- GoldSaucerTextData `c85ef124e5d44a8965298bbff7185b65c2a6fe7c`
- ExVersion `789c7648b3b17302ed060fcfd59c56644e990879`
- ContentType `b397ef6427b9f519f4920246b5b498072ea92443`
- CharaCardPlayStyle `efd313cdcedea25ca6d8d337c64e77cb2bdb11b5`

先讀已確認語言為 ChineseTraditional 且有漢字的本機遊戲資料表。無可用繁中才查固定臺服拆包的同 sheet、同 ID、同欄位；舊戰報索引名稱為後備。若仍沒有可靠繁中名稱，保留英文原名並標明「〔英文原名〕」，不是把英文硬翻成官方譯名。現有 7.5.8.36 上游比臺服拆包日期新，部分 7.5 新內容在該資料沒有相應 ID；例如 CFC 1094 不製造假譯名。首領 ID 與 Fate／DynamicEvent 專用 ID 分開處理。

## 盤點及覆蓋率

以已編譯 .36 獨立版 DLL 的 BossModuleRegistry 離線反射讀取，實際 1367 模組（1366 非 Dummy）。從該版本至 3604 僅三個模組設定檔的六行 GUI 文字翻譯改動，註冊器、產生器、模組宣告與機制未變，因此同一清單適用。沒有執行遊戲、沒有實機 API 操作。

| 項目（唯一 ID／欄位） | 所需 | 具繁中備援 |
| --- | ---: | ---: |
| 副本 CFC 名稱（含 6 區域 metadata；其中 2 個僅 metadata） | 455 | 414 |
| 首領 BNpcName | 1056 | 952 |
| Fate 名稱 | 75 | 62 |
| DynamicEvent 名稱 | 58 | 43 |
| Quest 名稱 | 91 | 90 |
| QuestGenre | 91 | 90 |
| ExVersion | 6 | 6 |
| ContentType | 14 | 10 |
| CharaCardPlayStyle | 3 | 3 |
| GoldSaucerTextData | 1 | 1 |
| 合計 | 1850 | 1671 |

179 個所需資料項目為缺列／空白／英文等（含 ID 0），未擅自補假官方譯名。模組層面 1214/1367 的群組和可見列名在沒有本機繁中表時均有繁中資料／現有固定分類翻譯，153 個至少有一個資料名待補；實機本地繁中表可能再提供較新資料。重點分類唯一副本群組：絕 6/7、討伐 54/57、極 42/45、大型 60/64、零式 23/27、24 人 17/18；首領對應分別 7/7、50/53、42/45、70/75、25/29、84/105。此為固定資料備援覆蓋，不是全部遊戲文字或正式實機畫面 100% 中文化。

## 畫面

繁中模組列不再強制附上英文 C# 類型，原名與技術名稱保留於滑鼠提示、搜尋，支持中英原名搜尋。ID、模組分類、排序、啟用、設定、規劃入口不變。首頁原五種功能皆保留入口與原文說明，改用清楚標題、主說明、補充要點、全寬可操作按鈕的卡片，延續 3603 字級／主題與寬窄自適應，沒有新浮窗。離線候選概念圖不是實際遊戲截圖。

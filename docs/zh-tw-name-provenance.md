# 繁中顯示名稱資料來源

## 戰報索引副本備援 2026-12-12.1

這是**顯示用備援**，不是繁中遊戲客戶端的官方 `ContentFinderCondition` 資料表。以 BMR 基線 `83ead6728f41c02b0e1386d1124f979324c8f286` 模組宣告的 CFC GroupID，對照 [繁中服排行榜的副本選單](https://ranking.xivtc.com/#enc=ultimate_bahamut) 及其副本身份；未把排行榜的場次編號或數量當作遊戲資料列 ID。只有讀不到官方繁中名稱時才用；偵錯頁另計備援，不列為官方命中。

| CFC ID | 戰報索引原文 | 選單識別 |
| ---: | --- | --- |
| 280 | 絕 巴哈姆特殲滅戰 | `ultimate_bahamut` |
| 539 | 絕 究極神兵破壞作戰 | `ultimate_ultima_weapon` |
| 694 | 絕 亞歷山大殲滅戰 | `ultimate_alexander` |
| 788 | 絕 龍詩戰爭 | `ultimate_dragonsong` |
| 908 | 絕 歐米茄驗證戰 | `ultimate_omega` |
| 1006 | 絕 光暗未來殲滅戰 | `ultimate_futures_rewritten` |

索引本次未顯示 CFC 1094 的副本，未新增備援名稱。

## 絕巴哈敵方技能：暫列核對，不做預設備援

2026-12-12 使用 FFLogs 的 Show Original（`translate=false`）讀原始繁中記錄、在敵方施放表逐項核對 `ability` ID。兩份獨立公開戰報的下列 ID／名稱相符，但 FFLogs 將兩場皆標為 Invalid Log。這裡僅保留文字證據，不當作時間驗證或官方客戶端資料表，也**不載入插件的自動技能名稱備援**。

- [報告一，第 5 場](https://www.fflogs.com/reports/wPCQVz6B93KAqMdZ?fight=5&type=casts&translate=false&hostility=1)
- [報告二，第 7 場](https://www.fflogs.com/reports/Q7FrdqvZV2LwcRxz?fight=7&type=casts&translate=false&hostility=1)

| Action ID | 兩份原文一致 |
| ---: | --- |
| 9901 | 液體地獄 |
| 9942 | 十億火光 |
| 9948 | 百萬火光 |
| 9959 | 群龍的八重奏 |
| 9961 | 億萬火光 |
| 9962、9963 | 死亡輪迴 |
| 9964 | 無盡頓悟 |
| 9967、9968、9969 | 百京火光 |

9965 與 9966 沒有取得原文 ID 配對，不補猜。

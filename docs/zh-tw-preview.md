# BossMod Reborn 繁體中文預覽 0.1.0.5

這是 Xeagate 分支提供的 **Windows／Dalamud API 15 測試版**，不是 Combat Reborn 上游正式版，也不會變更衛月的自動更新來源。

- 繁中顯示範圍包括設定、雷達提示、部分副本與偵錯文字、冷卻規劃器、多技能選項及讀條提示。缺少已核對的名稱時，部分項目仍會顯示原文。
- 本次沒有改動戰鬥判定或加入其他插件的連動。已做離線檢查，遊戲內的繁中文字型、排版及遊戲資料表仍待驗證。

## 安裝與還原

1. 如已使用原版，**先備份設定並停用原版**。兩者的插件識別碼都是 `BossModReborn`，可能共用設定，不可同時載入。
2. 從此發行頁下載 **latest.zip**（不是 Source code），可對照 **SHA256.txt**。請解壓縮至獨立資料夾，不要覆蓋上游檔案。
3. 由衛月設定的開發插件路徑指定該資料夾裡的 `BossModReborn.dll`，在插件安裝器的開發插件中載入。若同名插件衝突，請勿強行同時啟用。
4. 還原時先停用預覽版，移除對應的開發插件路徑，再恢復原版及備份的設定。

原始專案：[FFXIV-CombatReborn/BossmodReborn](https://github.com/FFXIV-CombatReborn/BossmodReborn)。本發行包附原授權聲明。

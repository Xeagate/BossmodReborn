# BossMod Reborn｜Xeagate 繁中預覽

Windows / Dalamud API 15，非上游正式版。這個分支只提供衛月訂閱資料，沒有修改上游發行來源。部分文字仍顯示原文，遊戲內顯示待驗。

**0.1.0.7** 新增供後續相容 Xaiver 使用的限移動接管介面，不會自行啟用。本次未進遊戲驗證，保留 0.1.0.6 的「支援的副本」繁中名稱備援。

## 第一次使用

1. 若正在使用其他來源或開發插件版本，請先備份原設定及檔案。它們與本版都使用 `BossModReborn`，設定可能共用，不可並用。切換來源前須先停用並移除其他來源的同名插件，或移除該開發插件路徑。不要刪除原設定；若看到相關選項請先確認備份完整。
2. 在衛月 `/xlsettings` → 實驗性功能 → 自訂插件庫加入以下網址並儲存。

   `https://raw.githubusercontent.com/Xeagate/BossmodReborn/plugin-dist/repo.json`

3. 開啟 `/xlplugins`，重新整理後選擇 **BossMod Reborn（繁中預覽）**，確認來源為本庫再安裝。
4. 此後同一來源有更高相容版號時，才會在插件安裝器出現更新。加入網址本身不會從其他來源或開發插件自動換裝，也不會將上游插件降版。需要回復時先停用並移除本版，再裝回原來源並視需要用備份復原設定。

[0.1.0.7 發行與校驗碼](https://github.com/Xeagate/BossmodReborn/releases/tag/0.1.0.7) · [原始程式](https://github.com/Xeagate/BossmodReborn/tree/0.1.0.7) · [上游專案](https://github.com/FFXIV-CombatReborn/BossmodReborn)

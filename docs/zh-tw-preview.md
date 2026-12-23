# BMR 繁中預覽測試包
此包是草稿分支的 Windows Release 測試產物，版本 0.1.0.1 僅供隔離驗收，不是正式發布或衛月更新來源。解壓 GitHub Actions 的 artifact，再解壓裡面的插件 ZIP；SHA256.txt 對應內層 ZIP。

原版和繁中測試版的 InternalName 都是 BossModReborn，可能共用設定。不得同時載入。請先停用原版並備份 BMR 設定，再以獨立測試環境載入測試 DLL。驗收：`/bmr`、常用介面字型、既有設定可讀與保存、Xaiver IPC；最後移除測試 DLL，確認可還原原版。不宣稱所有副本機制文字已翻譯，也不改動 IPC 或技能邏輯。
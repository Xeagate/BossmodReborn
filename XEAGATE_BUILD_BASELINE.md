# Xeagate BMR fork 建置基準

上游基準：`30dea8fa2589a7c1a0fcc6ee1a3a640ac5d9959f`。先在此 fork 執行既有 Windows Release 建置，確認子模組及 Dalamud 開發檔可正常還原。

此次不改插件識別碼、更新來源、授權、第三方聲明或戰鬥邏輯；不建立標籤或發佈。XaiverRotation 仍獨立維護。

## Release 重跑指令

Windows runner 在準備 Dalamud 開發檔與 Git 子模組後，使用：

```powershell
dotnet restore BossMod/BossModReborn.csproj
dotnet build --no-restore -c Release BossMod/BossModReborn.csproj
```

判準為此 fork 的建置成功；不執行標籤發佈流程。

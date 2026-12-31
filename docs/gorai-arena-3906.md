# 7.5.8.3906 候選：C022 Gorai 場地縮小
基線為已發布 `xaiver-bmr-7.5.8.3905`，提交 `39cd4bd088df1d8ab270c2ea0862b1a2995ec2bf`，不是較舊的 main。正式 `ArenaChange.cs` blob `a89bdcb13ac1246d425dffb6ee284b310a34bbdc`（原上游 7.5.8.36/default main 相同）。
Gorai 的普通、零式共用現有場地元件，原本 `Unenlightenment` 34100 已在原生施法事件提示半寬 22.5 → 20；完成時原有 MapEffect 0x02 / 0x00020001 清除縮場提示卻仍維持 22.5，與提示的內緣互相矛盾。候選只把完成事件的方形半寬改為 20，保留其餘事件、讀條、警示、時序、移動及所有其他場地。
對照 [AE 31d06b4](https://github.com/AEAssistDev/AEAssist/tree/31d06b466b77e3b0023d7c88408500dd7cf08f99) 中 normal `C02amrEncounterScript.cs` blob `54a4ee943ba5c740594fcbd89d32c42eeced9ff1`、savage blob `8c9dfcb783f473e20cbdd4d59c17236baa349e8f`：兩者同一 map effect、同樣半寬 20。非 P7N、M10N/M10S 或新機制移植。
原始檔實際編譯於模擬原生事件 fixture：舊版 30 個檢查中 6 失敗，新版 30/30 通過（兩難度共享、無關事件、界線、原有預警與重複事件）。測試簡化的 host 幾何僅用已知半寬驗證，不等同遊戲或畫面實測。

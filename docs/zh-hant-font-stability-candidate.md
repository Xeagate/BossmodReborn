# 7.5.8.3903 字型穩定候選（未發行）

正式基底：xaiver-bmr-7.5.8.3903；RebornMaterial 原依賴 7.5.8.29，來源 52af22ac94c40deb6e529baead5682cc87af991a。未碰戰鬥邏輯、全域 DPI 或主題。

- 上游 M3.SizedFont 只以 logical role × M3.TextScale 查字型；舊預載又乘 GlobalScale，非 100% DPI 時可能預載不同 cache key，首次顯示觸發 lazy build／nearest-font fallback。
- 舊 5 秒超時自動放行；即使 atlas 還沒完成就顯示可能先變小後變大。
- 現改用實際 role、Body、Mono 的精確 cache size 和繁體字驗證，穩定兩幀才開啟頁面；已穩定之後仍確認實際 font handles。首次仍未準備好顯示獨立的原生字型準備提示，逾時可重試。暫時開啟備援須明確操作，下一次重開會重新驗證。
- 首頁簡介與功能描述 13.3/19 = 70%；指定有副標的設定、命令、編輯器卡片 12/16 = 75%。不改標題、按鈕、普通內文、其他語言或遊戲字型設定。
- 上游 AppBar 22/12 原比例 54.5%，其 subtitle font 無公開覆寫接口。主分支保留原 NuGet 依賴，未假稱 AppBar 已變更。有獨立 LGPL source candidate（基於原始 .29）使用 16/22，供另行確認，並非本提交一部分。
- Windows 遊戲中首次開窗、125/150% DPI、冷啟動及語言切換需要實機驗收；獨立跨目標編譯與純邏輯回放不能取代。

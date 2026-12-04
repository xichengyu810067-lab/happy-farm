# 菜村首席音樂家 Happy Farm

一款以「菜村」為舞台的 2.5D 農場經營 × 音樂創作 × 演唱會模擬遊戲。
你是菜村的首席音樂家——種菜、作曲、開演唱會，把農場收成變成樂章。

- **引擎**：Godot 4.7.2 (.NET 版) + C# (.NET 8)
- **視角**：3D 場景 + 2D Billboard 精靈，固定斜 45° 相機
- **操作**：純滑鼠點擊
- **音樂**：C# 程序化合成波形（無外部音源）

## 核心玩法循環

```
種菜 → 澆水/施肥 → 採收 → 賣錢
                ├→ 合成稀有蔬果（固定配方 + 機率變異）
                ├→ 蔬果變音符 → 作曲（步驟音序器）
                └→ 歌曲 + 稀有展示 → 演唱會（自訂門票）→ 金幣/聲望 → 解鎖新內容
```

## 開發環境

1. Godot：`C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe`
2. .NET SDK 8+（本機已裝 .NET 9）
3. 開啟方式：啟動 Godot → 匯入 → 選擇 `game/project.godot`
4. 命令列驗證：
   ```powershell
   dotnet build game/happy-farm.csproj
   & $godot --headless --path game --quit-after 30   # 應輸出 DATA LOAD valid=True / BOOT OK
   ```

## 目錄結構

| 路徑 | 說明 |
|---|---|
| `game/data/*.json` | 全部遊戲內容（作物/配方/物品/音樂/居民/場地），資料驅動 |
| `game/src/Data/` | 資料模型 + `DataRegistry`（載入與引用完整性驗證） |
| `game/src/Game/` | `GameState`（狀態單一真相源）、`EventBus`、`SaveSystem` |
| `game/src/Main.cs` | M0 入口：程式構建 2.5D 佔位場景 + 驗證面板 |
| `game/scenes/` | Godot 場景檔 |
| `docs/` | 架構文件與資料表規格 |

## Git 工作流（鐵律）

- `main` 永遠是「已驗收」的穩定版本，**禁止直接在 main 上開發**
- 每個實作里程碑開一個 `feat/*` 分支（如 `feat/m0-data-architecture`）
- 驗收通過後才 merge 進 main 並 push 到遠端 `happy-farm`
- 想試驗新點子：開 `spike/*` 分支，隨時可整個丟掉不心疼

## 里程碑

- [x] **M0** 資料架構 + 專案骨架（本輪）
- [ ] **M1** 農場核心循環：田塊狀態機、澆水/施肥/採收、商店
- [ ] **M2** 合成系統 + 圖鑑
- [ ] **M3** 作曲台（蔬果→音符→歌曲，程序化合成播放）
- [ ] **M4** 演唱會（觀眾公式、門票自訂、結算）
- [ ] **M5** 任務鏈、居民互動、存檔 UI、美術替換與平衡

## 遠端 Repo

`https://github.com/<owner>/happy-farm`（public）

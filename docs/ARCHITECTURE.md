# 架構文件（M0）

## 設計原則

1. **資料驅動**：所有遊戲內容（作物、配方、物品、音樂規則、居民、場地/票種）
   都是 `game/data/*.json`，程式代碼只實現「機制」，企劃調整不改代碼。
2. **單一真相源**：可變遊戲狀態只存在 `GameState`；靜態資料只存在 `DataRegistry`。
3. **事件解耦**：系統間通訊走 `EventBus`（靜態 C# events），UI 只訂閱不反向修改。
4. **啟動即驗證**：`DataRegistry.LoadAll()` 在 `_Ready` 最先執行，引用錯誤會直接
   呈現在驗證面板與 stdout，避免髒資料往玩法層擴散。

## 分層

```
┌────────────────────────────────────────────┐
│ UI / 場景層（scenes/、src/Main.cs、src/UI）│  只讀 GameState、訂閱 EventBus
├────────────────────────────────────────────┤
│ 玩法系統層（src/Systems，M1+ 進駐）        │  FarmSystem / SynthSystem /
│  田塊狀態機、合成、作曲、演唱會結算        │  ConcertSystem / ShopSystem
├────────────────────────────────────────────┤
│ 狀態層（src/Game/）                        │  GameState（金幣/背包/聲望/田塊）
│                                            │  EventBus、SaveSystem
├────────────────────────────────────────────┤
│ 資料層（src/Data/）                        │  Models（POCO）、DataRegistry
│                                            │  （載入 + 索引 + 驗證）
└────────────────────────────────────────────┘
```

## 2.5D 呈現方案

- 世界是三維的：`Node3D` 地形、`DirectionalLight3D` 陰影、`Camera3D` 固定在
  斜 45° 位置（`LookAt` 農場中心），不做鏡頭旋轉。
- 作物與角色是「直立 2D 貼片」：`QuadMesh` + `StandardMaterial3D.BillboardMode = FixedY`
  （繞 Y 軸面向相機），保留 2D 美術手感、享有 3D 的深度排序與陰影。
- 互動：每塊田一個 `StaticBody3D + BoxShape3D`，`InputEvent` 信號（4.7 為
  5 參數簽名：camera, event, eventPosition, normal, shapeIdx）→ `EventBus.RaiseTileClicked`。

## 資料流（M0 現況）

```
res://data/*.json → DataRegistry.LoadAll()
                  → ValidationResult（errors/warnings/counts）
                  → 驗證面板顯示 + GD.Print（headless CI 可讀 stdout）

滑鼠點擊田塊 → EventBus.TileClicked → Main.OnTileClicked
            → GameState.AddCoins/AddCrop → EventBus.CoinsChanged → HUD 更新
```

## 存檔

`SaveSystem` 以 `System.Text.Json` 序列化 `SaveData`（含 `Version` 欄位）到
`user://save_slot1.json`。載入時版本高於遊戲支援版本會拒絕。M1 起擴充田塊與
時間戳（離線生長計算），M3 擴充歌曲清單。

## 已知取捨

- `EventBus` 用靜態 events，場景重載時需呼叫 `Reset()` 防殭屍訂閱（Main._Ready 已做）。
- 品質系統（銅/銀/金）目前只有 `GameState.StackKey(cropId, quality)` 的容器支援，
  掉落邏輯在 M1 施肥系統實裝。
- 佔位美術全部程式生成（色塊），正式美術 M5 統一替換。

## 下一步（M1 規劃錨點）

- `PlotState`：`{ cropId?, plantedAtUnix, waterLevel, fertilizedUntil, stage }`
- 生長 = 純函數 `ComputeStage(plot, now)`，天然支援離線生長。
- 商店 UI 直接吃 `DataRegistry`（種子由 `seed_{cropId}` 派生）與 `EventBus`。

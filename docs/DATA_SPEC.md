# 資料表規格（DATA_SPEC）

所有檔案位於 `game/data/`，UTF-8、camelCase 或 snake_case 欄位皆可（載入器
大小寫不敏感）。每份表都有 `version` 欄位，未來欄位變更時供遷移判斷。

## crops.json → `CropsFile`

| 欄位 | 類型 | 規則 |
|---|---|---|
| `id` | string | 全域唯一，英字駝峰 |
| `name` / `desc` | string | 顯示名與圖鑑描述 |
| `rarity` | int 1~5 | 1 普通 / 2 罕見 / 3 稀有 / 4 史詩 / 5 傳說 |
| `category` | leaf/root/fruit/flower/special | 決定音域與作曲音軌傾向 |
| `growSeconds` | double > 0 | 完整生長秒數（M1 離線生長基準） |
| `stages` | int ≥ 1 | 視覺階段數 |
| `waterUsage` | double | 水分消耗係數（每階段） |
| `yieldMin` / `yieldMax` | int | 採收數量隨機區間 |
| `basePrice` | int > 0 | 銅級售價；銀 ×1.5、金 ×2.5（M1 定案） |
| `seedPrice` | int > 0 | 種子自動派生為物品 `seed_{id}` |
| `qualityBias` | double 0~1 | 額外金色機率加成 |
| `color` | `#RRGGBB[AA]` | 佔位精靈色 / 正式美術綁定色 |
| `note` | object | 見下；缺樹 → 警告（無法當音符） |

### note（蔬果 → 音符綁定）

| 欄位 | 規則 |
|---|---|
| `midi` | 0~127；建議落在所屬 category 的 `categoryRanges` 內 |
| `waveform` | sine / triangle / square / saw / noise |
| `attack/decay/sustain/release` | 秒（ADSR 包絡） |
| `brightness` | 0~1，濾波亮度；品質加成見 music_rules |

## recipes.json → `RecipesFile`

- `recipes[]`（type 固定為 `fixed`）：
  - `inputs[]`：`{cropId, count, minQuality(1~3)}`
  - `output`：`{cropId, count}`
  - `successRate`：(0,1]；失敗不退材料（M2 補「失敗轉肥料」）
  - `coinCost`：合成費
  - `rarityCheck`：預設 true；驗證器檢查 `輸出稀有度 = 輸入最高稀有度 + 1`，
    刻意跨階（如菜村之心）設 `false` 豁免
- `mutation`：同稀有度 2 顆 → 隨機高一階
  - `rules[]`：`{fromRarity, toRarity(=from+1), chance(0~1], coinCost}`
- 可達性檢查：稀有度 ≥ 2 的作物必須出現在固定配方輸出或變異池中

## items.json → `ItemsFile`

`{id, name, desc, type(seed|fertilizer|tool|misc), price, effectKind, effectValue, extraEffectKind?, extraEffectValue?}`

支援的 `effectKind`：`quality`、`growthSpeed`、`waterRange`、`yieldBonus`、
`storage`、`concertJoy`。種子不入表（由 seedPrice 派生）。

## music_rules.json → `MusicRulesDef`

| 區塊 | 說明 |
|---|---|
| `sampleRate` / `defaultBpm` / `maxSongBars` | 合成器全域參數 |
| `scaleSemitones` | 音階（預設五聲宮調 0,2,4,7,9），越界音符自動吸附 |
| `categoryRanges` | 各類別建議音域 `[low, high]` |
| `sequencer` | 作曲台：`beatsPerBar / defaultBars / maxTracks / maxNotesPerTrack` |
| `tracks[]` | 音軌 `{id, name, roleHint, gain}`，roleHint 提示適合的作物類別 |
| `qualityTimbreBonus[]` | 銀/金品質的音色加成（brightness/gain） |
| `songScoring` | 歌曲評分：長度甜蜜點、稀有度權重、多樣性權重、音階契合 |
| `showRarityWeights[]` | 演唱會吸引力：`{minRarity, attract}` 展示加權 |

## villagers.json → `VillagersFile`

`{id, name, title, likesCategories[], favoriteCropId, arriveReputation, minShowRarity, color, dialogueIntro, dialogueLike}`

進場條件（M4 公式）：`聲望 ≥ arriveReputation` 且 **演唱會舞台稀有展示 ≥ minShowRarity**
且 偏好類別與歌曲/展示有共鳴。`favoriteCropId` 必須存在。

## venues.json → `VenuesFile`

- `venues[]`：`{id, name, desc, capacity, unlockReputation, rentCost, baseJoy, color}`
- `ticketTypes[]`：`{id, name, desc, basePrice, priceFloor, priceCeil, joyMultiplier, requiresItemTag?}`
  需滿足 `priceFloor ≤ basePrice ≤ priceCeil`；玩家可在上下限間自訂售價
- `attendanceFormula`：`{baseDraw, priceElasticity, posterBonusMax, sloganBonusMax}`
  到场人数 = `min(容量, baseDraw × 人气系数 × 票价系数 × 稀有展示加成)`（M4 細部定案）

## 驗證器行為

`DataRegistry.LoadAll()` 回傳 `ValidationResult{Errors, Warnings, Counts}`：
- **Error**：id 重複、引用不存在的 id、數值越界、JSON 解析失敗 → `IsLoaded=false`
- **Warning**：音域建議越界、稀有度階跳設計、可達性疑慮 → 不阻擋啟動
- headless 啟動日誌以 `[HappyFarm]` 前綴輸出，可作 CI 斷言（`errors=0`）

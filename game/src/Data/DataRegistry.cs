using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace HappyFarm.Data;

/// <summary>
/// 全域資料表註冊表：啟動時載入 res://data/*.json，建立索引並做引用完整性驗證。
/// 任何系統只允許透過 DataRegistry 讀取靜態資料（遊戲狀態除外）。
/// </summary>
public static class DataRegistry
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static bool IsLoaded { get; private set; }
    public static ValidationResult LastValidation { get; private set; } = new();

    public static IReadOnlyDictionary<string, CropDef> Crops { get; private set; } = new Dictionary<string, CropDef>();
    public static IReadOnlyList<RecipeDef> Recipes { get; private set; } = new List<RecipeDef>();
    public static MutationDef? Mutation { get; private set; }
    public static IReadOnlyDictionary<string, ItemDef> Items { get; private set; } = new Dictionary<string, ItemDef>();
    public static MusicRulesDef? MusicRules { get; private set; }
    public static IReadOnlyList<VillagerDef> Villagers { get; private set; } = new List<VillagerDef>();
    public static IReadOnlyList<VenueDef> Venues { get; private set; } = new List<VenueDef>();
    public static IReadOnlyList<TicketTypeDef> TicketTypes { get; private set; } = new List<TicketTypeDef>();
    public static AttendanceFormulaDef AttendanceFormula { get; private set; } = new();

    /// <summary>載入全部資料表並驗證。回傳驗證結果；即使有錯誤，索引仍會建立（錯誤應在啟動畫面顯示）。</summary>
    public static ValidationResult LoadAll()
    {
        var result = new ValidationResult();

        var cropsFile = ReadJson<CropsFile>("res://data/crops.json", result);
        var recipesFile = ReadJson<RecipesFile>("res://data/recipes.json", result);
        var itemsFile = ReadJson<ItemsFile>("res://data/items.json", result);
        var musicFile = ReadJson<MusicRulesDef>("res://data/music_rules.json", result);
        var villagersFile = ReadJson<VillagersFile>("res://data/villagers.json", result);
        var venuesFile = ReadJson<VenuesFile>("res://data/venues.json", result);

        if (cropsFile != null)
        {
            var map = new Dictionary<string, CropDef>();
            foreach (var c in cropsFile.Crops)
            {
                if (string.IsNullOrEmpty(c.Id)) { result.Err("crops.json: 存在缺少 id 的作物"); continue; }
                if (!map.TryAdd(c.Id, c)) result.Err($"crops.json: 作物 id 重複「{c.Id}」");
            }
            Crops = map;
        }

        if (recipesFile != null)
        {
            Recipes = recipesFile.Recipes;
            Mutation = recipesFile.Mutation;
        }

        if (itemsFile != null)
        {
            var map = new Dictionary<string, ItemDef>();
            foreach (var it in itemsFile.Items)
            {
                if (string.IsNullOrEmpty(it.Id)) { result.Err("items.json: 存在缺少 id 的物品"); continue; }
                if (!map.TryAdd(it.Id, it)) result.Err($"items.json: 物品 id 重複「{it.Id}」");
            }
            Items = map;
        }

        MusicRules = musicFile;

        if (villagersFile != null) Villagers = villagersFile.Villagers;
        if (venuesFile != null)
        {
            Venues = venuesFile.Venues;
            TicketTypes = venuesFile.TicketTypes;
            AttendanceFormula = venuesFile.AttendanceFormula;
        }

        Validate(result);

        result.Counts["crops"] = Crops.Count;
        result.Counts["recipes"] = Recipes.Count;
        result.Counts["mutationRules"] = Mutation?.Rules.Count ?? 0;
        result.Counts["items"] = Items.Count;
        result.Counts["villagers"] = Villagers.Count;
        result.Counts["venues"] = Venues.Count;
        result.Counts["ticketTypes"] = TicketTypes.Count;
        result.Counts["tracks"] = MusicRules?.Tracks.Count ?? 0;

        LastValidation = result;
        IsLoaded = result.IsValid;
        return result;
    }

    private static T? ReadJson<T>(string path, ValidationResult result) where T : class
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            result.Err($"找不到資料表檔案 {path}");
            return null;
        }
        using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (f == null)
        {
            result.Err($"無法開啟 {path}（錯誤碼 {Godot.FileAccess.GetOpenError()}）");
            return null;
        }
        var text = f.GetAsText();
        try
        {
            var obj = JsonSerializer.Deserialize<T>(text, JsonOpts);
            if (obj == null) result.Err($"{path}: JSON 內容為空");
            return obj;
        }
        catch (JsonException e)
        {
            result.Err($"{path}: JSON 解析失敗 → {e.Message}");
            return null;
        }
    }

    // ------------------------------------------------------------------
    // 引用完整性驗證
    // ------------------------------------------------------------------

    private static void Validate(ValidationResult r)
    {
        ValidateCrops(r);
        ValidateRecipes(r);
        ValidateItems(r);
        ValidateMusicRules(r);
        ValidateVillagers(r);
        ValidateVenues(r);
    }

    private static void ValidateCrops(ValidationResult r)
    {
        foreach (var c in Crops.Values)
        {
            string tag = $"作物「{c.Id}」";
            if (c.Rarity < 1 || c.Rarity > 5) r.Err($"{tag}: rarity={c.Rarity} 必須為 1~5");
            if (!c.CategoryValid) r.Err($"{tag}: category「{c.Category}」不合法（leaf/root/fruit/flower/special）");
            if (c.GrowSeconds <= 0) r.Err($"{tag}: growSeconds 必須 > 0");
            if (c.Stages < 1) r.Err($"{tag}: stages 必須 >= 1");
            if (c.YieldMin < 1 || c.YieldMax < c.YieldMin) r.Err($"{tag}: 產量範圍 {c.YieldMin}~{c.YieldMax} 不合法");
            if (c.BasePrice <= 0) r.Err($"{tag}: basePrice 必須 > 0");
            if (c.SeedPrice <= 0) r.Err($"{tag}: seedPrice 必須 > 0");
            if (!c.Color.StartsWith('#') || (c.Color.Length != 7 && c.Color.Length != 9)) r.Err($"{tag}: color「{c.Color}」應為 #RRGGBB 或 #RRGGBBAA");
            if (string.IsNullOrWhiteSpace(c.Name)) r.Err($"{tag}: 缺少名稱");

            if (c.Note == null)
            {
                r.Warn($"{tag}: 缺少 note 綁定，無法作為音符使用");
            }
            else
            {
                if (c.Note.Midi < 0 || c.Note.Midi > 127) r.Err($"{tag}: note.midi={c.Note.Midi} 超出 0~127");
                if (!c.Note.WaveformValid) r.Err($"{tag}: note.waveform「{c.Note.Wave}」不合法");
                if (c.Note.Sustain < 0 || c.Note.Sustain > 1) r.Err($"{tag}: note.sustain 必須在 0~1");
                if (c.Note.Brightness < 0 || c.Note.Brightness > 1) r.Err($"{tag}: note.brightness 必須在 0~1");
                if (MusicRules != null && !IsMidiInCategoryRange(c.Note.Midi, c.Category))
                    r.Warn($"{tag}: midi={c.Note.Midi} 不在類別「{c.Category}」建議音域內");
            }
        }
    }

    private static bool IsMidiInCategoryRange(int midi, string category)
    {
        if (!MusicRules!.CategoryRanges.TryGetValue(category, out var range)) return true;
        return range.Count == 2 && midi >= range[0] && midi <= range[1];
    }

    private static void ValidateRecipes(ValidationResult r)
    {
        var seen = new HashSet<string>();
        foreach (var rec in Recipes)
        {
            string tag = $"配方「{rec.Id}」";
            if (!seen.Add(rec.Id)) r.Err($"{tag}: id 重複");
            if (!rec.IsFixed) r.Err($"{tag}: type「{rec.Type}」不支援（僅 fixed，變異合成請放 mutation 區塊）");
            if (rec.Inputs.Count == 0) r.Err($"{tag}: 沒有任何輸入材料");
            foreach (var inp in rec.Inputs)
            {
                if (!Crops.ContainsKey(inp.CropId)) r.Err($"{tag}: 輸入作物「{inp.CropId}」不存在");
                if (inp.Count < 1) r.Err($"{tag}: 輸入數量必須 >= 1");
                if (inp.MinQuality < 1 || inp.MinQuality > 3) r.Err($"{tag}: minQuality={inp.MinQuality} 必須為 1~3");
            }
            if (rec.Output == null || !Crops.ContainsKey(rec.Output.CropId))
            {
                r.Err($"{tag}: 輸出作物「{rec.Output?.CropId}」不存在");
            }
            else if (rec.RarityCheck && rec.Inputs.All(i => Crops.ContainsKey(i.CropId)))
            {
                int maxIn = rec.Inputs.Max(i => Crops[i.CropId].Rarity);
                int outR = Crops[rec.Output.CropId].Rarity;
                if (outR != maxIn + 1)
                    r.Warn($"{tag}: 輸出稀有度 {outR} ≠ 輸入最高稀有度+1（{maxIn + 1}），請確認是否刻意設計");
            }
            if (rec.SuccessRate <= 0 || rec.SuccessRate > 1) r.Err($"{tag}: successRate={rec.SuccessRate} 必須在 (0,1]");
            if (rec.CoinCost < 0) r.Err($"{tag}: coinCost 不可為負");
        }

        if (Mutation == null)
        {
            r.Warn("recipes.json 沒有 mutation 變異合成區塊");
        }
        else
        {
            foreach (var m in Mutation.Rules)
            {
                string tag = $"變異規則 {m.FromRarity}→{m.ToRarity}";
                if (m.ToRarity != m.FromRarity + 1) r.Err($"{tag}: 階差必須為 1");
                if (m.Chance <= 0 || m.Chance > 1) r.Err($"{tag}: chance 必須在 (0,1]");
                if (!Crops.Values.Any(c => c.Rarity == m.FromRarity)) r.Err($"{tag}: 沒有稀有度 {m.FromRarity} 的作物可當原料");
                if (!Crops.Values.Any(c => c.Rarity == m.ToRarity)) r.Err($"{tag}: 沒有稀有度 {m.ToRarity} 的作物可產出");
            }
        }

        // 可達性：稀有度 >= 2 的作物應能透過固定配方或變異池取得
        var reachable = new HashSet<string>(Recipes.Where(x => x.Output != null).Select(x => x.Output!.CropId));
        var mutableRarities = new HashSet<int>(Mutation?.Rules.Select(x => x.ToRarity) ?? Enumerable.Empty<int>());
        foreach (var c in Crops.Values.Where(c => c.Rarity >= 2))
        {
            if (!reachable.Contains(c.Id) && !mutableRarities.Contains(c.Rarity))
                r.Warn($"作物「{c.Id}」(稀有度{c.Rarity}) 無法透過配方或變異合成取得");
        }
    }

    private static void ValidateItems(ValidationResult r)
    {
        string[] kinds = { "quality", "growthSpeed", "waterRange", "yieldBonus", "storage", "concertJoy" };
        foreach (var it in Items.Values)
        {
            string tag = $"物品「{it.Id}」";
            if (it.Price <= 0) r.Err($"{tag}: price 必須 > 0");
            if (it.Type is not ("seed" or "fertilizer" or "tool" or "misc")) r.Err($"{tag}: type「{it.Type}」不合法");
            if (!string.IsNullOrEmpty(it.EffectKind) && !kinds.Contains(it.EffectKind))
                r.Err($"{tag}: effectKind「{it.EffectKind}」不在支援清單 {string.Join('/', kinds)}");
            if (!string.IsNullOrEmpty(it.ExtraEffectKind) && !kinds.Contains(it.ExtraEffectKind))
                r.Err($"{tag}: extraEffectKind「{it.ExtraEffectKind}」不在支援清單");
        }
    }

    private static void ValidateMusicRules(ValidationResult r)
    {
        if (MusicRules == null) { r.Err("music_rules.json 載入失敗"); return; }
        var m = MusicRules;
        if (m.SampleRate < 8000) r.Err($"music: sampleRate={m.SampleRate} 過低");
        if (m.DefaultBpm is < 40 or > 240) r.Err($"music: defaultBpm={m.DefaultBpm} 超出 40~240");
        foreach (var (cat, range) in m.CategoryRanges)
        {
            if (range.Count != 2 || range[0] > range[1] || range[0] < 0 || range[1] > 127)
                r.Err($"music: 類別「{cat}」音域 {string.Join(",", range)} 不合法");
        }
        var trackIds = new HashSet<string>();
        foreach (var t in m.Tracks)
        {
            if (!trackIds.Add(t.Id)) r.Err($"music: 音軌 id 重複「{t.Id}」");
            if (t.RoleHint is not ("leaf" or "root" or "fruit" or "flower" or "special"))
                r.Err($"music: 音軌「{t.Id}」roleHint「{t.RoleHint}」不合法");
        }
        if (m.Tracks.Count > m.Sequencer.MaxTracks)
            r.Warn($"music: 音軌數 {m.Tracks.Count} 超過 sequencer.maxTracks {m.Sequencer.MaxTracks}");
        if (m.ScaleSemitones.Count == 0 || m.ScaleSemitones.Any(x => x is < 0 or > 11))
            r.Err("music: scaleSemitones 必須為 0~11 的音程");
        if (m.ShowRarityWeights.Count == 0)
            r.Warn("music: 沒有 showRarityWeights，演唱會吸引力將無稀有度加成");
    }

    private static void ValidateVillagers(ValidationResult r)
    {
        var seen = new HashSet<string>();
        foreach (var v in Villagers)
        {
            string tag = $"居民「{v.Id}」";
            if (!seen.Add(v.Id)) r.Err($"{tag}: id 重複");
            if (!Crops.ContainsKey(v.FavoriteCropId)) r.Err($"{tag}: favoriteCropId「{v.FavoriteCropId}」不存在");
            else if (Crops[v.FavoriteCropId].Rarity < v.MinShowRarity)
                r.Warn($"{tag}: 最愛作物稀有度 {Crops[v.FavoriteCropId].Rarity} 低於其進場門檻 minShowRarity {v.MinShowRarity}");
            foreach (var cat in v.LikesCategories)
                if (cat is not ("leaf" or "root" or "fruit" or "flower" or "special"))
                    r.Err($"{tag}: 偏好類別「{cat}」不合法");
            if (v.MinShowRarity is < 1 or > 5) r.Err($"{tag}: minShowRarity={v.MinShowRarity} 必須為 1~5");
        }
    }

    private static void ValidateVenues(ValidationResult r)
    {
        var seen = new HashSet<string>();
        foreach (var v in Venues)
        {
            string tag = $"場地「{v.Id}」";
            if (!seen.Add(v.Id)) r.Err($"{tag}: id 重複");
            if (v.Capacity <= 0) r.Err($"{tag}: capacity 必須 > 0");
            if (v.RentCost < 0) r.Err($"{tag}: rentCost 不可為負");
        }
        var seenT = new HashSet<string>();
        foreach (var t in TicketTypes)
        {
            string tag = $"票種「{t.Id}」";
            if (!seenT.Add(t.Id)) r.Err($"{tag}: id 重複");
            if (t.PriceFloor > t.BasePrice || t.BasePrice > t.PriceCeil)
                r.Err($"{tag}: 需滿足 priceFloor({t.PriceFloor}) <= basePrice({t.BasePrice}) <= priceCeil({t.PriceCeil})");
            if (t.JoyMultiplier <= 0) r.Err($"{tag}: joyMultiplier 必須 > 0");
        }
    }
}

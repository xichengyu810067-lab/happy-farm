using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HappyFarm.Data;

/// <summary>作物稀有度：1 普通 / 2 罕見 / 3 稀有 / 4 史詩 / 5 傳說。</summary>
public enum Rarity
{
    Common = 1,
    Uncommon = 2,
    Rare = 3,
    Epic = 4,
    Legendary = 5,
}

/// <summary>作物類別，決定綁定的音域與作曲音軌傾向。</summary>
public enum CropCategory
{
    Leaf,     // 葉菜 → 低音
    Root,     // 根莖 → 中低音
    Fruit,    // 果實 → 中高音
    Flower,   // 花 → 高音
    Special,  // 特殊 → 最高音域
}

/// <summary>程序化合成用的波形。</summary>
public enum Waveform
{
    Sine,
    Triangle,
    Square,
    Saw,
    Noise,
}

public sealed class NoteDef
{
    public int Midi { get; set; }
    [JsonPropertyName("waveform")]
    public string Wave { get; set; } = "sine";
    public double Attack { get; set; } = 0.01;
    public double Decay { get; set; } = 0.15;
    public double Sustain { get; set; } = 0.6;
    public double Release { get; set; } = 0.3;
    public double Brightness { get; set; } = 0.5;

    public Waveform ParseWaveform() => Wave switch
    {
        "sine" => Waveform.Sine,
        "triangle" => Waveform.Triangle,
        "square" => Waveform.Square,
        "saw" => Waveform.Saw,
        "noise" => Waveform.Noise,
        _ => Waveform.Sine,
    };

    public bool WaveformValid => Wave is "sine" or "triangle" or "square" or "saw" or "noise";
}

public sealed class CropDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public int Rarity { get; set; } = 1;
    public string Category { get; set; } = "fruit";
    public double GrowSeconds { get; set; } = 90;
    public int Stages { get; set; } = 3;
    public double WaterUsage { get; set; } = 1.0;
    public int YieldMin { get; set; } = 1;
    public int YieldMax { get; set; } = 1;
    public int BasePrice { get; set; } = 5;
    public int SeedPrice { get; set; } = 3;
    public double QualityBias { get; set; }
    public string Color { get; set; } = "#88CC44";
    public NoteDef? Note { get; set; }

    public Rarity RarityEnum => (Rarity)Rarity;

    public bool CategoryValid => Category is "leaf" or "root" or "fruit" or "flower" or "special";

    public CropCategory CategoryEnum => Category switch
    {
        "leaf" => CropCategory.Leaf,
        "root" => CropCategory.Root,
        "flower" => CropCategory.Flower,
        "special" => CropCategory.Special,
        _ => CropCategory.Fruit,
    };
}

public sealed class RecipeInput
{
    public string CropId { get; set; } = "";
    public int Count { get; set; } = 1;
    public int MinQuality { get; set; } = 1;
}

public sealed class RecipeOutput
{
    public string CropId { get; set; } = "";
    public int Count { get; set; } = 1;
}

public sealed class RecipeDef
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "fixed";
    public string Name { get; set; } = "";
    public List<RecipeInput> Inputs { get; set; } = new();
    public RecipeOutput? Output { get; set; }
    public double SuccessRate { get; set; } = 1.0;
    public int CoinCost { get; set; }
    /// <summary>false = 刻意設計的跨階合成，跳過「輸出=輸入最高階+1」檢查。</summary>
    public bool RarityCheck { get; set; } = true;

    public bool IsFixed => Type == "fixed";
}

public sealed class MutationRule
{
    public int FromRarity { get; set; }
    public int ToRarity { get; set; }
    public double Chance { get; set; }
    public int CoinCost { get; set; }
}

public sealed class MutationDef
{
    public string Description { get; set; } = "";
    public List<MutationRule> Rules { get; set; } = new();
}

public sealed class RecipesFile
{
    public int Version { get; set; } = 1;
    public List<RecipeDef> Recipes { get; set; } = new();
    public MutationDef? Mutation { get; set; }
}

public sealed class ItemDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public string Type { get; set; } = "misc";   // seed | fertilizer | tool | misc
    public int Price { get; set; }
    public string EffectKind { get; set; } = ""; // quality | growthSpeed | waterRange | yieldBonus | storage | concertJoy
    public double EffectValue { get; set; }
    public string ExtraEffectKind { get; set; } = "";
    public double ExtraEffectValue { get; set; }
}

public sealed class ItemsFile
{
    public int Version { get; set; } = 1;
    public List<ItemDef> Items { get; set; } = new();
}

public sealed class TrackDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string RoleHint { get; set; } = "fruit";
    public double Gain { get; set; } = 1.0;
}

public sealed class SequencerDef
{
    public int BeatsPerBar { get; set; } = 4;
    public int DefaultBars { get; set; } = 2;
    public int MaxTracks { get; set; } = 4;
    public int MaxNotesPerTrack { get; set; } = 64;
}

public sealed class QualityTimbreBonus
{
    public int Quality { get; set; }
    public double Brightness { get; set; }
    public double Gain { get; set; }
}

public sealed class SongScoringDef
{
    public int LengthSweetSpotBars { get; set; } = 4;
    public double RarityWeightPerNote { get; set; } = 0.6;
    public double VarietyWeight { get; set; } = 0.4;
    public double ScaleMatchBonus { get; set; } = 0.15;
}

public sealed class ShowRarityWeight
{
    public int MinRarity { get; set; } = 1;
    public double Attract { get; set; } = 1;
}

public sealed class MusicRulesDef
{
    public int Version { get; set; } = 1;
    public int SampleRate { get; set; } = 44100;
    public int DefaultBpm { get; set; } = 100;
    public int MaxSongBars { get; set; } = 8;
    public List<int> ScaleSemitones { get; set; } = new() { 0, 2, 4, 7, 9 };
    public Dictionary<string, List<int>> CategoryRanges { get; set; } = new();
    public SequencerDef Sequencer { get; set; } = new();
    public List<TrackDef> Tracks { get; set; } = new();
    public List<QualityTimbreBonus> QualityTimbreBonus { get; set; } = new();
    public SongScoringDef SongScoring { get; set; } = new();
    public List<ShowRarityWeight> ShowRarityWeights { get; set; } = new();
}

public sealed class VillagerDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public List<string> LikesCategories { get; set; } = new();
    public string FavoriteCropId { get; set; } = "";
    public int ArriveReputation { get; set; }
    public int MinShowRarity { get; set; } = 1;
    public string Color { get; set; } = "#CCCCCC";
    public string DialogueIntro { get; set; } = "";
    public string DialogueLike { get; set; } = "";
}

public sealed class VillagersFile
{
    public int Version { get; set; } = 1;
    public List<VillagerDef> Villagers { get; set; } = new();
}

public sealed class VenueDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public int Capacity { get; set; } = 30;
    public int UnlockReputation { get; set; }
    public int RentCost { get; set; }
    public double BaseJoy { get; set; } = 1.0;
    public string Color { get; set; } = "#88CC44";
}

public sealed class TicketTypeDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public int BasePrice { get; set; } = 10;
    public int PriceFloor { get; set; } = 5;
    public int PriceCeil { get; set; } = 50;
    public double JoyMultiplier { get; set; } = 1.0;
    public string RequiresItemTag { get; set; } = "";
}

public sealed class AttendanceFormulaDef
{
    public string Description { get; set; } = "";
    public int BaseDraw { get; set; } = 8;
    public double PriceElasticity { get; set; } = 0.6;
    public double PosterBonusMax { get; set; } = 0.2;
    public double SloganBonusMax { get; set; } = 0.1;
}

public sealed class VenuesFile
{
    public int Version { get; set; } = 1;
    public List<VenueDef> Venues { get; set; } = new();
    public List<TicketTypeDef> TicketTypes { get; set; } = new();
    public AttendanceFormulaDef AttendanceFormula { get; set; } = new();
}

public sealed class CropsFile
{
    public int Version { get; set; } = 1;
    public List<CropDef> Crops { get; set; } = new();
}

/// <summary>資料驗證結果。</summary>
public sealed class ValidationResult
{
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
    public Dictionary<string, int> Counts { get; } = new();
    public bool IsValid => Errors.Count == 0;

    public void Err(string msg) => Errors.Add(msg);
    public void Warn(string msg) => Warnings.Add(msg);
}

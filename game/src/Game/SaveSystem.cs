using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace HappyFarm.Game;

/// <summary>存檔的序列化容器（與 GameState 分離，保留版本欄位供日後遷移）。</summary>
public sealed class SaveData
{
    public int Version { get; set; } = CurrentVersion;
    public const int CurrentVersion = 1;
    public DateTime SavedAtUtc { get; set; }
    public int Coins { get; set; }
    public int Reputation { get; set; }
    public Dictionary<string, int> Inventory { get; set; } = new();

    [JsonIgnore]
    public static JsonSerializerOptions Options { get; } = new() { WriteIndented = true };

    public static SaveData FromState(GameState s) => new()
    {
        SavedAtUtc = DateTime.UtcNow,
        Coins = s.Coins,
        Reputation = s.Reputation,
        Inventory = new Dictionary<string, int>(s.Inventory),
    };

    public void ApplyTo(GameState s)
    {
        s.Coins = Coins;
        s.Reputation = Reputation;
        s.Inventory.Clear();
        foreach (var (k, v) in Inventory) s.Inventory[k] = v;
    }
}

/// <summary>JSON 存檔系統。M0 提供介面與實作；田塊/歌曲存檔欄位在 M1/M3 擴充。</summary>
public static class SaveSystem
{
    public const string DefaultPath = "user://save_slot1.json";

    public static bool Save(GameState state, string path = DefaultPath)
    {
        try
        {
            var json = JsonSerializer.Serialize(SaveData.FromState(state), SaveData.Options);
            using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
            if (f == null) return false;
            f.StoreString(json);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static GameState? Load(GameState state, string path = DefaultPath)
    {
        if (!Godot.FileAccess.FileExists(path)) return null;
        try
        {
            using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            if (f == null) return null;
            var data = JsonSerializer.Deserialize<SaveData>(f.GetAsText());
            if (data == null) return null;
            if (data.Version > SaveData.CurrentVersion)
            {
                EventBus.Log($"存檔版本 {data.Version} 高於遊戲支援版本 {SaveData.CurrentVersion}，拒絕載入");
                return null;
            }
            data.ApplyTo(state);
            return state;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

using System.Collections.Generic;

namespace HappyFarm.Game;

/// <summary>
/// 遊戲狀態的單一真相源。M0 只實裝經濟與背包雛形；
/// 田塊（PlotState）與歌曲（SongDef）將分別在 M1、M3 接入。
/// </summary>
public sealed class GameState
{
    public int Coins { get; set; } = 100;
    public int Reputation { get; set; }
    /// <summary>背包：key = "{cropId}:{quality}"（品質 1 銅 / 2 銀 / 3 金）。</summary>
    public Dictionary<string, int> Inventory { get; } = new();

    public static string StackKey(string cropId, int quality = 1) => $"{cropId}:{quality}";

    public void AddCoins(int amount)
    {
        Coins += amount;
        EventBus.RaiseCoinsChanged(Coins);
    }

    public bool TrySpendCoins(int amount)
    {
        if (Coins < amount) return false;
        AddCoins(-amount);
        return true;
    }

    public void AddCrop(string cropId, int quality, int count = 1)
    {
        var key = StackKey(cropId, quality);
        Inventory[key] = Inventory.GetValueOrDefault(key) + count;
    }

    public bool TryRemoveCrop(string cropId, int quality, int count = 1)
    {
        var key = StackKey(cropId, quality);
        if (!Inventory.TryGetValue(key, out var have) || have < count) return false;
        if (have == count) Inventory.Remove(key);
        else Inventory[key] = have - count;
        return true;
    }

    public int CountCrop(string cropId, int quality = 1) => Inventory.GetValueOrDefault(StackKey(cropId, quality));
}

using System;

namespace HappyFarm.Game;

/// <summary>
/// 全域事件总线：系統間以事件解耦（資料層 → UI/玩法層單向通知）。
/// M0 先定義核心事件；後續里程碑在此擴充（CropHarvested、SongCompleted、ConcertEnded…）。
/// </summary>
public static class EventBus
{
    public static event Action<string>? LogLine;
    public static event Action<int, int>? TileClicked;
    public static event Action<int>? CoinsChanged;
    public static event Action<int>? ReputationChanged;

    public static void Log(string message) => LogLine?.Invoke(message);
    public static void RaiseTileClicked(int x, int z) => TileClicked?.Invoke(x, z);
    public static void RaiseCoinsChanged(int newAmount) => CoinsChanged?.Invoke(newAmount);
    public static void RaiseReputationChanged(int newAmount) => ReputationChanged?.Invoke(newAmount);

    /// <summary>切換里程碑階段時清除訂閱，避免場景重載後的殭屍訂閱。</summary>
    public static void Reset()
    {
        LogLine = null;
        TileClicked = null;
        CoinsChanged = null;
        ReputationChanged = null;
    }
}

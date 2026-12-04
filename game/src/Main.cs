using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HappyFarm.Data;
using HappyFarm.Game;

namespace HappyFarm;

/// <summary>
/// M0 入口：以程式構建 2.5D 佔位場景（固定斜 45° 相機 + 3×3 田塊 + Billboard 作物貼片），
/// 並提供資料驗證面板與最小互動示範（點擊田塊 → EventBus → 金幣/日誌）。
/// </summary>
public partial class Main : Node3D
{
    private readonly GameState _state = new();
    private readonly Dictionary<int, string> _tiles = new(); // index -> cropId（空田塊不存在）
    private readonly Random _rng = new();

    private Label _coinsLabel = null!;
    private RichTextLabel _logLabel = null!;
    private readonly List<MeshInstance3D> _cropVisuals = new();

    private static readonly Vector3[] TilePositions =
    {
        new(1, 0, 1), new(3, 0, 1), new(5, 0, 1),
        new(1, 0, 3), new(3, 0, 3), new(5, 0, 3),
        new(1, 0, 5), new(3, 0, 5), new(5, 0, 5),
    };

    public override void _Ready()
    {
        EventBus.Reset();
        EventBus.LogLine += AppendLog;
        EventBus.TileClicked += OnTileClicked;

        BuildWorld();
        BuildHud();

        var result = DataRegistry.LoadAll();
        PrintValidation(result);
        FillDataSummary(result);

        EventBus.Log("菜村首席音樂家 M0：資料架構啟動完成");
        EventBus.Log("點擊田塊示範：空田=種下隨機普通作物，再點=採收換金幣");
    }

    public override void _ExitTree()
    {
        EventBus.LogLine -= AppendLog;
        EventBus.TileClicked -= OnTileClicked;
    }

    // ------------------------------------------------------------------
    // 3D 世界（固定相機 2.5D）
    // ------------------------------------------------------------------

    private void BuildWorld()
    {
        var camera = new Camera3D { Position = new Vector3(8.5f, 8.0f, 8.5f), Far = 200 };
        AddChild(camera);
        camera.LookAt(new Vector3(3, 0, 3), Vector3.Up);

        var sun = new DirectionalLight3D
        {
            ShadowEnabled = true,
            LightEnergy = 1.1f,
        };
        sun.RotateX(Mathf.DegToRad(-55));
        sun.RotateY(Mathf.DegToRad(35));
        AddChild(sun);

        var ground = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(26, 26) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#5F8F4E") },
        };
        AddChild(ground);

        var soilMat = new StandardMaterial3D { AlbedoColor = new Color("#6B4A32") };
        for (int i = 0; i < TilePositions.Length; i++)
        {
            var pos = TilePositions[i];

            var soil = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(1.8f, 0.3f, 1.8f) },
                Position = pos + Vector3.Up * 0.15f,
                MaterialOverride = soilMat,
            };
            AddChild(soil);

            // 作物 Billboard：2D 貼片直立在 3D 空間，繞 Y 軸面向相機
            var cropMat = new StandardMaterial3D
            {
                AlbedoColor = new Color("#88CC44"),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            var crop = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(1.1f, 1.5f) },
                Position = pos + Vector3.Up * 1.0f,
                MaterialOverride = cropMat,
                Visible = false,
            };
            AddChild(crop);
            _cropVisuals.Add(crop);

            var body = new StaticBody3D { Position = pos };
            var col = new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(1.9f, 2.2f, 1.9f) },
                Position = Vector3.Up * 1.0f,
            };
            body.AddChild(col);
            AddChild(body);

            int index = i;
            body.InputEvent += (_, ev, _, _, _) =>
            {
                if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    EventBus.RaiseTileClicked(index % 3, index / 3);
            };
        }
    }

    // ------------------------------------------------------------------
    // HUD（驗證面板）
    // ------------------------------------------------------------------

    private void BuildHud()
    {
        var layer = new CanvasLayer();
        AddChild(layer);

        var panel = new PanelContainer();
        panel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        panel.Position = new Vector2(16, 16);
        panel.CustomMinimumSize = new Vector2(460, 0);
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.08f, 0.05f, 0.88f),
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
            ContentMarginLeft = 14, ContentMarginRight = 14,
            ContentMarginTop = 10, ContentMarginBottom = 10,
        };
        panel.AddThemeStyleboxOverride("panel", style);
        layer.AddChild(panel);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 6);
        panel.AddChild(vbox);

        vbox.AddChild(new Label { Text = "菜村首席音樂家 — M0 資料架構驗證" });
        vbox.AddThemeFontSizeOverride("font_size", 18);

        var dataLabel = new Label { Text = "資料表載入中…", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        dataLabel.Name = "DataSummary";
        vbox.AddChild(dataLabel);

        _coinsLabel = new Label { Text = $"金幣：{_state.Coins}    聲望：{_state.Reputation}" };
        _coinsLabel.Name = "Coins";
        vbox.AddChild(_coinsLabel);

        _logLabel = new RichTextLabel
        {
            BbcodeEnabled = true,
            ScrollFollowing = true,
            CustomMinimumSize = new Vector2(430, 150),
        };
        vbox.AddChild(_logLabel);

        var buttons = new HBoxContainer();
        vbox.AddChild(buttons);
        var saveBtn = new Button { Text = "存檔" };
        saveBtn.Pressed += () =>
        {
            bool ok = SaveSystem.Save(_state);
            EventBus.Log(ok ? "存檔成功 → user://save_slot1.json" : "存檔失敗");
        };
        var loadBtn = new Button { Text = "載入" };
        loadBtn.Pressed += () =>
        {
            var loaded = SaveSystem.Load(_state);
            EventBus.Log(loaded != null ? $"載入成功：金幣 {loaded.Coins}" : "無存檔或版本不符");
            UpdateCoins();
        };
        buttons.AddChild(saveBtn);
        buttons.AddChild(loadBtn);
    }

    private void FillDataSummary(ValidationResult r)
    {
        var counts = string.Join(" / ", r.Counts.Select(kv => $"{kv.Key}={kv.Value}"));
        var label = GetNodeOrNull<Label>("CanvasLayer/PanelContainer/VBoxContainer/DataSummary");
        string text = r.IsValid
            ? $"✓ 資料驗證通過：{counts}"
            : $"✗ 資料驗證失敗（{r.Errors.Count} 錯誤）：\n{string.Join("\n", r.Errors.Take(5))}";
        if (r.Warnings.Count > 0)
            text += $"\n⚠ 警告 {r.Warnings.Count} 則（詳見輸出）";
        if (label != null) label.Text = text;
    }

    private void PrintValidation(ValidationResult r)
    {
        GD.Print($"[HappyFarm] DATA LOAD: valid={r.IsValid} errors={r.Errors.Count} warnings={r.Warnings.Count}");
        foreach (var (k, v) in r.Counts) GD.Print($"[HappyFarm]   count {k} = {v}");
        foreach (var e in r.Errors) GD.PrintErr($"[HappyFarm]   ERROR: {e}");
        foreach (var w in r.Warnings) GD.Print($"[HappyFarm]   WARN: {w}");
        GD.Print("[HappyFarm] BOOT OK");
    }

    // ------------------------------------------------------------------
    // 互動示範：種 / 收
    // ------------------------------------------------------------------

    private void OnTileClicked(int x, int z)
    {
        int index = z * 3 + x;
        if (index < 0 || index >= TilePositions.Length) return;

        if (!_tiles.TryGetValue(index, out var cropId))
        {
            var pool = DataRegistry.Crops.Values.Where(c => c.Rarity == 1).ToList();
            if (pool.Count == 0) { EventBus.Log("資料表沒有稀有度 1 作物，無法示範種植"); return; }
            var crop = pool[_rng.Next(pool.Count)];
            _tiles[index] = crop.Id;
            var visual = _cropVisuals[index];
            visual.Visible = true;
            if (visual.MaterialOverride is StandardMaterial3D mat)
                mat.AlbedoColor = new Color(crop.Color);
            EventBus.Log($"田塊({x},{z}) 種下「{crop.Name}」(grow={crop.GrowSeconds}s)");
        }
        else
        {
            var crop = DataRegistry.Crops[cropId];
            _tiles.Remove(index);
            _cropVisuals[index].Visible = false;
            int coins = crop.BasePrice;
            _state.AddCoins(coins);
            _state.AddCrop(crop.Id, 1);
            EventBus.Log($"採收「{crop.Name}」→ +{coins} 金幣（庫存 {crop.Id}:x{_state.CountCrop(crop.Id)}）");
        }
    }

    private void UpdateCoins() =>
        _coinsLabel.Text = $"金幣：{_state.Coins}    聲望：{_state.Reputation}";

    private void AppendLog(string line)
    {
        UpdateCoins();
        _logLabel.AddText(line + "\n");
    }
}

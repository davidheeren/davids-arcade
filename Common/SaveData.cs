using System.Linq;
using Godot;

public class SaveData
{
    public int Version { get; set; } = 1;
    public BananasGameData BananasData { get; set; } = new();
    public SettingsData Settings { get; set; } = new();
}

public class BananasGameData
{
    public const int LevelCount = 5;
    public BananasLevelData[] Levels { get; set; } =
        Enumerable.Range(0, LevelCount).Select(_ => new BananasLevelData()).ToArray();
    public int CurrentLevel { get; set; } = new();
}

public class BananasLevelData
{
    public bool GotBanana { get; set; }
    public bool Finished { get; set; }
    public Vector2 Spawn { get; set; }
    public int Lives { get; set; }
}

public class SettingsData
{
    public float MusicVolume { get; set; } = 0.8f;
}

public class SaveData
{
    public int Version { get; set; } = 1;
    public BananasGameData BananasData { get; set; } = new();
    public SettingsData Settings { get; set; } = new();
}

public class BananasGameData
{
    public BananasLevelData Level1 { get; set; } = new();
    public int CurrentLevel { get; set; } = new();
}

public class BananasLevelData
{
    public bool GotBanana { get; set; }
}

public class SettingsData
{
    public float MusicVolume { get; set; } = 0.8f;
}

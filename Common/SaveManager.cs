using System.Text.Json;
using Godot;

public static class SaveManager
{
    const string Path = "user://save.json";
    static readonly JsonSerializerOptions Opts = new() { WriteIndented = true, IncludeFields = true }; // fields needed for Godot structs (Vector2.X/Y)

    // lazy load
    public static SaveData Data
    {
        get
        {
            if (_data == null)
                Load();
            return _data;
        }
        set => _data = value;
    }
    private static SaveData _data;

    public static void Save()
    {
        using FileAccess f = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        f.StoreString(JsonSerializer.Serialize(Data, Opts));
    }

    public static void Load()
    {
        if (!FileAccess.FileExists(Path))
        {
            Data = new();
            return;
        }
        using FileAccess f = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
        try
        {
            Data = JsonSerializer.Deserialize<SaveData>(f.GetAsText(), Opts) ?? new();
        }
        catch (JsonException)
        {
            Data = new();
        }
    }
}

using System.Collections.Generic;
using Godot;
using Godot.Collections;

/// Imports a PyxelEdit-style tilemap JSON
/// ({tilewidth, tileheight, tileswide, tileshigh, layers: [{name, tiles: [{x, y, tile}]}]})
/// as one TileMapLayer child per layer. Add this node to a scene, set the fields,
/// then press "Import Tilemap" in the inspector. Re-importing replaces the old layers.
[Tool]
[GlobalClass]
public partial class PyxelEditTilemapImporter : Node2D
{
	[Export(PropertyHint.File, "*.json")] public string TilemapJsonPath { get; set; } = "";
	[Export] public TileSet TileSet { get; set; }
	/// Atlas source in the TileSet; tile index N maps to atlas coords (N % columns, N / columns).
	[Export] public int AtlasSourceId { get; set; } = 0;
	/// PyxelEdit lists its top layer first; flowlab-to-pyxel.jq lists the bottom layer first.
	[Export] public bool FirstLayerIsTop { get; set; } = false;

	[ExportToolButton("Import Tilemap")]
	public Callable ImportButton => Callable.From(Import);

	private void Import()
	{
		var json = LoadJson(TilemapJsonPath);
		if (json != null)
			DrawTilemapFromJson(json);
	}

	private static Dictionary LoadJson(string path)
	{
		if (!FileAccess.FileExists(path))
		{
			GD.PushError($"Tilemap JSON not found: '{path}'");
			return null;
		}
		var parsed = Json.ParseString(FileAccess.GetFileAsString(path));
		if (parsed.VariantType != Variant.Type.Dictionary)
		{
			GD.PushError($"Error reading JSON at '{path}'");
			return null;
		}
		return parsed.AsGodotDictionary();
	}

	private void DrawTilemapFromJson(Dictionary json)
	{
		if (TileSet == null || !TileSet.HasSource(AtlasSourceId)
			|| TileSet.GetSource(AtlasSourceId) is not TileSetAtlasSource atlas)
		{
			GD.PushError($"Assign a TileSet with an atlas source id {AtlasSourceId}.");
			return;
		}
		int columns = atlas.GetAtlasGridSize().X;

		var layers = json["layers"].AsGodotArray();
		var cellSize = new Vector2I(json["tilewidth"].AsInt32(), json["tileheight"].AsInt32());
		var mapSize = new Vector2I(json["tileswide"].AsInt32(), json["tileshigh"].AsInt32());
		GD.Print($"Loading Tilemap: num_layers={layers.Count}, cell_size={cellSize}, map_size={mapSize}");
		if (cellSize != TileSet.TileSize)
			GD.PushWarning($"JSON tile size {cellSize} != TileSet tile size {TileSet.TileSize}");

		// remove layers from a previous import
		foreach (Node child in GetChildren())
		{
			if (child is TileMapLayer)
			{
				RemoveChild(child);
				child.QueueFree();
			}
		}

		var maps = new List<TileMapLayer>();
		int missing = 0;
		foreach (Variant layerVar in layers)
		{
			var layer = layerVar.AsGodotDictionary();
			var tm = new TileMapLayer { TileSet = TileSet, Name = layer["name"].AsString() };
			foreach (Variant tileVar in layer["tiles"].AsGodotArray())
			{
				var t = tileVar.AsGodotDictionary();
				int tile = t["tile"].AsInt32();
				if (tile < 0)
					continue; // PyxelEdit: -1 = empty cell
				var atlasCoords = new Vector2I(tile % columns, tile / columns);
				if (!atlas.HasTile(atlasCoords))
				{
					missing++;
					continue;
				}
				tm.SetCell(new Vector2I(t["x"].AsInt32(), t["y"].AsInt32()), AtlasSourceId, atlasCoords);
			}
			maps.Add(tm);
		}
		if (missing > 0)
			GD.PushWarning($"{missing} cells skipped: their tile index has no tile in the atlas.");

		if (FirstLayerIsTop)
			maps.Reverse(); // later children draw on top
		var owner = Owner ?? this; // owner = edited scene root, so the layers get saved
		foreach (var tm in maps)
		{
			AddChild(tm);
			tm.Owner = owner;
		}
	}
}

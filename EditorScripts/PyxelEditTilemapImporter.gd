@tool
class_name PyxelEditTilemapImporter
extends Node2D
# souce: https://gist.github.com/omardelarosa/c576329e1481351f40d1901e80ba227f

@export_file("*.json") var tilemap_json_path: String
@export var tile_set: TileSet
@export_tool_button("Import Tilemap") var import_button = _run

func load_json(filepath):
	var file_text = FileAccess.get_file_as_string(filepath)
	var result_json = JSON.parse_string(file_text)
	if result_json != null:
		return result_json
	else:
		print("Error reading JSON at " + filepath)
		return {}

func draw_tilemap_from_json(json):
	if not Engine.is_editor_hint():
		return
	# Looked up at runtime so the script still parses in exported builds (no EditorInterface there).
	var scene_root: Node = Engine.get_singleton("EditorInterface").get_edited_scene_root()

	var mapMeta = {
		'num_layers': len(json.layers),
		'cell_size': Vector2(json.tilewidth, json.tileheight),
	}
	print("Loading Tilemap: ")
	print(mapMeta)

	var maps = []
	var tilemapsParent = Node2D.new()
	tilemapsParent.set_name("PyxelEditTilemaps")
	scene_root.add_child(tilemapsParent)
	tilemapsParent.set_owner(scene_root)

	for l in json.layers:
		var tm = TileMapLayer.new() # Instantiate tilemap node
		tm.tile_set = tile_set
		tm.set_name(l.name) # name node after PyxelEdit Layer
		for pos in l.tiles:
			# tm.set_cell(pos.x, pos.y, pos.tile)
			var tile := int(pos.tile)  # JSON numbers come in as floats
			var columns: int = tile_set.get_source(0).get_atlas_grid_size().x  # 10 for Placeholder.png
			@warning_ignore("integer_division")
			tm.set_cell(Vector2i(int(pos.x), int(pos.y)), 0, Vector2i(tile % columns, tile / columns))
		maps.append(tm)
	
	for tm in maps:
		tilemapsParent.add_child(tm)
		tm.set_owner(scene_root)


# Called when the node enters the scene tree for the first time.
func _run():
	var json = load_json(tilemap_json_path)
	draw_tilemap_from_json(json)

# Convert a Flowlab level (flowlab.io/entity/for_level_extended/<level-id>)
# into PyxelEdit's tilemap JSON shape:
#   {tileswide, tileshigh, tilewidth, tileheight, layers: [{name, tiles: [{x, y, tile}]}]}
#
# usage: jq --slurpfile g GameData.json -f flowlab-to-pyxel.jq LevelN.json
#
# tile  = index of the object type in GameData's .game.entity_classes (same in every level)
# layer = one layer per Flowlab layer; objects stacked in the same cell on the same
#         layer spill into extra layers (Layer1_1, Layer1_2, ...)
# x, y  = Flowlab grid coordinates, unchanged (y can be negative)

($g[0].game) as $game
| ($game.entity_classes | to_entries
   | map({key: (.value.id | tostring), value: {tile: .key, layer: .value.layer}})
   | from_entries) as $cls
| [.entities[] | $cls[.entity_class_id | tostring] as $c
   | {x: .grid_pos_x, y: .grid_pos_y, tile: $c.tile, layer: $c.layer}] as $t
| ([$t | group_by([.layer, .x, .y])[] | to_entries[] | .value + {sub: .key}]) as $placed
| {
    tileswide: (if $t == [] then 0 else ($t | map(.x) | max) - ($t | map(.x) | min) + 1 end),
    tileshigh: (if $t == [] then 0 else ($t | map(.y) | max) - ($t | map(.y) | min) + 1 end),
    tilewidth: $game.gridSize,
    tileheight: $game.gridSize,
    layers: ($placed | group_by([.layer, .sub]) | map({
      name: ("Layer\(.[0].layer)" + (if .[0].sub > 0 then "_\(.[0].sub)" else "" end)),
      tiles: map({x, y, tile})
    }))
  }

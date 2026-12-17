#!/usr/bin/env python3

import sys
import json
from pathlib import Path

if len(sys.argv) < 4:
    print("flowlab-to-pyxel.py <gamedata-path> <level-path> <output-path>")
    sys.exit(1)

gamedata_path = Path(sys.argv[1])
if not gamedata_path.is_file():
    print("gamedata path is not a valid file")
    sys.exit(1)

level_path = Path(sys.argv[2])
if not level_path.is_file():
    print("level path is not a valid file")
    sys.exit(1)

with gamedata_path.open("r") as gamedata_file:
    gamedata_json = json.load(gamedata_file)
with level_path.open("r") as level_file:
    level_json = json.load(level_file)

result = {}
result["tilewidth"] = 32
result["tileheight"] = 32
result["layers"] = []

entities = {}

for i, entity in enumerate(gamedata_json["game"]["entity_classes"]):
    # map entity names to tile ids
    layer_name = f"Layer{entity['layer']}"
    entities[entity["id"]] = {
        "tile": i,
        "name": entity["name"].strip(),
        "layer": layer_name,
    }

for block in level_json["entities"]:
    entity = entities[block["entity_class_id"]]

    # initialize or get layer dict
    layer = None
    for lay in result["layers"]:
        if lay.get("name", "") == entity["layer"]:
            layer = lay
            break
    if layer is None:
        layer = {"name": entity["layer"], "tiles": []}
        result["layers"].append(layer)

    # tile positions
    layer["tiles"].append({
        "tile": entity["tile"],
        "name": entity["name"],
        "x": block["grid_pos_x"],
        "y": block["grid_pos_y"],
    })

result["layers"].sort(key=lambda l: l["name"])
result_json = json.dumps(result)

with open(sys.argv[3], "w") as file:
    file.write(result_json)

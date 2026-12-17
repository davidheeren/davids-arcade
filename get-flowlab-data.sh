#!/usr/bin/env bash

# unfortunately we curl does not work here due to cloudflare

set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

dir="${1:-}"
gameid="${2:-}"

if [[ -z "$dir" || -z "$gameid" ]]; then
    echo "get-flowlab-data <output-dir> <game-id>"
    exit
fi

links_path="$dir/Links.txt"
gamedata_path="$dir/GameData.json"
gamedata_url="https://flowlab.io/game/fetch/$gameid"

echo "$gamedata_url" > "$links_path"
read -p "Please download '$gamedata_url' to '$gamedata_path'..."

# tile index -> object type legend, shared by every level
jq '.game.entity_classes | to_entries | map({
        tile: .key,
        id: .value.id,
        name: (.value.name | sub("\\s+$"; "")),
        layer: .value.layer,
        solid: .value.solid
    })' "$gamedata_path" > "$dir/Tiles.json"

levelids="$(jq -r '.game.levels[].id' "$gamedata_path")"

level_base_url="https://flowlab.io/entity/for_level_extended"
level=1
for lid in $levelids; do
    level_path="$dir/Level$level.json"
    echo "$level_base_url/$lid" >> "$links_path"
    read -p "Please download '$level_base_url/$lid' to '$level_path'..."

    jq --slurpfile g "$gamedata_path" -f "$script_dir/flowlab-to-pyxel.jq" "$level_path" > "$dir/Level$level.pyxel.json"

    level=$((level + 1))
done

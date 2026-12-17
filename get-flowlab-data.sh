#!/usr/bin/env bash

# unfortunately we curl does not work here due to cloudflare

set -euo pipefail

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

levelids="$(cat "$gamedata_path" | jq -r '.game.levels[].id')"

level_base_url="https://flowlab.io/entity/for_level_extended"
level=1
for lid in $levelids; do
    echo "$level_base_url/$lid" >> "$links_path"
    read -p "Please download '$level_base_url/$lid' to '$dir/level$Level.json'..."
    ((level++))
done

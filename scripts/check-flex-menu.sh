#!/usr/bin/env bash
# Ejecuta las escenas de producción sin abrir Main.cs, iniciar sesión ni compilar el cliente.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
src="$root/src/Arcana.Client"
godot=${GODOT:-godot}
out=${1:-"$root/artifacts/menu"}
mkdir -p -- "$out"
out=$(cd -- "$out" && pwd)
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
mkdir -p "$work"/Assets/{Wizards,CapturePoints,UI}
cp -R "$src/Menus" "$work/"
cp "$src"/Assets/Wizards/*.png* "$work/Assets/Wizards/"
cp "$src"/Assets/CapturePoints/*.png "$work/Assets/CapturePoints/"
cp "$src"/Assets/UI/tutorial-glove.svg "$work/Assets/UI/"
cp "$root/scripts/check-flex-menu.gd" "$work/"
# Misma presentación canvas_items que el cliente. Se excluyen .NET y los plugins de exportación.
{
    echo 'config_version=5'
    sed -n '/^\[display\]/,/^\[dotnet\]/ { /^\[dotnet\]/!p; }' "$src/project.godot"
    sed -n '/^\[rendering\]/,/^\[editor_plugins\]/ { /^\[editor_plugins\]/!p; }' "$src/project.godot"
} > "$work/project.godot"
"$godot" --headless --path "$work" --import
"$godot" --path "$work" --audio-driver Dummy --script res://check-flex-menu.gd -- "$out"

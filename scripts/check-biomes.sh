#!/usr/bin/env bash
# Usa el cliente .NET ya preparado y una pantalla real o Xvfb. No exporta el juego.
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
client="${ARCANA_CLIENT_DIR:-$root/src/Arcana.Client}"
out="${1:-$root/artifacts/biomas}"
mode="${2:-mobile}"
case "$mode" in
    mobile)  args=(--mobile --smoke-viewport=800x450) ;;
    desktop) args=(--smoke-viewport=1280x720) ;;
    *) echo "Usa mobile o desktop." >&2; exit 2 ;;
esac
mkdir -p "$out"
out="$(cd "$out" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
export XDG_DATA_HOME="$work/profile"
log="$out/biomas.log"
timeout 480 "${GODOT:-godot}" --audio-driver Dummy --path "$client" --script "$root/scripts/check-biome-projection.gd" -- \
    --survival-biomes-smoke "${args[@]}" "--survival-biome-captures=$work/png" 2>&1 | tee "$log"
if grep -Eq 'ERROR:|SMOKE_FAILED|Exception' "$log"; then exit 1; fi
grep -q '^SURVIVAL_BIOMES_SMOKE_OK: 10 ' "$log"
names=(Forest City Ruins Sanctuary Desert Frozen Volcanic Crystal Marsh Fungal)
for i in "${!names[@]}"; do
    name="${names[$i]}"
    test "$(grep -Ec "^LANDSCAPE_OK $i sectors=48 props=[1-9][0-9]* batches=([1-9]|[1-3][0-9]|4[0-8])$" "$log")" -eq 1
    grep -Eq "^PROJECTION $i vertices=[1-9][0-9]* hits=0$" "$log"
    grep -q "^SURVIVAL_BIOME_OK: $name " "$log"
    test -s "$work/png/$name.png"
done
cp "$work"/png/*.png "$out/"
echo "Verificados 10 biomas ($mode). Capturas en $out"

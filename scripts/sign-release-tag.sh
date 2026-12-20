#!/usr/bin/env bash
# Usa el mismo certificado permanente de la APK, solo dentro del runner.
# El formato SSH de Git separa la firma del tag de la firma del paquete Android.
set -euo pipefail
umask 077
tag=${1:?Indicar etiqueta}
commit=${2:?Indicar commit}
[[ "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]]
[[ "$commit" =~ ^[0-9a-f]{40,64}$ ]]
test "$(git rev-parse HEAD)" = "$commit"
test "$tag" = "v$(tr -d '\r\n' < VERSION)"
for key in ARCANA_KEYSTORE_BASE64 ARCANA_KEYSTORE_PASSWORD ARCANA_KEY_ALIAS ARCANA_KEY_PASSWORD; do
    test -n "${!key}" || { echo "::error::Falta el secreto $key"; exit 1; }
done
d=$(mktemp -d)
trap 'rm -rf "$d"' EXIT
printf '%s' "$ARCANA_KEYSTORE_BASE64" | base64 -d > "$d/release.jks"
# Conversión temporal; no se suben ni registran claves privadas o contraseñas.
export ARCANA_TAG_P12_PASSWORD
ARCANA_TAG_P12_PASSWORD=$(openssl rand -hex 32)
keytool -importkeystore -srckeystore "$d/release.jks" \
    -srcstorepass:env ARCANA_KEYSTORE_PASSWORD -srckeypass:env ARCANA_KEY_PASSWORD \
    -srcalias "$ARCANA_KEY_ALIAS" -destkeystore "$d/release.p12" -deststoretype PKCS12 \
    -deststorepass:env ARCANA_TAG_P12_PASSWORD -noprompt >/dev/null
openssl pkcs12 -in "$d/release.p12" -passin env:ARCANA_TAG_P12_PASSWORD -nocerts -nodes |
    openssl pkey -traditional -out "$d/key"
chmod 600 "$d/key"
ssh-keygen -y -f "$d/key" > "$d/key.pub"
python3 - "$d/key.pub" <<'PYKEY'
import sys
from pathlib import Path
sys.path.insert(0, "scripts")
from server_security import PERMANENT_SIGNER
if Path(sys.argv[1]).read_text().split()[:2] != PERMANENT_SIGNER.split()[1:3]:
    raise SystemExit("La clave de GitHub no corresponde al certificado permanente fijado.")
PYKEY
git -c user.name="Arcana Arena Release" -c user.email="github-actions[bot]@users.noreply.github.com" \
    -c gpg.format=ssh -c user.signingkey="$d/key" tag -s "$tag" "$commit" -m "Arcana Arena $tag"
python3 scripts/verify-release-tag.py --tag "$tag" --commit "$commit"

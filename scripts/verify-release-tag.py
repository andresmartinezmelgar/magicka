#!/usr/bin/env python3
import argparse
from pathlib import Path
from server_security import verify_tag

p = argparse.ArgumentParser(description="Verificar una etiqueta de release con la lista de firmantes indicada.")
p.add_argument("--repo", type=Path, default=Path.cwd())
p.add_argument("--tag", required=True)
p.add_argument("--signers", type=Path, required=True)
p.add_argument("--commit", required=True)
a = p.parse_args()
if verify_tag(a.repo, a.tag, a.signers) != a.commit:
    raise SystemExit("El tag firmado no coincide con el commit que se va a publicar.")
print("Etiqueta firmada y commit verificados.")

#!/usr/bin/env python3
"""Actualiza solo el supervisor progresivo existente, sin reiniciar contenedores."""
import argparse
import datetime
import fcntl
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import tempfile

from server_security import SIGNERS, trusted_signers, safe_bind, safe_volume, docker_query

STATE = Path("/var/lib/arcana-server-updater")
PROGRAM = Path("/usr/local/lib/arcana-server-updater")
CONFIG = Path("/etc/arcana-server-updater.json")
TIMER = "arcana-server-update.timer"
SERVICE = "arcana-server-update.service"


def run(*args, capture=False, check=True):
    return subprocess.run([str(x) for x in args], check=check, text=True, timeout=30,
                          capture_output=capture)


def atomic(path, content, mode):
    if path.is_symlink() or path.exists() and (path.stat().st_uid != 0 or not path.is_file()):
        raise RuntimeError("Destino de configuración no regular o no perteneciente a root.")
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as out:
        tmp = Path(out.name)
        try:
            out.write(content); out.flush(); os.fsync(out.fileno())
            os.fchmod(out.fileno(), mode)
            tmp.replace(path)
        finally:
            tmp.unlink(missing_ok=True)


def audit_live(cfg):
    """No imprimir credenciales, montajes ni datos personales de Docker inspect."""
    state = json.loads((STATE / "rolling.json").read_text())
    instances = [state["active"], *state.get("retiring", [])]
    if state.get("pending"):
        raise RuntimeError("Hay una conmutación pendiente. No se toca el actualizador.")
    for item in instances:
        ident = item["container"]
        if not re.fullmatch(r"[a-f0-9]{12,64}", ident):
            raise RuntimeError("Identidad de contenedor inesperada.")
        container = docker_query(["docker", "inspect", ident])[0]
        labels = container["Config"].get("Labels") or {}
        project = labels.get("com.docker.compose.project")
        if not project or not (project == cfg["project"] or re.fullmatch(r"arcana-roll-\d+-\d+-\d+", project)):
            raise RuntimeError("Contenedor no identificado como Arcana.")
        host = container["HostConfig"]
        if host.get("Privileged") or host.get("Devices") or host.get("CapAdd") or host.get("VolumesFrom"):
            raise RuntimeError("El contenedor ya activo utiliza privilegios no previstos. Debe revisarse manualmente.")
        if container["Config"].get("User") not in ("app", "1654", "1654:1654"):
            raise RuntimeError("El contenedor activo no utiliza la identidad de aplicación prevista.")
        seen = set()
        for m in container.get("Mounts", []):
            target = m["Destination"]
            if target in seen:
                raise RuntimeError("Montajes duplicados.")
            seen.add(target)
            if m["Type"] == "bind":
                safe_bind(m["Source"], target, m["RW"] is False)
            elif m["Type"] == "volume":
                safe_volume(m["Name"], target, project, docker_query)
            else:
                raise RuntimeError("Montaje no autorizado; no se modificará el contenedor.")
        if not {"/app/data", "/app/logs"}.issubset(seen):
            raise RuntimeError("No se reconocen los volúmenes del juego.")
    print("Montajes de las generaciones existentes comprobados; no se han leído documentos.")


def install(public_key):
    cfg = json.loads(CONFIG.read_text())
    if cfg.get("schema") == 2 or not cfg.get("rolling_proxy"):
        raise RuntimeError("Este procedimiento es para el actualizador progresivo con Nginx (upstream.conf).")
    # Solo se acepta la clave pública Ed25519 proporcionada expresamente por su dueño.
    key = public_key.read_text().split()
    if len(key) < 2 or key[0] != "ssh-ed25519" or not re.fullmatch(r"[A-Za-z0-9+/]+={0,2}", key[1]):
        raise RuntimeError("Debe proporcionarse la clave PÚBLICA SSH Ed25519.")
    run("ssh-keygen", "-lf", public_key)
    if not PROGRAM.is_dir() or PROGRAM.is_symlink() or PROGRAM.stat().st_uid != 0:
        raise RuntimeError("Directorio del supervisor no reconocido.")
    SIGNERS.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
    if SIGNERS.parent.is_symlink() or SIGNERS.parent.stat().st_uid != 0 or SIGNERS.parent.stat().st_mode & 0o022:
        raise RuntimeError("Directorio de confianza inseguro.")
    content = ("propietario " + " ".join(key[:2]) + "\n").encode()
    if SIGNERS.exists() and SIGNERS.read_bytes() != content:
        raise RuntimeError("Ya existe otra clave de confianza: la rotación debe ser explícita.")
    active_timer = run("systemctl", "is-active", "--quiet", TIMER, check=False).returncode == 0
    run("systemctl", "stop", TIMER)
    try:
        # Nunca interrumpir una compilación o conmutación en curso.
        service_state = run("systemctl", "show", "-p", "ActiveState", "--value", SERVICE, capture=True).stdout.strip()
        if service_state not in ("inactive", "failed"):
            raise RuntimeError("El actualizador está trabajando; repetir cuando termine.")
        with (STATE / "update.lock").open("a") as lock:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
            audit_live(cfg)
            mapping = {"raspberry-auto-update.py": PROGRAM / "update.py",
                       "rolling_deploy.py": PROGRAM / "rolling_deploy.py",
                       "server_security.py": PROGRAM / "server_security.py",
                       "server_release.py": PROGRAM / "server_release.py"}
            backups = Path("/var/backups") / ("arcana-actualizador-" + datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f"))
            backups.mkdir(mode=0o700)
            paths = [*mapping.values(), SIGNERS]
            for path in paths:
                if path.exists():
                    shutil.copy2(path, backups / path.name)
            try:
                for source, target in mapping.items():
                    atomic(target, Path(__file__).with_name(source).read_bytes(), 0o755)
                atomic(SIGNERS, content, 0o600)
                trusted_signers()
                run("/usr/bin/python3", PROGRAM / "update.py", "--help", capture=True)
            except BaseException:
                for path in paths:
                    old = backups / path.name
                    if old.exists():
                        atomic(path, old.read_bytes(), stat.S_IMODE(old.stat().st_mode))
                    else:
                        path.unlink(missing_ok=True)
                raise
            print("Actualizador protegido. Copia privada: " + str(backups))
    finally:
        if active_timer:
            run("systemctl", "start", TIMER)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--public-key", type=Path, help="Clave pública Ed25519 de firma de releases")
    p.add_argument("--audit-only", action="store_true")
    args = p.parse_args()
    if os.geteuid() != 0:
        p.error("Ejecutar con sudo.")
    if args.audit_only:
        audit_live(json.loads(CONFIG.read_text()))
    elif args.public_key:
        install(args.public_key)
    else:
        p.error("Indicar --public-key o --audit-only.")

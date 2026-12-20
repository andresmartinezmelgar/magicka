"""Verificación local de versiones e aislamiento de montajes de Arcana."""
import json
import os
from pathlib import Path
import re
import stat
import subprocess
import tempfile

from server_release import TAG

SIGNERS = Path("/etc/arcana-server-updater/firmantes")
PERMANENT_SIGNER = "arcana-release ssh-rsa AAAAB3NzaC1yc2EAAAADAQABAAABgQDHzwEHAltDGD3dQTyJnJag1kTfSa29SbkrdSOU3ybgojPmBtFDLa6q7YfXGgBmbTiHW20UDExx/Bh86r2dh2fQ8WJPr/1LOmWNgy9XWHhpZsxgnmkEttEQSo+RcnxpxYOxDNi0D4ZQwr2Fis/csi7UfgP+9TlPRo6KwAkZC9Qy1/jpy9m50V4Q4xJ6SbH6L1aC4xcMmFejQGx3Soo8B+WpWL21bvKTWcHxs5fSm/dYuHglHnTvJSJ/5kz/Wa+Z3pZTDA7f2r+XgPlE7f5+hxnP/tchWVsi8l1ZvrcjXshWUQsZcX1kpfo4GLWsrVLq5nd/yx62tFmY0LTZqF1Bg8kbp8j2CpLV/l2Dh1lNZoY6pneIprxhkuuK/Y2V2z6WlS4md+E0eGaWchKYOwDU8Yrmkl3UtsAek6/5f/dYjxMpS89xtHpAi0uNUYlbSEbrpZqFLCWjbvoalk+w6rJKcS/A34hvsy9tMxkq/0Q5Bum+HW9XswvyUg+ufYyhcxClKP8="
SOURCE_URL = "https://github.com/andresmartinezmelgar/magicka.git"
DATA_TARGETS = {"/app/data": "server-data", "/app/logs": "server-logs"}
# Dos archivos exactos de Firebase, nunca un directorio completo.
FIREBASE = {"/run/arcana/firebase.json": "/etc/servidorproyectos/firebase.json",
            "/run/arcana/firebase-config.json": "/etc/servidorproyectos/firebase-config.json"}
SAFE_GIT_ENV = {"PATH": "/usr/bin:/bin", "LANG": "C.UTF-8", "GIT_CONFIG_NOSYSTEM": "1",
                "GIT_CONFIG_GLOBAL": "/dev/null", "GIT_CONFIG_SYSTEM": "/dev/null",
                "GIT_NO_REPLACE_OBJECTS": "1", "GIT_TERMINAL_PROMPT": "0"}


def trusted_signers(path=SIGNERS):
    path = Path(path)
    for p, kind in ((path.parent, stat.S_ISDIR), (path, stat.S_ISREG)):
        try:
            s = p.lstat()
        except OSError:
            raise RuntimeError("Falta configurar la clave pública local de firma de Arcana.") from None
        if not kind(s.st_mode) or s.st_uid != os.geteuid() or s.st_mode & 0o022:
            raise RuntimeError("El almacén de firmas debe pertenecer al administrador y no admitir cambios de terceros.")
    if not path.read_text().strip():
        raise RuntimeError("El almacén de firmas está vacío.")
    return path


def git(repo, *args):
    try:
        return subprocess.run(["/usr/bin/git", "-C", str(repo), "-c", "core.hooksPath=/dev/null", *args],
            env=SAFE_GIT_ENV, stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=300, check=True).stdout.strip()
    except subprocess.CalledProcessError:
        raise RuntimeError("Git rechazó la operación o la firma de la versión; se conserva el servidor actual.") from None


def verify_tag(repo, tag, signers=None):
    # La clave pública está fijada en el código instalado, no se acepta una
    # clave descargada junto con el tag. Un pin local explícito sigue vigente.
    if signers is None:
        if SIGNERS.exists() or SIGNERS.is_symlink():
            return verify_tag(repo, tag, SIGNERS)
        with tempfile.TemporaryDirectory(prefix="arcana-release-trust-") as directory:
            path = Path(directory) / "firmantes"
            path.write_text(PERMANENT_SIGNER + "\n")
            path.chmod(0o600)
            return verify_tag(repo, tag, path)

    if not TAG.fullmatch(tag):
        raise RuntimeError("Etiqueta de versión inválida.")
    trust = trusted_signers(signers)
    ref = "refs/tags/" + tag
    oid = git(repo, "rev-parse", "--verify", ref)
    if git(repo, "cat-file", "-t", oid) != "tag":
        raise RuntimeError("La versión necesita una etiqueta anotada y firmada, no una etiqueta ligera.")
    raw = git(repo, "cat-file", "tag", oid)
    headers = raw.split("\n\n", 1)[0].splitlines()
    if len(headers) < 3 or headers[1:3] != ["type commit", "tag " + tag] or not re.fullmatch(r"object [0-9a-f]{40,64}", headers[0]):
        raise RuntimeError("El nombre o el objeto de la etiqueta firmada no coincide.")
    if "\n-----BEGIN SSH SIGNATURE-----\n" not in raw:
        raise RuntimeError("La versión no posee una firma SSH.")
    git(repo, "-c", "gpg.format=ssh", "-c", "gpg.ssh.program=/usr/bin/ssh-keygen",
        "-c", "gpg.ssh.allowedSignersFile=" + str(trust), "-c", "gpg.minTrustLevel=fully",
        "verify-tag", oid)
    return headers[0].split()[1]


def fetch_release(state, tag, signers=None, remote=SOURCE_URL):
    """Un checkout nuevo por intento: no incorporar archivos locales sin firma."""
    if not TAG.fullmatch(tag):
        raise RuntimeError("Etiqueta inválida.")
    tmp = tempfile.TemporaryDirectory(prefix="verified-source-", dir=state)
    checkout = Path(tmp.name)
    try:
        git(checkout, "init", "--template=")
        ref = "refs/tags/" + tag
        git(checkout, "-c", "protocol.file.allow=never" if remote == SOURCE_URL else "protocol.file.allow=always",
            "fetch", "--no-tags", "--depth=1", remote, ref + ":" + ref)
        commit = verify_tag(checkout, tag, signers)
        git(checkout, "checkout", "--detach", commit)
        if (checkout / "VERSION").is_symlink() or (checkout / "VERSION").read_text().strip() != tag[1:]:
            raise RuntimeError("VERSION no coincide con la etiqueta firmada.")
        return tmp, checkout, commit
    except BaseException:
        tmp.cleanup()
        raise


def safe_bind(source, target, read_only):
    if target not in FIREBASE or source != FIREBASE[target] or not read_only:
        raise RuntimeError("Montaje del host no autorizado para el juego.")
    p = Path(source)
    s = p.lstat()
    if p.resolve(strict=True) != p or not stat.S_ISREG(s.st_mode) or s.st_uid != 0 or s.st_mode & 0o022:
        raise RuntimeError("Credencial Firebase no regular o con propietario/permisos inseguros.")


def safe_volume(name, target, project, query, allow_missing=False):
    if target not in DATA_TARGETS or name != project + "_" + DATA_TARGETS[target]:
        raise RuntimeError("El volumen no pertenece al almacenamiento exclusivo de Arcana.")
    result = query(["docker", "volume", "inspect", name])
    if result is None and allow_missing:
        return
    if not isinstance(result, list) or len(result) != 1:
        raise RuntimeError("No se pudo verificar el volumen del juego.")
    v = result[0]
    labels = v.get("Labels") or {}
    if (v.get("Name") != name or v.get("Driver") != "local" or v.get("Options") or
        labels.get("com.docker.compose.project") != project or labels.get("com.docker.compose.volume") != DATA_TARGETS[target]):
        raise RuntimeError("Volumen externo, compartido o con opciones de montaje no permitido.")
    mount = Path(v.get("Mountpoint") or "/")
    # El volumen local estándar tiene .../volumes/<nombre>/_data, nunca un bind del disco familiar.
    if mount.name != "_data" or mount.parent.name != name or mount.parent.parent.name != "volumes" or mount.resolve(strict=True) != mount:
        raise RuntimeError("Ruta de volumen inesperada o enlace simbólico.")


def docker_query(args):
    p = subprocess.run(args, capture_output=True, text=True, timeout=20)
    if p.returncode:
        if "no such volume" in p.stderr.lower():
            return None
        raise RuntimeError("No se pudo inspeccionar Docker.")
    return json.loads(p.stdout)


def validate_compose(config, project, query=docker_query, allow_missing=False):
    """Inspeccionar la configuración efectiva, incluidos overrides locales."""
    if set(config.get("services", {})) != {"server"}:
        raise RuntimeError("El proyecto del juego debe contener únicamente su servidor.")
    server = config["services"]["server"]
    if (server.get("privileged") or server.get("devices") or server.get("device_cgroup_rules") or
        server.get("cap_add") or server.get("volumes_from") or server.get("pid") or server.get("ipc") or
        server.get("userns_mode") == "host" or server.get("use_api_socket") or server.get("configs") or
        server.get("secrets") or server.get("develop") or server.get("post_start") or server.get("pre_stop") or
        server.get("user") not in (None, "", "app", "1654", "1654:1654")):
        raise RuntimeError("El juego solicita privilegios o acceso del host no autorizados.")
    security = server.get("security_opt", [])
    if "ALL" not in server.get("cap_drop", []) or not security or any(x not in ("no-new-privileges:true", "no-new-privileges=true") for x in security):
        raise RuntimeError("Faltan restricciones básicas de privilegios del juego.")
    seen = set()
    for mount in server.get("volumes", []):
        target = mount.get("target")
        if target in seen:
            raise RuntimeError("Destino de montaje duplicado.")
        seen.add(target)
        if mount.get("type") == "bind":
            safe_bind(mount.get("source"), target, mount.get("read_only") is True)
            if (mount.get("bind") or {}).get("propagation", "rprivate") not in ("private", "rprivate"):
                raise RuntimeError("Propagación de montajes no permitida.")
        elif mount.get("type") == "volume":
            key = mount.get("source")
            v = config.get("volumes", {}).get(key) or {}
            name = v.get("name", project + "_" + str(key))
            if key != DATA_TARGETS.get(target) or v.get("external") or v.get("driver_opts") or v.get("driver", "local") != "local":
                raise RuntimeError("Volumen de datos no autorizado.")
            safe_volume(name, target, project, query, allow_missing)
        else:
            raise RuntimeError("Tipo de montaje no autorizado.")
    if not {"/app/data", "/app/logs"}.issubset(seen):
        raise RuntimeError("Faltan los volúmenes exclusivos de datos y registros.")


def validate_template(template, project, query=docker_query):
    seen = set()
    for mount in template.get("Mounts", []):
        target = mount.get("Destination")
        if target in seen:
            raise RuntimeError("Destino de montaje duplicado.")
        seen.add(target)
        if mount.get("Type") == "bind":
            safe_bind(mount.get("Source"), target, mount.get("RW") is False)
        elif mount.get("Type") == "volume":
            safe_volume(mount.get("Name"), target, project, query)
        else:
            raise RuntimeError("Tipo de montaje no autorizado.")
    if not {"/app/data", "/app/logs"}.issubset(seen):
        raise RuntimeError("Faltan los volúmenes exclusivos del juego.")
    if template.get("Config", {}).get("User") not in ("app", "1654", "1654:1654"):
        raise RuntimeError("Usuario del juego inesperado; no se clonará la configuración.")

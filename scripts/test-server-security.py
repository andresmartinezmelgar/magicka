import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch
from server_security import fetch_release, validate_compose, validate_template, verify_tag, safe_volume


class SourceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.repo = self.root / "repo"
        self.repo.mkdir()
        self.trust = self.root / "trust"
        self.trust.mkdir(mode=0o700)
        self.key = self.root / "key"
        self.run_cmd("ssh-keygen", "-q", "-t", "ed25519", "-N", "", "-f", str(self.key))
        self.signers = self.trust / "firmantes"
        self.signers.write_text("test " + self.key.with_suffix(".pub").read_text())
        self.run_cmd("git", "init", "-q")
        self.run_cmd("git", "config", "user.name", "Local test")
        self.run_cmd("git", "config", "user.email", "test@example.invalid")
        self.run_cmd("git", "config", "gpg.format", "ssh")
        self.run_cmd("git", "config", "user.signingkey", str(self.key))
        (self.repo / "VERSION").write_text("1.2.3\n")
        self.run_cmd("git", "add", "VERSION")
        self.run_cmd("git", "commit", "-qm", "test")
        self.run_cmd("git", "tag", "-s", "v1.2.3", "-m", "signed")

    def run_cmd(self, *args):
        return subprocess.check_output(args, cwd=self.repo, text=True, stderr=subprocess.STDOUT).strip()

    def test_signed_tag_and_clean_checkout(self):
        (self.repo / "untrusted").write_text("not committed")
        tmp, source, commit = fetch_release(self.root, "v1.2.3", self.signers, str(self.repo))
        try:
            self.assertEqual(commit, self.run_cmd("git", "rev-parse", "HEAD"))
            self.assertFalse((source / "untrusted").exists())
            self.assertEqual((source / "VERSION").read_text(), "1.2.3\n")
        finally:
            tmp.cleanup()

    def test_builtin_signer_without_extra_local_configuration(self):
        missing = self.trust / "not-installed"
        pinned = "arcana-release " + self.key.with_suffix(".pub").read_text().strip()
        with patch("server_security.SIGNERS", missing), patch("server_security.PERMANENT_SIGNER", pinned):
            self.assertEqual(verify_tag(self.repo, "v1.2.3"), self.run_cmd("git", "rev-parse", "HEAD"))
        with patch("server_security.SIGNERS", missing):
            with self.assertRaises(RuntimeError):
                verify_tag(self.repo, "v1.2.3")

    def test_unsigned_lightweight_tag(self):
        self.run_cmd("git", "tag", "v1.2.4")
        with self.assertRaises(RuntimeError):
            verify_tag(self.repo, "v1.2.4", self.signers)

    def test_untrusted_signature(self):
        another = self.root / "other"
        self.run_cmd("ssh-keygen", "-q", "-t", "ed25519", "-N", "", "-f", str(another))
        self.signers.write_text("other " + another.with_suffix(".pub").read_text())
        with self.assertRaises(RuntimeError):
            verify_tag(self.repo, "v1.2.3", self.signers)

    def test_signed_tag_alias_rejected(self):
        self.run_cmd("git", "update-ref", "refs/tags/v1.2.4", "refs/tags/v1.2.3")
        with self.assertRaises(RuntimeError):
            verify_tag(self.repo, "v1.2.4", self.signers)

    def test_missing_or_writable_keyring_rejected(self):
        self.signers.chmod(0o666)
        with self.assertRaises(RuntimeError):
            verify_tag(self.repo, "v1.2.3", self.signers)
        self.signers.unlink()
        with self.assertRaises(RuntimeError):
            verify_tag(self.repo, "v1.2.3", self.signers)

    def test_mismatch_version_rejected(self):
        self.run_cmd("git", "tag", "-s", "v1.2.4", "-m", "wrong version")
        with self.assertRaises(RuntimeError):
            fetch_release(self.root, "v1.2.4", self.signers, str(self.repo))


class MountTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.project = "arcana"
        self.config = {"services": {"server": {"user": "app", "cap_drop": ["ALL"],
            "security_opt": ["no-new-privileges:true"], "volumes": [
                {"type": "volume", "source": "server-data", "target": "/app/data"},
                {"type": "volume", "source": "server-logs", "target": "/app/logs"}]}},
            "volumes": {"server-data": {}, "server-logs": {}}}

    def query(self, args):
        name = args[-1]
        p = self.root / "volumes" / name / "_data"; p.mkdir(parents=True, exist_ok=True)
        return [{"Name": name, "Driver": "local", "Options": None, "Mountpoint": str(p),
            "Labels": {"com.docker.compose.project": self.project, "com.docker.compose.volume": name.removeprefix(self.project + "_")}}]

    def test_own_volumes(self):
        validate_compose(self.config, self.project, self.query)

    def test_reject_arbitrary_mount_even_readonly(self):
        self.config["services"]["server"]["volumes"].append({"type": "bind", "source": "/mnt/familia", "target": "/photos", "read_only": True})
        with self.assertRaises(RuntimeError):
            validate_compose(self.config, self.project, self.query)

    def test_reject_docker_socket(self):
        self.config["services"]["server"]["volumes"].append({"type": "bind", "source": "/var/run/docker.sock", "target": "/var/run/docker.sock"})
        with self.assertRaises(RuntimeError):
            validate_compose(self.config, self.project, self.query)

    def test_reject_volume_driver_bind_alias(self):
        self.config["volumes"]["server-data"]["driver_opts"] = {"type": "none", "o": "bind", "device": "/mnt/familia"}
        with self.assertRaises(RuntimeError):
            validate_compose(self.config, self.project, self.query)

    def test_reject_privileged(self):
        self.config["services"]["server"]["privileged"] = True
        with self.assertRaises(RuntimeError):
            validate_compose(self.config, self.project, self.query)

    def test_reject_foreign_volume_label(self):
        def foreign(args):
            result = self.query(args)
            result[0]["Labels"]["com.docker.compose.project"] = "familia"
            return result
        with self.assertRaises(RuntimeError):
            validate_compose(self.config, self.project, foreign)

    def test_reject_unexpected_template(self):
        with self.assertRaises(RuntimeError):
            validate_template({"Mounts": [{"Type": "bind", "Source": "/mnt/familia", "Destination": "/app/data", "RW": False}]},
                              self.project, self.query)


if __name__ == "__main__":
    unittest.main()

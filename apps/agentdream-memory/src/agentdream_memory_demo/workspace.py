from __future__ import annotations

import hashlib
import shutil
from pathlib import Path


def fingerprint_tree(root: Path) -> str:
    """Stable content hash of every file under ``root`` (relative path + bytes)."""
    digest = hashlib.sha256()
    for path in sorted(p for p in root.rglob("*") if p.is_file()):
        rel = path.relative_to(root).as_posix().encode()
        digest.update(len(rel).to_bytes(4, "big"))
        digest.update(rel)
        data = path.read_bytes()
        digest.update(len(data).to_bytes(8, "big"))
        digest.update(data)
    return digest.hexdigest()


def prepare_workspace(sample_memory: Path, sample_sessions: Path, work_root: Path) -> tuple[Path, Path]:
    """Copy sample memory + sessions into an isolated workdir; return (memory, sessions)."""
    if work_root.exists():
        shutil.rmtree(work_root)
    memory = work_root / "memory"
    sessions = work_root / "sessions"
    shutil.copytree(sample_memory, memory)
    shutil.copytree(sample_sessions, sessions)
    return memory, sessions


def read_tree(root: Path) -> dict[str, str]:
    """Map relative posix paths → file text for before/after rendering."""
    out: dict[str, str] = {}
    for path in sorted(p for p in root.rglob("*") if p.is_file()):
        out[path.relative_to(root).as_posix()] = path.read_text(encoding="utf-8")
    return out

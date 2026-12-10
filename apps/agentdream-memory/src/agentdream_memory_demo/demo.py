from __future__ import annotations

import argparse
import os
import shutil
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import agentdream
from agentdream import accept, dream, restore

from .paths import ARTIFACTS_DIR, SAMPLE_MEMORY, SAMPLE_SESSIONS
from .render import (
    format_accept_result,
    format_operations,
    format_store,
    write_before_after_html,
)
from .workspace import fingerprint_tree, prepare_workspace, read_tree


@dataclass
class DemoResult:
    job_id: str
    work_root: Path
    memory: Path
    before_fingerprint: str
    after_dream_fingerprint: str
    operations: list[Any]
    staged_store: Path
    accepted_ops: list[str]
    restored: bool
    html_report: Path | None


def _ops_by_type(operations: list[Any]) -> dict[str, list[Any]]:
    grouped: dict[str, list[Any]] = {}
    for op in operations:
        grouped.setdefault(getattr(op, "type", "unknown"), []).append(op)
    return grouped


def _pick_selective_ids(operations: list[Any]) -> list[str]:
    """Accept citation-backed correct + duplicate merge; leave replace/insights staged."""
    wanted = {"correct", "merge"}
    return [op.id for op in operations if getattr(op, "type", None) in wanted]


def run_demo(
    *,
    work_root: Path | None = None,
    write_html: bool = True,
    do_accept: bool = True,
    do_restore: bool = True,
) -> DemoResult:
    root = (work_root or (Path.cwd() / ".demo-work")).resolve()
    memory, sessions = prepare_workspace(SAMPLE_MEMORY, SAMPLE_SESSIONS, root)
    before_files = read_tree(memory)
    before_fp = fingerprint_tree(memory)

    # Run with relative paths so report citations look like sessions/session-01.jsonl:4
    prev_cwd = Path.cwd()
    os.chdir(root)
    try:
        job = dream(
            memory="memory",
            sessions="sessions",
            backend="deterministic",
            wait=True,
            apply=False,
        )
    finally:
        os.chdir(prev_cwd)

    after_dream_fp = fingerprint_tree(memory)
    if after_dream_fp != before_fp:
        raise RuntimeError("input memory store was modified during dry-run dream")

    operations = list(job.operations)
    staged = Path(job.dir) / "output" / "store"
    after_files = read_tree(staged)

    print(f"agentdream {getattr(agentdream, '__version__', '?')} · backend=deterministic · offline")
    print(f"work root: {root}")
    print(f"job: {job.id}")
    print(format_store(before_files, label="BEFORE (input store)"))
    print(format_operations(operations))
    print(format_store(after_files, label="AFTER (staged store — not applied)"))

    grouped = _ops_by_type(operations)
    print(
        "\ncounts: "
        + ", ".join(f"{k}={len(v)}" for k, v in sorted(grouped.items()))
    )
    print(f"input store unchanged after dream: {after_dream_fp == before_fp}")

    html_path: Path | None = None
    if write_html:
        html_path = ARTIFACTS_DIR / "before-after.html"
        write_before_after_html(
            html_path,
            before=before_files,
            after=after_files,
            operations=operations,
            package_version=str(getattr(agentdream, "__version__", "?")),
        )
        print(f"\nHTML report: {html_path}")

    accepted: list[str] = []
    restored = False
    if do_accept:
        only = _pick_selective_ids(operations)
        if not only:
            raise RuntimeError("expected merge/correct operations for selective accept")
        result = accept(job, only=only, backup=True)
        accepted = list(result.applied_ops)
        print(format_accept_result(result))
        live_after_accept = read_tree(memory)
        print(format_store(live_after_accept, label="LIVE store after selective accept"))
        print(f"live store changed after accept: {fingerprint_tree(memory) != before_fp}")

        if do_restore:
            backup_path = restore(job)
            restored = True
            print(f"\n── Restore (undo accept) ─────────────────────────────────────────")
            print(f"restored from backup: {backup_path}")
            print(f"live store matches original: {fingerprint_tree(memory) == before_fp}")

    return DemoResult(
        job_id=job.id,
        work_root=root,
        memory=memory,
        before_fingerprint=before_fp,
        after_dream_fingerprint=after_dream_fp,
        operations=operations,
        staged_store=staged,
        accepted_ops=accepted,
        restored=restored,
        html_report=html_path,
    )


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Offline agentdream demo: BEFORE → dream report → AFTER → selective accept → restore",
    )
    parser.add_argument(
        "--work-root",
        type=Path,
        default=None,
        help="Scratch directory for the copied sample (default: ./.demo-work)",
    )
    parser.add_argument("--no-html", action="store_true", help="Skip writing artifacts/before-after.html")
    parser.add_argument("--no-accept", action="store_true", help="Stop after the dry-run dream")
    parser.add_argument("--no-restore", action="store_true", help="Accept but do not restore/undo")
    parser.add_argument("--keep-work", action="store_true", help="Do not delete the scratch workdir on exit")
    args = parser.parse_args(argv)

    work = args.work_root or (Path.cwd() / ".demo-work")
    try:
        result = run_demo(
            work_root=work,
            write_html=not args.no_html,
            do_accept=not args.no_accept,
            do_restore=not args.no_accept and not args.no_restore,
        )
    except Exception as exc:  # noqa: BLE001 — CLI surface
        print(f"error: {exc}", file=sys.stderr)
        return 1

    print(
        f"\nDone. job={result.job_id} accepted={len(result.accepted_ops)} "
        f"restored={result.restored}"
    )
    if not args.keep_work and work.exists() and args.work_root is None:
        # Keep job artifacts under work/.agentdream for inspection when --keep-work;
        # default cleans the copy so repeated runs stay tidy. Sample/ stays pristine.
        shutil.rmtree(work, ignore_errors=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

from __future__ import annotations

import os
from pathlib import Path

import agentdream
from agentdream import accept, dream, restore

from agentdream_memory_demo.paths import SAMPLE_MEMORY, SAMPLE_SESSIONS
from agentdream_memory_demo.workspace import fingerprint_tree, prepare_workspace, read_tree


def _run_dream(tmp_path: Path):
    work = (tmp_path / "work").resolve()
    memory, sessions = prepare_workspace(SAMPLE_MEMORY, SAMPLE_SESSIONS, work)
    before_fp = fingerprint_tree(memory)
    prev = Path.cwd()
    os.chdir(work)
    try:
        job = dream(
            memory="memory",
            sessions="sessions",
            backend="deterministic",
            wait=True,
            apply=False,
        )
    finally:
        os.chdir(prev)
    return memory, sessions, before_fp, job


def test_agentdream_package_is_real():
    assert getattr(agentdream, "__version__", None) == "0.1.3"


def test_duplicate_merge(tmp_path: Path):
    _memory, _sessions, before_fp, job = _run_dream(tmp_path)
    merges = [op for op in job.operations if op.type == "merge"]
    assert merges, "expected at least one merge operation"
    merge = merges[0]
    joined = " ".join(merge.before + merge.after).lower()
    assert "get-jdejobstatus" in joined.replace("`", "")
    assert "r00purge" in joined.lower()
    # dry-run must leave the input store untouched
    assert fingerprint_tree(_memory) == before_fp


def test_stale_value_replacement(tmp_path: Path):
    _memory, _sessions, before_fp, job = _run_dream(tmp_path)
    replaces = [op for op in job.operations if op.type == "replace"]
    assert replaces, "expected a stale-value replace"
    replace = replaces[0]
    before_blob = " ".join(replace.before)
    after_blob = " ".join(replace.after)
    assert "jde-batch-01" in before_blob
    assert "jde-batch-03" in after_blob
    assert fingerprint_tree(_memory) == before_fp


def test_citation_backed_correction(tmp_path: Path):
    _memory, _sessions, before_fp, job = _run_dream(tmp_path)
    corrects = [op for op in job.operations if op.type == "correct"]
    assert corrects, "expected a transcript-backed correction"
    correct = corrects[0]
    assert any("north" in b.lower() for b in correct.before)
    assert any("south" in a.lower() for a in correct.after)
    assert correct.evidence, "correction must cite transcript evidence"
    citations = [ev.citation for ev in correct.evidence]
    assert any("session-" in c and ":" in c for c in citations), citations
    assert any(ev.quote for ev in correct.evidence)
    assert fingerprint_tree(_memory) == before_fp


def test_input_store_unchanged_until_accept(tmp_path: Path):
    memory, _sessions, before_fp, job = _run_dream(tmp_path)
    assert fingerprint_tree(memory) == before_fp

    before_text = read_tree(memory)["MEMORY.md"]
    assert "jde-batch-01" in before_text
    assert "north of the DMZ" in before_text

    only = [op.id for op in job.operations if op.type in {"merge", "correct", "replace"}]
    assert only
    result = accept(job, only=only, backup=True)
    assert result.applied_ops
    assert fingerprint_tree(memory) != before_fp

    after_text = read_tree(memory)["MEMORY.md"]
    # accepted replace/correct should land
    assert "jde-batch-01" not in after_text or "jde-batch-03" in after_text
    assert "south of the DMZ" in after_text

    restore(job)
    assert fingerprint_tree(memory) == before_fp
    assert read_tree(memory)["MEMORY.md"] == before_text

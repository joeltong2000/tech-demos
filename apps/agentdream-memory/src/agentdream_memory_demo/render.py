from __future__ import annotations

import html
from pathlib import Path
from typing import Any


def _rule(title: str) -> str:
    bar = "─" * max(8, 72 - len(title))
    return f"\n── {title} {bar}"


def format_store(files: dict[str, str], *, label: str) -> str:
    lines = [_rule(label)]
    for rel, text in files.items():
        lines.append(f"\n# {rel}\n{text.rstrip()}\n")
    return "\n".join(lines)


def format_operations(operations: list[Any]) -> str:
    lines = [_rule("Dream report (operations)")]
    if not operations:
        lines.append("(no operations)")
        return "\n".join(lines)
    for op in operations:
        op_type = getattr(op, "type", "?")
        op_id = getattr(op, "id", "?")
        summary = getattr(op, "summary", "") or ""
        lines.append(f"\n[{op_type}] {op_id}")
        lines.append(f"  {summary}")
        for before in getattr(op, "before", None) or []:
            lines.append(f"  - {before}")
        for after in getattr(op, "after", None) or []:
            lines.append(f"  + {after}")
        reason = getattr(op, "reason", "") or ""
        if reason:
            lines.append(f"  why: {reason}")
        for ev in getattr(op, "evidence", None) or []:
            cite = getattr(ev, "citation", None) or ""
            quote = getattr(ev, "quote", "") or ""
            stance = getattr(ev, "stance", "") or ""
            snippet = quote.replace("\n", " ")
            if len(snippet) > 100:
                snippet = snippet[:97] + "..."
            lines.append(f"  evidence ({stance}): {cite}  \"{snippet}\"")
    return "\n".join(lines)


def format_accept_result(result: Any) -> str:
    lines = [_rule("Selective accept")]
    lines.append(f"applied: {', '.join(result.applied_ops) or '(none)'}")
    lines.append(f"skipped: {', '.join(result.skipped_ops) or '(none)'}")
    lines.append(f"target:  {result.target}")
    if result.backup:
        lines.append(f"backup:  {result.backup}")
    return "\n".join(lines)


def write_before_after_html(
    path: Path,
    *,
    before: dict[str, str],
    after: dict[str, str],
    operations: list[Any],
    package_version: str,
) -> None:
    """Single-page before/after report for screenshots (offline, no assets)."""

    def panel(title: str, files: dict[str, str]) -> str:
        blocks = []
        for rel, text in files.items():
            blocks.append(
                f"<h3>{html.escape(rel)}</h3>"
                f"<pre>{html.escape(text)}</pre>"
            )
        return f"<section><h2>{html.escape(title)}</h2>{''.join(blocks)}</section>"

    op_rows = []
    for op in operations:
        ev_bits = []
        for ev in getattr(op, "evidence", None) or []:
            cite = getattr(ev, "citation", None) or ""
            quote = getattr(ev, "quote", "") or ""
            stance = getattr(ev, "stance", "") or ""
            ev_bits.append(
                f"<li><code>{html.escape(str(cite))}</code> "
                f"<em>{html.escape(str(stance))}</em> "
                f"— {html.escape(quote[:160])}</li>"
            )
        before_txt = "<br>".join(html.escape(b) for b in (getattr(op, "before", None) or []))
        after_txt = "<br>".join(html.escape(a) for a in (getattr(op, "after", None) or []))
        op_rows.append(
            "<tr>"
            f"<td><code>{html.escape(getattr(op, 'id', ''))}</code></td>"
            f"<td>{html.escape(getattr(op, 'type', ''))}</td>"
            f"<td>{before_txt}</td>"
            f"<td>{after_txt}</td>"
            f"<td><ul>{''.join(ev_bits) or '<li>—</li>'}</ul></td>"
            "</tr>"
        )

    doc = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8"/>
<title>agentdream memory — before / after</title>
<style>
  :root {{
    --ink: #1a2421;
    --paper: #f3efe6;
    --panel: #fffdf8;
    --accent: #0f6a5a;
    --muted: #5a675f;
    --line: #c9c2b4;
  }}
  * {{ box-sizing: border-box; }}
  body {{
    margin: 0;
    font-family: "Source Sans 3", "Trebuchet MS", "Gill Sans", sans-serif;
    color: var(--ink);
    background:
      radial-gradient(ellipse at 12% 0%, #d7e8e2 0%, transparent 45%),
      radial-gradient(ellipse at 90% 10%, #efe3c8 0%, transparent 40%),
      linear-gradient(180deg, #ebe4d6 0%, var(--paper) 40%, #e7ece8 100%);
    min-height: 100vh;
  }}
  header {{
    padding: 2.25rem 2rem 1rem;
    max-width: 1200px;
    margin: 0 auto;
  }}
  .brand {{
    font-family: "Cascadia Mono", "Consolas", "Lucida Console", monospace;
    font-size: 0.85rem;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--accent);
    margin: 0 0 0.5rem;
  }}
  h1 {{
    font-family: "Iowan Old Style", "Palatino Linotype", Palatino, Georgia, serif;
    font-weight: 550;
    font-size: clamp(1.8rem, 3vw, 2.6rem);
    margin: 0 0 0.4rem;
    letter-spacing: -0.02em;
  }}
  .lede {{
    color: var(--muted);
    max-width: 48rem;
    margin: 0;
    line-height: 1.45;
  }}
  main {{
    max-width: 1200px;
    margin: 0 auto;
    padding: 1rem 2rem 3rem;
    display: grid;
    gap: 1.25rem;
  }}
  .grid {{
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 1.25rem;
  }}
  @media (max-width: 900px) {{
    .grid {{ grid-template-columns: 1fr; }}
  }}
  section {{
    background: var(--panel);
    border: 1px solid var(--line);
    padding: 1rem 1.1rem 1.2rem;
  }}
  h2 {{
    font-family: "Iowan Old Style", Palatino, Georgia, serif;
    font-size: 1.15rem;
    margin: 0 0 0.75rem;
    color: var(--accent);
  }}
  h3 {{
    font-family: "Cascadia Mono", "Consolas", "Lucida Console", monospace;
    font-size: 0.78rem;
    margin: 0.9rem 0 0.35rem;
    color: var(--muted);
  }}
  pre {{
    margin: 0;
    white-space: pre-wrap;
    word-break: break-word;
    font-family: "Cascadia Mono", "Consolas", "Lucida Console", monospace;
    font-size: 0.78rem;
    line-height: 1.4;
    background: #f7f3ea;
    border-left: 3px solid var(--accent);
    padding: 0.65rem 0.75rem;
  }}
  table {{
    width: 100%;
    border-collapse: collapse;
    font-size: 0.82rem;
  }}
  th, td {{
    border-top: 1px solid var(--line);
    vertical-align: top;
    padding: 0.55rem 0.4rem;
    text-align: left;
  }}
  th {{ color: var(--muted); font-weight: 600; }}
  ul {{ margin: 0; padding-left: 1.1rem; }}
  code {{ font-family: "Cascadia Mono", "Consolas", "Lucida Console", monospace; font-size: 0.78rem; }}
  footer {{
    max-width: 1200px;
    margin: 0 auto;
    padding: 0 2rem 2rem;
    color: var(--muted);
    font-size: 0.8rem;
  }}
</style>
</head>
<body>
  <header>
    <p class="brand">agentdream · deterministic · offline</p>
    <h1>Sleep-time memory for an ops assistant</h1>
    <p class="lede">Messy notes about JDE batch hosts, PowerShell wrappers, and the AIS orchestrator —
    consolidated without a model. Input store stays read-only until you accept.</p>
  </header>
  <main>
    <div class="grid">
      {panel("BEFORE (live store)", before)}
      {panel("AFTER (staged store)", after)}
    </div>
    <section>
      <h2>Operations</h2>
      <table>
        <thead>
          <tr><th>id</th><th>type</th><th>before</th><th>after</th><th>citations</th></tr>
        </thead>
        <tbody>
          {''.join(op_rows)}
        </tbody>
      </table>
    </section>
  </main>
  <footer>agentdream {html.escape(package_version)} · demo uses the real PyPI package, deterministic backend only</footer>
</body>
</html>
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(doc, encoding="utf-8")

#!/usr/bin/env python3
"""Baut aus Benutzerhandbuch.md ein eigenständiges HTML-Dokument (Bilder eingebettet).

Aufruf:  python3 build.py
Ausgabe: Benutzerhandbuch.html (keine weiteren Dateien nötig)
Unterstützt nur die im Handbuch verwendete Markdown-Teilmenge.
"""
import base64
import html
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "Benutzerhandbuch.md"
TARGET = HERE / "Benutzerhandbuch.html"

CSS = """
:root { --fg:#12202f; --muted:#52667a; --line:#d5dee8; --accent:#0b57b0; --note:#fff7e0; --note-line:#e2b93b; }
* { box-sizing: border-box; }
body { margin:0; font:16px/1.6 -apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif; color:var(--fg); background:#f4f7fb; }
.layout { display:flex; max-width:1200px; margin:0 auto; }
nav.toc { position:sticky; top:0; align-self:flex-start; height:100vh; overflow:auto; width:270px; flex:none; padding:28px 18px; font-size:14px; border-right:1px solid var(--line); background:#fff; }
nav.toc a { display:block; color:var(--muted); text-decoration:none; padding:3px 0; }
nav.toc a:hover { color:var(--accent); }
nav.toc a.l3 { padding-left:14px; font-size:13px; }
main { flex:1; min-width:0; padding:36px 44px 80px; background:#fff; }
h1 { font-size:2rem; margin-top:0; }
h2 { margin-top:2.6rem; padding-top:.4rem; border-top:1px solid var(--line); }
h3 { margin-top:1.8rem; }
img { max-width:100%; border:1px solid var(--line); border-radius:8px; box-shadow:0 1px 6px rgba(18,32,47,.1); margin:.6rem 0 1.2rem; display:block; }
blockquote { margin:1.2rem 0; padding:.6rem 1rem; background:var(--note); border-left:4px solid var(--note-line); border-radius:4px; }
blockquote p { margin:.4rem 0; }
table { border-collapse:collapse; margin:1rem 0; width:100%; font-size:15px; }
th, td { border:1px solid var(--line); padding:7px 10px; text-align:left; vertical-align:top; }
th { background:#eaf1f8; }
code { background:#eef2f6; padding:1px 5px; border-radius:4px; font-size:.92em; }
pre { background:#0f1b29; color:#e6edf5; padding:14px 16px; border-radius:8px; overflow:auto; }
pre code { background:none; color:inherit; padding:0; }
@media (max-width: 860px) { nav.toc { display:none; } main { padding:22px 16px 60px; } }
@media print { nav.toc { display:none; } body { background:#fff; } img { break-inside:avoid; } h2 { break-after:avoid; } }
"""


def slug(text: str) -> str:
    text = re.sub(r"<[^>]+>", "", text)
    text = text.lower().replace("ä", "ae").replace("ö", "oe").replace("ü", "ue").replace("ß", "ss")
    return re.sub(r"[^a-z0-9]+", "-", text).strip("-")


def inline(text: str) -> str:
    out = html.escape(text, quote=False)
    out = re.sub(r"`([^`]+)`", r"<code>\1</code>", out)
    out = re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", out)
    return out


def image_tag(alt: str, rel: str) -> str:
    data = base64.b64encode((HERE / rel).read_bytes()).decode("ascii")
    return f'<img alt="{html.escape(alt)}" src="data:image/png;base64,{data}">'


def render_block_lines(lines: list[str]) -> str:
    """Rendert einen Abschnitt aus Absätzen, Listen, Bildern und Tabellen (ohne Überschriften)."""
    out: list[str] = []
    i = 0
    while i < len(lines):
        line = lines[i]
        if not line.strip():
            i += 1
            continue
        if line.startswith("```"):
            code = []
            i += 1
            while i < len(lines) and not lines[i].startswith("```"):
                code.append(lines[i])
                i += 1
            i += 1
            out.append("<pre><code>" + html.escape("\n".join(code)) + "</code></pre>")
            continue
        m = re.fullmatch(r"!\[(.*?)\]\((.*?)\)", line.strip())
        if m:
            out.append(image_tag(m.group(1), m.group(2)))
            i += 1
            continue
        if line.startswith("|"):
            rows = []
            while i < len(lines) and lines[i].startswith("|"):
                rows.append([c.strip() for c in lines[i].strip().strip("|").split("|")])
                i += 1
            head, body = rows[0], rows[2:]
            t = "<table><thead><tr>" + "".join(f"<th>{inline(c)}</th>" for c in head) + "</tr></thead><tbody>"
            for r in body:
                t += "<tr>" + "".join(f"<td>{inline(c)}</td>" for c in r) + "</tr>"
            out.append(t + "</tbody></table>")
            continue
        if re.match(r"\d+\. ", line) or line.startswith("- "):
            ordered = bool(re.match(r"\d+\. ", line))
            items: list[str] = []
            while i < len(lines) and (re.match(r"\d+\. ", lines[i]) or lines[i].startswith("- ") or lines[i].startswith("   ") or (not lines[i].strip() and i + 1 < len(lines) and re.match(r"(\d+\. |- |   )", lines[i + 1]))):
                l = lines[i]
                if re.match(r"\d+\. ", l) or l.startswith("- "):
                    items.append(re.sub(r"^(\d+\. |- )", "", l))
                elif l.strip():
                    items[-1] += " " + l.strip()
                i += 1
            tag = "ol" if ordered else "ul"
            out.append(f"<{tag}>" + "".join(f"<li>{inline(x)}</li>" for x in items) + f"</{tag}>")
            continue
        para = [line]
        i += 1
        while i < len(lines) and lines[i].strip() and not re.match(r"(!\[|\||\d+\. |- |```)", lines[i]):
            para.append(lines[i])
            i += 1
        out.append("<p>" + inline(" ".join(p.strip() for p in para)) + "</p>")
    return "\n".join(out)


def render(md: str) -> tuple[str, list[tuple[int, str, str]]]:
    lines = md.splitlines()
    body: list[str] = []
    toc: list[tuple[int, str, str]] = []
    buf: list[str] = []
    i = 0

    def flush():
        nonlocal buf
        if buf:
            body.append(render_block_lines(buf))
            buf = []

    while i < len(lines):
        line = lines[i]
        h = re.match(r"(#{1,4}) (.*)", line)
        if h and not line.startswith("```"):
            flush()
            level, text = len(h.group(1)), h.group(2)
            sid = slug(text)
            if 1 < level < 4:
                toc.append((level, sid, text))
            body.append(f'<h{level} id="{sid}">{inline(text)}</h{level}>')
            i += 1
            continue
        if line.startswith(">"):
            flush()
            quote = []
            while i < len(lines) and lines[i].startswith(">"):
                quote.append(re.sub(r"^> ?", "", lines[i]))
                i += 1
            body.append("<blockquote>" + render_block_lines(quote) + "</blockquote>")
            continue
        buf.append(line)
        i += 1
    flush()
    return "\n".join(body), toc


def main() -> None:
    md = SOURCE.read_text(encoding="utf-8")
    md = re.sub(r"<!--.*?-->\n?", "", md, flags=re.DOTALL)
    title = re.match(r"# (.*)", md).group(1)
    body, toc = render(md)
    nav = "".join(f'<a class="l{lvl}" href="#{sid}">{html.escape(text)}</a>' for lvl, sid, text in toc)
    document = (
        f'<!DOCTYPE html><html lang="de"><head><meta charset="utf-8">'
        f'<meta name="viewport" content="width=device-width, initial-scale=1">'
        f"<title>{html.escape(title)}</title><style>{CSS}</style></head><body>"
        f'<div class="layout"><nav class="toc">{nav}</nav><main>{body}</main></div></body></html>'
    )
    TARGET.write_text(document, encoding="utf-8")
    print(f"{TARGET.name}: {TARGET.stat().st_size / 1_000_000:.1f} MB, {len(toc)} Abschnitte")


if __name__ == "__main__":
    main()

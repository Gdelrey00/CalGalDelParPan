"""Turns Documentation/Game_Technical_Documentation.md into Game_Technical_Documentation.pdf.

    python Documentation/tools/build_pdf.py

Steps: Markdown -> HTML (code highlighted with Pygments, ```mermaid blocks drawn as diagrams),
then Chrome/Edge prints the HTML to A4 (print_pdf.cjs). The table of contents gets its page
numbers from a first print; the PDF is printed again with them, then bookmarks and metadata are
added with PyMuPDF.

Requires: Python 3 with the packages in requirements.txt, Node.js, and `npm install` run once in
this folder (puppeteer-core + mermaid). Uses the installed Chrome or Edge (set CHROME_PATH otherwise).
"""
import html
import os
import re
import subprocess
import sys

import markdown
import pymupdf
from pygments import highlight
from pygments.formatters import HtmlFormatter
from pygments.lexers import get_lexer_by_name, TextLexer

TOOLS = os.path.dirname(os.path.abspath(__file__))
DOCS = os.path.dirname(TOOLS)
SRC = os.path.join(DOCS, "Game_Technical_Documentation.md")
OUT = os.path.join(DOCS, "Game_Technical_Documentation.pdf")
BUILD = os.path.join(TOOLS, ".build")
TITLE = "CalGalDelParPan - Game Development and Technical Documentation"

FENCE = re.compile(r"^```([\w+-]*)([^\n]*)\n(.*?)\n```[ \t]*$", re.M | re.S)


def file_url(p):
    return "file:///" + os.path.abspath(p).replace("\\", "/")


def render_code(lang, opts, code):
    if lang == "mermaid":
        return ('<div class="diagram"><pre class="mermaid-src">' + html.escape(code) +
                '</pre><div class="mermaid-out"></div></div>')
    try:
        lexer = get_lexer_by_name({"cs": "csharp", "c#": "csharp", "sh": "bash", "ps1": "powershell"}.get(lang, lang)) if lang else TextLexer()
    except Exception:
        lexer = TextLexer()
    m = re.search(r"start=(\d+)", opts)
    numbered = m is not None or "lines" in opts
    fmt = HtmlFormatter(linenos="inline" if numbered else False, linenostart=int(m.group(1)) if m else 1, cssclass="highlight",
                        wrapcode=True)
    return highlight(code, lexer, fmt)


def to_html(md_text):
    blocks = []

    def stash(m):
        blocks.append(render_code(m.group(1).lower(), m.group(2), m.group(3)))
        return "\n\n@@BLOCK%d@@\n\n" % (len(blocks) - 1)

    md_text = FENCE.sub(stash, md_text)
    # the Markdown table of contents is for GitHub; the PDF builds its own with page numbers
    md_text = re.sub(r"<!-- toc -->.*?<!-- /toc -->", '<div class="toc-here"></div>', md_text, flags=re.S)
    body = markdown.markdown(md_text, extensions=["extra", "sane_lists", "toc"], extension_configs={"toc": {"permalink": False}})
    body = re.sub(r"<p>@@BLOCK(\d+)@@</p>", lambda m: blocks[int(m.group(1))], body)
    # captions and figures
    body = re.sub(r"<p><em>((?:Figure|Table) [A-Z0-9.]+[.:])", r'<p class="caption"><em>\1', body)
    body = re.sub(r'<p class="caption"><em>(Table )', r'<p class="caption table-caption"><em>\1', body)
    body = re.sub(r"<p>(<img [^>]+>)</p>", r'<p class="figure">\1</p>', body)
    # tables with many columns get a smaller font
    body = re.sub(r"<table>(\s*<thead>\s*<tr>.*?</tr>)",
                  lambda m: ('<table class="wide">' if m.group(1).count("<th") >= 9 else "<table>") + m.group(1), body, flags=re.S)
    return body


def headings(body):
    out = []
    for m in re.finditer(r'<h([123]) id="([^"]+)">(.*?)</h\1>', body, re.S):
        text = re.sub(r"<[^>]+>", "", m.group(3))
        out.append((int(m.group(1)), m.group(2), html.unescape(text).strip()))
    return out


def toc_html(heads, pages):
    items = []
    for lvl, hid, text in heads:
        p = pages.get(hid, "000")
        items.append('<li class="toc-l%d"><a href="#%s"><span class="toc-t">%s</span><span class="toc-dots"></span>'
                     '<span class="toc-p">%s</span></a></li>' % (lvl, hid, html.escape(text), p))
    return ('<section class="toc"><h2 class="toc-title">Table of Contents</h2><ul>' + "".join(items) + "</ul></section>")


def page_html(body, heads, pages):
    css = open(os.path.join(TOOLS, "style.css"), encoding="utf-8").read()
    css += "\n" + HtmlFormatter(style="friendly").get_style_defs(".highlight")
    mermaid_js = os.path.join(TOOLS, "node_modules", "mermaid", "dist", "mermaid.min.js")
    body = body.replace('<div class="toc-here"></div>', toc_html(heads, pages))
    return """<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8">
<base href="%s/">
<title>%s</title>
<style>%s</style></head>
<body>%s
<script src="%s"></script>
<script>
(async () => {
  window.__diagramErrors = [];
  try {
    mermaid.initialize({ startOnLoad: false, theme: "neutral", securityLevel: "strict",
      fontFamily: "Segoe UI, Arial, sans-serif", flowchart: { htmlLabels: false, useMaxWidth: true, curve: "basis", nodeSpacing: 28, rankSpacing: 32, padding: 6, wrappingWidth: 170 },
      sequence: { useMaxWidth: true }, themeVariables: { fontSize: "16px" } });
    const srcs = document.querySelectorAll("pre.mermaid-src");
    for (let i = 0; i < srcs.length; i++) {
      try {
        const { svg } = await mermaid.render("diagram" + i, srcs[i].textContent);
        srcs[i].nextElementSibling.innerHTML = svg;
        srcs[i].style.display = "none";
      } catch (e) { window.__diagramErrors.push("diagram " + i + ": " + e.message); }
    }
  } catch (e) { window.__diagramErrors.push("mermaid: " + e.message); }
  window.__diagramsDone = true;
})();
</script></body></html>""" % (file_url(DOCS), TITLE, css, body, file_url(mermaid_js))


def print_pdf(html_path, pdf_path):
    r = subprocess.run(["node", os.path.join(TOOLS, "print_pdf.cjs"), html_path, pdf_path], capture_output=True, text=True)
    sys.stdout.write(r.stdout)
    sys.stderr.write(r.stderr)
    if r.returncode != 0:
        raise SystemExit("printing failed")


def heading_pages(pdf_path, heads):
    doc = pymupdf.open(pdf_path)
    names = doc.resolve_names()
    pages = {}
    for _, hid, _ in heads:
        d = names.get(hid)
        if d and d.get("page", -1) >= 0:
            pages[hid] = str(d["page"] + 1)
    doc.close()
    return pages


def main():
    os.makedirs(BUILD, exist_ok=True)
    body = to_html(open(SRC, encoding="utf-8").read())
    heads = headings(body)
    html_path = os.path.join(BUILD, "doc.html")
    tmp_pdf = os.path.join(BUILD, "pass.pdf")
    pages = {}
    for attempt in range(4):
        open(html_path, "w", encoding="utf-8").write(page_html(body, heads, pages))
        print_pdf(html_path, tmp_pdf)
        found = heading_pages(tmp_pdf, heads)
        missing = [h for _, h, _ in heads if h not in found]
        if missing:
            print("warning: no page found for", len(missing), "headings, e.g.", missing[:5])
        if found == pages:
            break
        pages = found
        print("pass", attempt + 1, ": table of contents updated")
    doc = pymupdf.open(tmp_pdf)
    toc = [[lvl, text, int(pages[hid])] for lvl, hid, text in heads if hid in pages]
    # bookmarks must not skip levels
    fixed, last = [], 0
    for lvl, text, p in toc:
        lvl = min(lvl, last + 1)
        fixed.append([lvl, text, p])
        last = lvl
    doc.set_toc(fixed)
    doc.set_metadata({"title": TITLE, "author": "CalGalDelParPan team (Cala-or, Delos Reyes, Galapon, Panotolan, Parpan)",
                      "subject": "Technical documentation of the CalGalDelParPan Unity game", "creator": "build_pdf.py (Chrome + PyMuPDF)",
                      "keywords": "Unity, 2D top-down shooter, C#, WebGL, Vercel"})
    doc.save(OUT, garbage=4, deflate=True, clean=True)
    print("wrote", OUT, "-", doc.page_count, "pages")


if __name__ == "__main__":
    main()

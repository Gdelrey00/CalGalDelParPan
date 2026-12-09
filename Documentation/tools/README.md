# Rebuilding the PDF

`Documentation/Game_Technical_Documentation.md` is the editable source of the technical documentation.
After editing it, rebuild `Game_Technical_Documentation.pdf` with the tools in this folder.

## One-time setup

1. Python 3 and Node.js (LTS), plus Google Chrome or Microsoft Edge.
2. In this folder:

```powershell
py -3 -m pip install -r requirements.txt
npm install
```

(`node_modules/` and `.build/` are ignored by Git.)

## Build

From the repository root:

```powershell
py -3 Documentation/tools/build_pdf.py
```

The script converts the Markdown to HTML (code highlighted by Pygments, ```` ```mermaid ```` blocks drawn
as diagrams), prints it to A4 with Chrome/Edge (`print_pdf.cjs`), reads the page of every heading to fill in
the table of contents, prints again, and adds PDF bookmarks and metadata. Set `CHROME_PATH` if the browser is
installed somewhere unusual.

## Writing tips

- Headings: `#` chapter, `##` section, `###` subsection. Keep the numbers in the heading text.
- Captions: a line `*Figure N. Text*` under an image or `*Table N. Text*` above a table.
- Code: fenced blocks with a language (`csharp`, `json`, `powershell`...); add `start=N` after the language to
  show line numbers starting at N.
- Diagrams: fenced `mermaid` blocks (also displayed by GitHub).
- Images: paths relative to `Documentation/` (for example `images/screenshots/menu.jpg`).
- The Markdown table of contents between `<!-- toc -->` and `<!-- /toc -->` is for GitHub; the PDF builds
  its own with page numbers.

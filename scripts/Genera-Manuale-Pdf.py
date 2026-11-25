"""Build the SMZ user manual from Markdown using installed markdown-it-py and PyMuPDF.

No application or user database is opened. The PDF contains only manual text and
the existing SMZ logo. Story reference: https://pymupdf.readthedocs.io/en/latest/story-class.html
"""

from __future__ import annotations

import argparse
import difflib
import hashlib
import json
import re
import unicodedata
from html.parser import HTMLParser
from pathlib import Path

import fitz
from markdown_it import MarkdownIt


ROOT = Path(__file__).resolve().parents[1]
PAPER = fitz.paper_rect("a4")
CONTENT = fitz.Rect(51, 66, PAPER.width - 51, PAPER.height - 62)
NAVY = (13 / 255, 27 / 255, 61 / 255)
BLUE = (14 / 255, 90 / 255, 167 / 255)
GREY = (0.31, 0.37, 0.44)
LIGHT = (0.91, 0.95, 0.98)

CSS = """
@font-face { font-family: SMZ; src: url(segoeui.ttf); }
@font-face { font-family: SMZ; src: url(segoeuib.ttf); font-weight: bold; }
@font-face { font-family: SMZ; src: url(segoeuii.ttf); font-style: italic; }
body { font-family: SMZ; font-size: 10.4pt; line-height: 1.4; color: #1b2d40; }
h2 { font-size: 17pt; color: #0e5aa7; margin: 20pt 0 10pt; page-break-after: avoid; }
h3 { font-size: 11.8pt; color: #0d1b3d; margin: 13pt 0 6pt; page-break-after: avoid; }
p { margin: 0 0 8pt; orphans: 3; widows: 3; }
ul, ol { margin: 4pt 0 9pt; padding-left: 20pt; }
li { margin: 0 0 4pt; }
li p { margin: 0; }
table { border-collapse: collapse; width: 100%; margin: 8pt 0 12pt; font-size: 9.6pt; page-break-inside: avoid; }
th, td { border: 0.5pt solid #cbd7e3; padding: 7pt 8pt; vertical-align: top; }
th { color: #0d1b3d; font-weight: bold; text-align: left; }
td:first-child, th:first-child { width: 145pt; }
tr { page-break-inside: avoid; }
strong { font-weight: bold; }
code { font-family: monospace; font-size: 9pt; }
a { color: #0e5aa7; }
#capitolo-2, #capitolo-6 { page-break-before: always; }
"""


class PlainText(HTMLParser):
    def __init__(self):
        super().__init__()
        self.parts = []

    def handle_data(self, data):
        self.parts.append(data)


def words(value):
    return re.findall(r"\w+", unicodedata.normalize("NFKC", value).casefold().replace("\u00ad", ""))


def text(page, box, value, size=11, bold=False, color=NAVY, align=0):
    font = "SMZBold" if bold else "SMZRegular"
    fontfile = Path("C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf")
    page.insert_font(fontname=font, fontfile=str(fontfile))
    available = page.insert_textbox(fitz.Rect(box), value, fontsize=size, fontname=font,
                                    color=color, align=align, lineheight=1.4)
    if available < 0:
        raise RuntimeError(f"Testo non contenuto nel riquadro: {value}")


def generate(source: Path, output: Path, preview: Path):
    source_text = source.read_text(encoding="utf-8-sig")
    first_chapter = re.search(r"^## ", source_text, re.MULTILINE)
    if not first_chapter:
        raise ValueError("Il manuale non contiene capitoli.")
    body_source = source_text[first_chapter.start():]
    md = MarkdownIt("commonmark").enable("table")
    tokens = md.parse(body_source)
    chapters = []
    table_ids = []
    table_texts = []
    table_start = None
    for index, token in enumerate(tokens):
        if token.type == "heading_open" and token.tag == "h2":
            identifier = f"capitolo-{len(chapters) + 1}"
            token.attrSet("id", identifier)
            chapters.append({"id": identifier, "title": tokens[index + 1].content})
        if token.type == "table_open":
            identifier = f"tabella-{len(table_ids) + 1}"
            token.attrSet("id", identifier)
            table_ids.append(identifier)
            table_start = index
        if token.type == "table_close" and table_start is not None:
            plain = PlainText()
            plain.feed(md.renderer.render(tokens[table_start:index + 1], md.options, {}))
            table_texts.append(" ".join(words(" ".join(plain.parts))))
            table_start = None
    body_html = md.renderer.render(tokens, md.options, {})
    archive = fitz.Archive()
    archive.add("C:/Windows/Fonts")
    positions = {}

    def position(found):
        if found.id and found.id.startswith("capitolo-") and found.open_close & 1:
            positions[found.id] = {"page": found.page_num - 1 + 2, "y": found.rect[1]}

    def rectfn(number, filled):
        if number > 100:
            raise RuntimeError("Impaginazione del manuale non terminata.")
        return PAPER, CONTENT, None

    effective_css = CSS
    story = fitz.Story(body_html, user_css=effective_css, archive=archive)
    document = story.write_with_links(rectfn, positionfn=position)
    if len(positions) != len(chapters):
        raise RuntimeError("Non tutti i capitoli sono presenti nel PDF.")
    document.new_page(pno=0, width=PAPER.width, height=PAPER.height)
    document.new_page(pno=1, width=PAPER.width, height=PAPER.height)
    cover = document[0]
    cover.draw_rect(fitz.Rect(0, 0, PAPER.width, 24), color=None, fill=NAVY)
    cover.insert_image(fitz.Rect(50, 54, 180, 254), filename=str(ROOT / "SMZ.Conta.App/Assets/logo_smz.png"))
    text(cover, (51, 274, 544, 368), "SMZ", size=44, bold=True)
    text(cover, (51, 365, 544, 435), "Manuale utente", size=30, bold=True)
    cover.draw_line((51, 441), (544, 441), color=BLUE, width=2)
    text(cover, (51, 462, 544, 505), "Personale, servizi, immersioni e contabilità", size=16)
    text(cover, (51, 522, 520, 600),
         "Guida operativa alle funzioni disponibili, alle stampe e alle procedure di backup, ripristino e aggiornamento.", size=12, color=GREY)
    cover.draw_rect(fitz.Rect(51, 654, 544, 727), color=None, fill=LIGHT)
    text(cover, (67, 670, 525, 704), "Edizione aggiornata al 18 novembre 2026", size=13, bold=True)
    text(cover, (51, 773, 544, 810), "Polizia di Stato · Centro Nautico e Sommozzatori", size=10, color=GREY)

    contents = document[1]
    text(contents, (51, 77, 544, 120), "Indice", size=25, bold=True)
    text(contents, (51, 127, 544, 172), "Seleziona un capitolo per aprirlo. Sono disponibili anche i segnalibri del lettore PDF.", size=10.5, color=GREY)
    outline = [[1, "Indice", 2]]
    for index, chapter in enumerate(chapters):
        top = 189 + index * 37
        target = positions[chapter["id"]]
        text(contents, (51, top, 504, top + 32), chapter["title"], size=10.6)
        text(contents, (507, top, 544, top + 32), str(target["page"] + 1), size=10.6, bold=True, color=BLUE, align=2)
        contents.draw_line((51, top + 30), (544, top + 30), color=LIGHT, width=0.6)
        contents.insert_link({"kind": fitz.LINK_GOTO, "from": fitz.Rect(51, top - 2, 544, top + 31),
                              "page": target["page"], "to": fitz.Point(51, target["y"] - 12)})
        outline.append([1, chapter["title"], target["page"] + 1])
    text(contents, (51, 716, 544, 773), "Il manuale distingue le funzioni già disponibili da quelle in preparazione. Gestione missioni mostra attualmente «Ci stiamo lavorando».", size=10, color=GREY)

    for index in range(1, len(document)):
        page = document[index]
        page.draw_line((51, 43), (544, 43), color=LIGHT, width=0.8)
        text(page, (51, 24, 544, 42), "SMZ · Manuale utente", size=8.5, color=GREY)
        page.draw_line((51, 793), (544, 793), color=LIGHT, width=0.8)
        text(page, (51, 801, 450, 822), "Edizione 18 novembre 2026", size=8.5, color=GREY)
        text(page, (463, 801, 544, 822), f"{index + 1} / {len(document)}", size=8.5, color=GREY, align=2)
    document.set_toc(outline)
    document.set_metadata({"title": "SMZ — Manuale utente", "author": "SMZ",
                           "subject": "Guida operativa aggiornata al 18 novembre 2026",
                           "keywords": "SMZ, manuale, servizi, immersioni, contabilità, backup",
                           "creator": "Genera-Manuale-Pdf.py"})
    document.xref_set_key(document.pdf_catalog(), "Lang", "(it-IT)")
    document.subset_fonts()
    output.parent.mkdir(parents=True, exist_ok=True)
    document.save(output, garbage=4, deflate=True)
    document.close()

    preview.mkdir(parents=True, exist_ok=True)
    with fitz.open(output) as check:
        text_all = "\n".join(page.get_text() for page in check)
        if "\ufffd" in text_all:
            raise RuntimeError("Il PDF contiene caratteri non riconosciuti.")
        page_details = []
        for index, page in enumerate(check):
            blocks = [block for block in page.get_text("blocks") if block[6] == 0]
            if not blocks:
                raise RuntimeError(f"Pagina {index + 1} priva di testo.")
            for block in blocks:
                if block[0] < 40 or block[2] > PAPER.width - 40 or block[1] < 18 or block[3] > PAPER.height - 15:
                    raise RuntimeError(f"Testo fuori margine a pagina {index + 1}: {block[4][:70]}")
            page_details.append({"page": index + 1, "characters": len(page.get_text()), "text_blocks": len(blocks)})
            page.get_pixmap(matrix=fitz.Matrix(0.7, 0.7), alpha=False).save(preview / f"pagina-{index + 1:02}.png")
        for chapter in chapters:
            target = positions[chapter["id"]]["page"]
            if " ".join(words(chapter["title"])) not in " ".join(words(check[target].get_text())):
                raise RuntimeError(f"Destinazione dell'indice errata: {chapter['title']}")
        if len(check[1].get_links()) != len(chapters):
            raise RuntimeError("Numero di collegamenti dell'indice non corrispondente.")
        table_pages = []
        for table in table_texts:
            containing = [index + 1 for index, page in enumerate(check)
                          if table in " ".join(words(page.get_text()))]
            if len(containing) != 1:
                raise RuntimeError("Una tabella è spezzata o non è completa nella stessa pagina.")
            table_pages.append(containing[0])
        expected = PlainText()
        expected.feed(body_html)
        expected_words = words(" ".join(expected.parts))
        actual_lines = []
        for page in list(check)[2:]:
            actual_lines.extend(line for line in page.get_text().splitlines()
                                if line.strip() not in {"SMZ · Manuale utente", "Edizione 18 novembre 2026"}
                                and not re.fullmatch(r"\d+ / \d+", line.strip()))
        actual_words = words(" ".join(actual_lines))
        missing = [" ".join(expected_words[a:b]) for kind, a, b, c, d in
                   difflib.SequenceMatcher(a=expected_words, b=actual_words, autojunk=False).get_opcodes()
                   if kind in {"delete", "replace"}]
        if missing:
            (preview / "testo-da-verificare.json").write_text(json.dumps(missing, ensure_ascii=False, indent=2), encoding="utf-8")
            raise RuntimeError(f"Verificare la completezza del testo: {len(missing)} differenze.")
        result = {"source": str(source), "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                  "pdf": str(output), "pdf_sha256": hashlib.sha256(output.read_bytes()).hexdigest(),
                  "pages": len(check), "chapters": len(chapters), "index_links": len(check[1].get_links()),
                  "outline_entries": len(check.get_toc()), "source_words_verified": len(expected_words),
                  "missing_text_fragments": len(missing), "table_count": len(table_ids), "table_pages": table_pages,
                  "page_details": page_details,
                  "chapter_pages": [{"title": c["title"], "page": positions[c["id"]]["page"] + 1} for c in chapters]}
    (preview / "verifica-pdf.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    (preview / "manuale.html").write_text(f"<html lang='it'><head><meta charset='utf-8'><style>{effective_css}</style></head><body>{body_html}</body></html>", encoding="utf-8")
    print(json.dumps({key: result[key] for key in ["pdf", "pages", "chapters", "index_links", "pdf_sha256"]}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=ROOT / "MANUALE_UTENTE_SMZ.md")
    parser.add_argument("--output", type=Path, default=ROOT / "dist/SMZ-Manuale-Utente-2026-11-18.pdf")
    parser.add_argument("--preview", type=Path, default=ROOT / "artifacts/manuale-utente-2026-11-18")
    options = parser.parse_args()
    generate(options.source.resolve(), options.output.resolve(), options.preview.resolve())

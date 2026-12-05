"""Builds the SEP490 v2 capstone reports (ISO/IEC 29110 templates) with python-docx.

Each report opens its official v2 template, keeps the cover, the table of contents field and the
styles, fills the Record of Changes and replaces every guidance paragraph after it with the content
written by the content modules. Tables use the formatting of the template tables: fixed layout,
single borders, header row filled FFE8E1 and repeated on every page.
"""
import os
import re
import sys

from docx import Document
from docx.enum.section import WD_ORIENT, WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt

HERE = os.path.dirname(os.path.abspath(__file__))
V2_DIR = os.path.abspath(os.path.join(HERE, ".."))
PROJECT_REPORT = os.path.abspath(os.path.join(V2_DIR, ".."))
OLD_DIR = os.path.join(PROJECT_REPORT, "Report")
OLD_BUILD = os.path.join(OLD_DIR, "build")
TEMPLATE_DIR = os.path.join(PROJECT_REPORT, "NewReportTemplete", "Report-20261128T042707Z-1-001", "Report")
TESTING_TEMPLATE_DIR = os.path.join(PROJECT_REPORT, "NewReportTemplete", "Report-20261107T105632Z-1-001", "Testing")
OLD_DIAGRAMS = os.path.join(OLD_DIR, "diagrams", "png")
NEW_DIAGRAMS = os.path.join(V2_DIR, "diagrams", "png")
SCREENS = os.path.join(OLD_DIR, "screenshots")
REPO = os.path.abspath(os.path.join(PROJECT_REPORT, "..", ".."))

if OLD_BUILD not in sys.path:
    sys.path.insert(0, OLD_BUILD)

HEADER_FILL = "FFE8E1"
SUB_FILL = "F7F7F7"
CAMPUS_LINE = "– Ho Chi Minh City, December 2026 –"
INLINE = re.compile(r"(\*\*[^*]+\*\*|`[^`]+`)")


def source_of(png_path):
    """Repository path of the PlantUML source of a rendered diagram, or of the screenshot itself."""
    name = os.path.splitext(os.path.basename(png_path))[0]
    for base, rel in ((os.path.join(V2_DIR, "diagrams", "src"), "Doc/Project_report/Report_v2/diagrams/src/"),
                      (os.path.join(OLD_DIR, "diagrams", "src"), "Doc/Project_report/Report/diagrams/src/")):
        if os.path.exists(os.path.join(base, name + ".puml")):
            return rel + name + ".puml"
    if png_path.startswith(SCREENS):
        return "Doc/Project_report/Report/screenshots/" + os.path.basename(png_path)
    return None


VIETNAMESE = re.compile("[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐ]")
GLOSSED = set()
_GLOSS = None


def gloss_of(label):
    """English meaning of a Vietnamese interface label quoted in bold (first occurrence per report)."""
    global _GLOSS
    if not VIETNAMESE.search(label):
        return None
    if _GLOSS is None:
        from report_lib import UI_GLOSS
        _GLOSS = {k.casefold(): v for k, v in UI_GLOSS.items()}
    return _GLOSS.get(re.sub(r"\s+", " ", label.replace("→", "").strip()).casefold())


def add_runs(paragraph, text, size=None, bold=None, italic=None):
    """Adds text with **bold** and `code` inline markup."""
    for part in INLINE.split(str(text)):
        if not part:
            continue
        if part.startswith("**") and part.endswith("**") and len(part) > 4:
            r = paragraph.add_run(part[2:-2])
            r.bold = True
            meaning = gloss_of(part[2:-2])
            if meaning and part[2:-2].casefold() not in GLOSSED:
                GLOSSED.add(part[2:-2].casefold())
                g = paragraph.add_run(" (" + meaning + ")")
                g.italic = True
                if size:
                    g.font.size = Pt(size)
        elif part.startswith("`") and part.endswith("`") and len(part) > 2:
            r = paragraph.add_run(part[1:-1])
            r.font.name = "Consolas"
            r._element.get_or_add_rPr().get_or_add_rFonts().set(qn("w:eastAsia"), "Consolas")
        else:
            r = paragraph.add_run(part)
            if bold is not None:
                r.bold = bold
        if size:
            r.font.size = Pt(size)
        if italic:
            r.italic = True
    return paragraph


# Cross-references of the v1.x text that changed in v2.0 (risk numbers of Report 2, backlog IDs that look like
# problem IDs). Applied to body text only, never to the Record of Changes, which keeps its history.
REF_FIXES = [
    ("Report 2, risk 17", "Report 2, risk R-07"), ("(risk 17)", "(risk R-07)"),
    ("Report 2, risk 4", "Report 2 §6, risk register"), (" – risk 13)", ")"),
    ("(risk 13)", "(Report 2 §6, risk register)"), ("(risk 19)", "(Report 2 §6, risk register)"),
    ("(PB-28)", "(backlog item PB-28 of the tracking workbook)"), ("(PB-27)", "(backlog item PB-27 of the tracking workbook)"),
    ("(PB-21)", "(backlog item PB-21 of the tracking workbook)"), ("(PB-22)", "(backlog item PB-22 of the tracking workbook)"),
    ("(PB-25)", "(backlog item PB-25 of the tracking workbook)"),
    ("Backlog item PB-22 for", "Backlog item PB-22 of the tracking workbook for"),
]


def fix_refs(text):
    text = "" if text is None else str(text)
    for a, b in REF_FIXES:
        text = text.replace(a, b)
    return text


def _text(el):
    return "".join(t.text or "" for t in el.iter(qn("w:t")))


def _cell_props(cell, width_dxa, fill=None):
    tcPr = cell._tc.get_or_add_tcPr()
    for old in tcPr.findall(qn("w:tcW")):
        tcPr.remove(old)
    w = OxmlElement("w:tcW")
    w.set(qn("w:w"), str(width_dxa))
    w.set(qn("w:type"), "dxa")
    tcPr.insert(0, w)
    if fill:
        shd = OxmlElement("w:shd")
        shd.set(qn("w:val"), "clear")
        shd.set(qn("w:color"), "auto")
        shd.set(qn("w:fill"), fill)
        tcPr.append(shd)


def _para_spacing(p, before=40, after=40):
    pPr = p._p.get_or_add_pPr()
    for old in pPr.findall(qn("w:spacing")):
        pPr.remove(old)
    sp = OxmlElement("w:spacing")
    sp.set(qn("w:before"), str(before))
    sp.set(qn("w:after"), str(after))
    pPr.append(sp)


def _table_props(tbl, widths_dxa):
    tblPr = tbl.tblPr
    for tag in ("w:tblStyle", "w:tblW", "w:tblInd", "w:tblBorders", "w:tblLayout", "w:tblCellMar", "w:tblLook", "w:jc"):
        for old in tblPr.findall(qn(tag)):
            tblPr.remove(old)
    w = OxmlElement("w:tblW")
    w.set(qn("w:w"), str(sum(widths_dxa)))
    w.set(qn("w:type"), "dxa")
    tblPr.append(w)
    jc = OxmlElement("w:jc")
    jc.set(qn("w:val"), "center")
    tblPr.append(jc)
    borders = OxmlElement("w:tblBorders")
    for side in ("top", "left", "bottom", "right", "insideH", "insideV"):
        b = OxmlElement("w:" + side)
        b.set(qn("w:val"), "single")
        b.set(qn("w:sz"), "4")
        b.set(qn("w:space"), "0")
        b.set(qn("w:color"), "auto")
        borders.append(b)
    tblPr.append(borders)
    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tblPr.append(layout)
    mar = OxmlElement("w:tblCellMar")
    for side in ("left", "right"):
        m = OxmlElement("w:" + side)
        m.set(qn("w:w"), "80")
        m.set(qn("w:type"), "dxa")
        mar.append(m)
    tblPr.append(mar)
    grid = tbl.tblGrid
    for gc, wd in zip(grid.findall(qn("w:gridCol")), widths_dxa):
        gc.set(qn("w:w"), str(wd))


def _repeat_header(row):
    trPr = row._tr.get_or_add_trPr()
    el = OxmlElement("w:tblHeader")
    trPr.append(el)


def _cant_split(row):
    trPr = row._tr.get_or_add_trPr()
    el = OxmlElement("w:cantSplit")
    trPr.append(el)


class V2Report:
    """One report built on its SEP490 v2 template."""

    def __init__(self, template_file, changes=None, final=False):
        self.doc = Document(os.path.join(TEMPLATE_DIR, template_file))
        GLOSSED.clear()
        self.fig_no = 0
        self.tbl_no = 0
        self.final = final
        self.body = self.doc.element.body
        if final:
            self._prepare_final()
        else:
            self._prepare(changes or [])

    # ------------------------------------------------------------------ template handling
    def _set_text(self, p_el, text):
        ts = list(p_el.iter(qn("w:t")))
        if not ts:
            return
        ts[0].text = text
        for t in ts[1:]:
            t.text = ""

    def _prepare(self, changes):
        children = list(self.body.iterchildren())
        for el in children:
            if el.tag == qn("w:p") and "<Campus>" in _text(el):
                self._set_text(el, CAMPUS_LINE)
        table = self.doc.tables[0]
        self._fill_changes(table, changes)
        children = list(self.body.iterchildren())
        idx = children.index(table._tbl)
        cut = idx + 2  # keep the legend "*A - Added M - Modified D - Deleted"
        sect = self.body.find(qn("w:sectPr"))
        for el in children[cut:]:
            if el is not sect:
                self.body.remove(el)

    def _fill_changes(self, table, changes):
        rows = table.rows
        while len(rows) - 1 < len(changes):
            import copy
            new = copy.deepcopy(rows[-1]._tr)
            rows[-1]._tr.addnext(new)
            rows = table.rows
        widths = [int(w * 567) for w in (2.3, 1.3, 3.1, 8.8)]
        for gc, wd in zip(table._tbl.tblGrid.findall(qn("w:gridCol")), widths):
            gc.set(qn("w:w"), str(wd))
        for row in rows:
            for i, cell in enumerate(row.cells[:4]):
                tcPr = cell._tc.get_or_add_tcPr()
                for old in tcPr.findall(qn("w:tcW")):
                    old.set(qn("w:w"), str(widths[i]))
                    old.set(qn("w:type"), "dxa")
        for k, row in enumerate(rows[1:]):
            vals = changes[k] if k < len(changes) else ("", "", "", "")
            for c, v in enumerate(vals):
                cell = row.cells[c]
                for p in cell.paragraphs[1:]:
                    p._element.getparent().remove(p._element)
                para = cell.paragraphs[0]
                for r in list(para.runs):
                    r._element.getparent().remove(r._element)
                if v:
                    add_runs(para, v, size=10)

    def _prepare_final(self):
        """Report 7: fill the cover tables and keep everything up to the table of contents."""
        children = list(self.body.iterchildren())
        stop = None
        for i, el in enumerate(children):
            if el.tag == qn("w:p") and _text(el).strip() == "Abstract":
                stop = i
                break
        sect = self.body.find(qn("w:sectPr"))
        for el in children[stop:]:
            if el is not sect:
                self.body.remove(el)

    # ------------------------------------------------------------------ content API
    def h1(self, text):
        return self.doc.add_heading(text, level=1)

    def h2(self, text):
        return self.doc.add_heading(text, level=2)

    def h3(self, text):
        return self.doc.add_heading(text, level=3)

    def h4(self, text):
        return self.doc.add_heading(text, level=4)

    def page_break(self):
        p = self.doc.add_paragraph()
        p.add_run().add_break(WD_BREAK.PAGE)

    def p(self, text, bold=None, italic=None, align="justify", size=None, after=6, keep_next=False):
        para = self.doc.add_paragraph()
        add_runs(para, fix_refs(text), size=size, bold=bold, italic=italic)
        if align == "center":
            para.alignment = WD_ALIGN_PARAGRAPH.CENTER
        elif align == "justify":
            para.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        para.paragraph_format.space_after = Pt(after)
        if keep_next:
            para.paragraph_format.keep_with_next = True
        return para

    def na(self, reason):
        return self.p("Not applicable – " + reason)

    def label(self, name, text):
        para = self.doc.add_paragraph()
        r = para.add_run(name + ". ")
        r.bold = True
        add_runs(para, fix_refs(text))
        para.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        para.paragraph_format.space_after = Pt(4)
        return para

    def _list_para(self, marker, text, indent=0.9):
        para = self.doc.add_paragraph(style="List Paragraph")
        para.add_run(marker + "\t")
        add_runs(para, fix_refs(text))
        pf = para.paragraph_format
        pf.left_indent = Cm(indent)
        pf.first_line_indent = Cm(-0.6)
        pf.tab_stops.add_tab_stop(Cm(indent))
        pf.space_before = Pt(0)
        pf.space_after = Pt(2)
        para.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        return para

    def bullets(self, items):
        for it in items:
            self._list_para("•", it)

    def numbered(self, items, start=1):
        for k, it in enumerate(items, start):
            self._list_para("%d." % k, it)

    def code(self, lines, size=8.5):
        """Monospaced block (pseudocode, folder trees, commands)."""
        for line in lines:
            para = self.doc.add_paragraph()
            r = para.add_run(line if line else " ")
            r.font.name = "Consolas"
            r._element.get_or_add_rPr().get_or_add_rFonts().set(qn("w:eastAsia"), "Consolas")
            r.font.size = Pt(size)
            pf = para.paragraph_format
            pf.space_before = Pt(0)
            pf.space_after = Pt(0)
            pf.left_indent = Cm(0.4)
        sp = self.doc.add_paragraph()
        sp.paragraph_format.space_after = Pt(2)

    def caption_table(self, text):
        self.tbl_no += 1
        para = self.doc.add_paragraph()
        r = para.add_run("Table %d. %s" % (self.tbl_no, text))
        r.bold = True
        r.italic = True
        r.font.size = Pt(10)
        para.alignment = WD_ALIGN_PARAGRAPH.CENTER
        para.paragraph_format.keep_with_next = True
        para.paragraph_format.space_before = Pt(6)
        para.paragraph_format.space_after = Pt(3)
        return self.tbl_no

    def next_table(self):
        return self.tbl_no + 1

    def next_figure(self):
        return self.fig_no + 1

    def table(self, headers, rows, widths=None, caption=None, size=9.5, first_col_bold=False, sub_rows=(), total_cm=15.5):
        if caption:
            self.caption_table(caption)
        n = len(headers)
        if not widths:
            widths = [1.0] * n
        scale = total_cm / float(sum(widths))
        dxa = [int(round(w * scale * 567)) for w in widths]
        t = self.doc.add_table(rows=1, cols=n)
        t.alignment = WD_TABLE_ALIGNMENT.CENTER
        t.autofit = False
        _table_props(t._tbl, dxa)
        hdr = t.rows[0]
        _repeat_header(hdr)
        for i, h in enumerate(headers):
            cell = hdr.cells[i]
            _cell_props(cell, dxa[i], HEADER_FILL)
            para = cell.paragraphs[0]
            add_runs(para, h, size=size, bold=True)
            _para_spacing(para)
        for ri, row in enumerate(rows):
            r = t.add_row()
            _cant_split(r)
            for i in range(n):
                v = row[i] if i < len(row) else ""
                cell = r.cells[i]
                _cell_props(cell, dxa[i], SUB_FILL if ri in sub_rows else None)
                lines = fix_refs(v).split("\n")
                for li, line in enumerate(lines):
                    para = cell.paragraphs[0] if li == 0 else cell.add_paragraph()
                    add_runs(para, line, size=size, bold=True if (first_col_bold and i == 0) else None)
                    _para_spacing(para, 20, 20)
        sp = self.doc.add_paragraph()
        sp.paragraph_format.space_after = Pt(2)
        return t

    def kv(self, rows, caption=None, widths=(4.2, 11.3), size=9.5, headers=("Field", "Content")):
        """Two-column table in the form of the template tables (Field | Content)."""
        return self.table(list(headers), [list(r) for r in rows], widths=list(widths), caption=caption, size=size,
                          first_col_bold=True)

    # ------------------------------------------------------------------ figures
    def _new_section(self, landscape):
        body = self.body
        carried = []
        if landscape:
            while True:
                last = body[-2] if len(body) > 1 else None
                if last is None or last.tag != qn("w:p"):
                    break
                style = last.find(qn("w:pPr") + "/" + qn("w:pStyle"))
                if style is None or not style.get(qn("w:val"), "").lower().startswith("heading"):
                    break
                body.remove(last)
                carried.insert(0, last)
        sec = self.doc.add_section(WD_SECTION.NEW_PAGE)
        for el in carried:
            body.find(qn("w:sectPr")).addprevious(el)
        is_land = sec.orientation == WD_ORIENT.LANDSCAPE
        if landscape != is_land:
            w, h = sec.page_width, sec.page_height
            sec.orientation = WD_ORIENT.LANDSCAPE if landscape else WD_ORIENT.PORTRAIT
            sec.page_width, sec.page_height = h, w
        return sec

    def figure(self, path, caption, width_cm=15.5, max_height_cm=21.0, landscape=None, source=None):
        if not os.path.isabs(path):
            for base in (NEW_DIAGRAMS, OLD_DIAGRAMS, SCREENS):
                cand = os.path.join(base, path)
                if os.path.exists(cand):
                    path = cand
                    break
        if not os.path.exists(path):
            raise FileNotFoundError(path)
        from PIL import Image
        with Image.open(path) as im:
            w, h = im.size
        width = width_cm
        if h / w * width > max_height_cm:
            width = max_height_cm * w / h
        is_diagram = path.startswith(OLD_DIAGRAMS) or path.startswith(NEW_DIAGRAMS)
        scale = width / (w / 200.0 * 2.54)
        if landscape is None:
            landscape = is_diagram and w / h >= 1.4 and scale < 0.5
        if landscape:
            self._new_section(True)
            # usable landscape area of the template page (Letter, 2.54 cm margins) less room for the caption
            width = 22.8
            if h / w * width > 15.0:
                width = 15.0 * w / h
        para = self.doc.add_paragraph()
        para.alignment = WD_ALIGN_PARAGRAPH.CENTER
        para.paragraph_format.keep_with_next = True
        para.add_run().add_picture(path, width=Cm(width))
        self.fig_no += 1
        src = source if source is not None else source_of(path)
        text = "Figure %d. %s" % (self.fig_no, caption.rstrip("."))
        text += "." + (" Source: %s." % src if src else "")
        cap = self.doc.add_paragraph()
        r = cap.add_run(text)
        r.italic = True
        r.font.size = Pt(9.5)
        cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
        cap.paragraph_format.space_after = Pt(8)
        if landscape:
            self._new_section(False)
        return self.fig_no

    def references(self, items):
        for k, it in enumerate(items, 1):
            para = self.doc.add_paragraph()
            add_runs(para, "[%d] %s" % (k, it))
            para.paragraph_format.left_indent = Cm(0.8)
            para.paragraph_format.first_line_indent = Cm(-0.8)
            para.paragraph_format.space_after = Pt(3)

    # ------------------------------------------------------------------ footer and save
    @staticmethod
    def _field(paragraph, instr, size=9):
        def fld(kind):
            r = paragraph.add_run()
            r.font.size = Pt(size)
            el = OxmlElement("w:fldChar")
            el.set(qn("w:fldCharType"), kind)
            r._element.append(el)
        fld("begin")
        r = paragraph.add_run()
        r.font.size = Pt(size)
        it = OxmlElement("w:instrText")
        it.set(qn("xml:space"), "preserve")
        it.text = " %s " % instr
        r._element.append(it)
        fld("separate")
        r = paragraph.add_run("1")
        r.font.size = Pt(size)
        fld("end")

    def footer(self, short_title):
        for idx, section in enumerate(self.doc.sections):
            section.different_first_page_header_footer = (idx == 0)
            section.header.is_linked_to_previous = False
            section.footer.is_linked_to_previous = False
            hdr = section.header._element
            for child in list(hdr):
                hdr.remove(child)
            hdr.append(OxmlElement("w:p"))
            hp = section.header.paragraphs[0]
            run = hp.add_run("PickleVerse (PKV) – GFA26SE111        %s" % short_title)
            run.font.size = Pt(9)
            run.italic = True
            hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
            ftr = section.footer._element
            for child in list(ftr):
                ftr.remove(child)
            ftr.append(OxmlElement("w:p"))
            fp = section.footer.paragraphs[0]
            fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
            r = fp.add_run("Page ")
            r.font.size = Pt(9)
            self._field(fp, "PAGE")
            r = fp.add_run(" of ")
            r.font.size = Pt(9)
            self._field(fp, "NUMPAGES")

    def save(self, filename, short_title):
        self.footer(short_title)
        core = self.doc.core_properties
        core.author = "GFA26SE111"
        core.last_modified_by = "Nguyễn Gia Huy"
        import datetime
        core.created = datetime.datetime(2026, 12, 1, 9, 0, 0)
        core.modified = datetime.datetime(2026, 12, 1, 9, 0, 0)
        core.title = os.path.splitext(filename)[0]
        core.subject = "PickleVerse – Multiplayer Pickleball Skill-Training and Match Game with AI Coaching"
        out = os.path.join(V2_DIR, filename)
        self.doc.save(out)
        return out

p = "v2lib.py"
s = open(p, encoding="utf-8").read()
s = s.replace('''def _text(el):''', '''# Cross-references of the v1.x text that changed in v2.0 (risk numbers of Report 2, backlog IDs that look like
# problem IDs). Applied to body text only, never to the Record of Changes, which keeps its history.
REF_FIXES = [
    ("Report 2, risk 17", "Report 2, risk R-07"), ("(risk 17)", "(risk R-07)"),
    ("Report 2, risk 4", "Report 2 §6, risk register"), (" – risk 13)", ")"),
    ("(risk 13)", "(Report 2 §6, risk register)"), ("(risk 19)", "(Report 2 §6, risk register)"),
    ("(PB-28)", "(backlog item PB-28 of the tracking workbook)"), ("(PB-27)", "(backlog item PB-27 of the tracking workbook)"),
    ("(PB-21)", "(backlog item PB-21 of the tracking workbook)"), ("(PB-22)", "(backlog item PB-22 of the tracking workbook)"),
    ("(PB-25)", "(backlog item PB-25 of the tracking workbook)"), ("(backlog PB-04)", "(backlog item PB-04 of the tracking workbook)"),
    ("Backlog item PB-22 for", "Backlog item PB-22 of the tracking workbook for"),
]


def fix_refs(text):
    text = str(text)
    for a, b in REF_FIXES:
        text = text.replace(a, b)
    return text


def _text(el):''')
s = s.replace('''        para = self.doc.add_paragraph()
        add_runs(para, text, size=size, bold=bold, italic=italic)
        if align == "center":''', '''        para = self.doc.add_paragraph()
        add_runs(para, fix_refs(text), size=size, bold=bold, italic=italic)
        if align == "center":''')
s = s.replace('''        r = para.add_run(name + ". ")
        r.bold = True
        add_runs(para, text)''', '''        r = para.add_run(name + ". ")
        r.bold = True
        add_runs(para, fix_refs(text))''')
s = s.replace('''        para.add_run(marker + "\t")
        add_runs(para, text)''', '''        para.add_run(marker + "\t")
        add_runs(para, fix_refs(text))''')
s = s.replace('''                lines = str(v).split("\n")''', '''                lines = fix_refs(v).split("\n")''')
assert s.count("fix_refs(") >= 5, s.count("fix_refs(")
open(p, "w", encoding="utf-8").write(s)
p = "r6.py"
s = open(p, encoding="utf-8").read()
s = s.replace('r.table(["Problem", "Cause", "Resolution"], t["rows"]', 'r.table(["Problem", "Cause", "Resolution"], [[a, b, clean(c)] for a, b, c in t["rows"]]')
open(p, "w", encoding="utf-8").write(s)
print("ok")

"""Runs the old report generators against a recorder and stores every heading, paragraph, table and figure as JSON."""
import sys, os, json, importlib
BUILD = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Report", "build"))
sys.path.insert(0, BUILD)
os.chdir(BUILD)
import report_lib

class Rec:
    def __init__(self, *a, **k):
        self.ev = []; self.tbl_no = 0; self.fig_no = 0; self.num_prefix = ""; self.figures = []; self.tables = []
        self.changes = a[2] if len(a) > 2 else k.get("changes")
        self.doc = None
    def _e(self, kind, **kw): self.ev.append(dict(kind=kind, **kw))
    def h1(self, t): self._e("h1", text=t)
    def h2(self, t): self._e("h2", text=t)
    def h3(self, t): self._e("h3", text=t)
    def h4(self, t): self._e("h4", text=t)
    def p(self, t, **k): self._e("p", text=t)
    def label(self, n, t): self._e("label", name=n, text=t)
    def bullets(self, items): self._e("bullets", items=list(items))
    def numbered(self, items): self._e("numbered", items=list(items))
    def page_break(self): pass
    def caption_table(self, t): self.tbl_no += 1; self._e("tcap", text=t, no=self.tbl_no); return self.tbl_no
    def table(self, headers, rows, widths=None, caption=None, **k):
        if caption: self.tbl_no += 1
        self._e("table", headers=list(headers), rows=[[str(c) for c in r] for r in rows], caption=caption, no=self.tbl_no if caption else None)
    def figure(self, path, caption, **k): self.fig_no += 1; self._e("figure", path=path, caption=caption, no=self.fig_no); return self.fig_no
    def ui_glossary(self, caption): self.tbl_no += 1; self._e("glossary", caption=caption)
    def references(self, items): self._e("references", items=list(items))
    def header_footer(self, *a): pass
    def save(self, *a, **k): return "recorded"
    def __getattr__(self, name):
        def f(*a, **k): self._e("call", name=name, args=[str(x)[:200] for x in a])
        return f

report_lib.Report = Rec
out = {}
for mod in sys.argv[1:]:
    rec_holder = []
    orig = Rec.__init__
    def init(self, *a, **k):
        orig(self, *a, **k); rec_holder.append(self)
    Rec.__init__ = init
    try:
        m = importlib.import_module(mod)
        data = {"events": [e for r in rec_holder for e in r.ev], "changes": [list(c) for r in rec_holder for c in (r.changes or [])]}
        json.dump(data, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "old", mod + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(mod, len(data["events"]), "events")
    except Exception as ex:
        import traceback; traceback.print_exc(); print(mod, "FAILED", ex)
    Rec.__init__ = orig

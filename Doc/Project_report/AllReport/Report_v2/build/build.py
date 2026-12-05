"""Builds the SEP490 v2 reports: python build.py r1 r2 ... (default: all)."""
import importlib
import sys

from v2lib import V2Report

ORDER = ["r1", "r2", "r3", "r4", "r5", "r6", "r7"]


def build(name):
    m = importlib.import_module(name)
    if name == "r7":
        return m.build()
    r = V2Report(m.TEMPLATE, m.changes())
    m.write(r)
    out = r.save(m.OUT, m.TITLE)
    print(name, "->", out, "tables", r.tbl_no, "figures", r.fig_no)
    return out


if __name__ == "__main__":
    for n in (sys.argv[1:] or ORDER):
        build(n)

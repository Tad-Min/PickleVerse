"""Parses the functional requirement sections of Report 3 v1.7 from the recorded generator events."""
import re

import pkv


def frs():
    ev = pkv.recorded("gen_r3")["events"]
    out, cur, mode = {}, None, None
    for e in ev:
        k = e["kind"]
        if k == "h4" and re.match(r"FR-\d\d ", e["text"]):
            code = e["text"][:5]
            cur = out[code] = {"code": code, "title": e["text"][6:], "labels": {}, "normal": [], "exceptions": [],
                               "fields": None, "layout": None, "figs": [], "paras": []}
            mode = None
        elif k in ("h1", "h2", "h3") or (k == "h4" and not e["text"].startswith("FR-")):
            cur = None
        elif cur is None:
            continue
        elif k == "label":
            cur["labels"][e["name"]] = e["text"]
        elif k == "p":
            t = e["text"].strip()
            if t.startswith("Normal flow"):
                mode = "normal"
            elif t.startswith("Alternative and exception"):
                mode = "exc"
            elif t.startswith("**Screen layout**") or t.startswith("**Function details**"):
                pass
            else:
                cur["paras"].append(t)
        elif k == "numbered":
            (cur["normal"] if mode != "exc" else cur["exceptions"]).extend(e["items"])
        elif k == "bullets":
            (cur["exceptions"] if mode == "exc" else cur["paras"]).extend(e["items"])
        elif k == "table":
            cap = e.get("caption") or ""
            if "data fields" in cap:
                cur["fields"] = e
            elif "layout" in cap:
                cur["layout"] = e
        elif k == "figure":
            cur["figs"].append((e["path"], e["caption"]))
    return out


def brs_of(fr):
    return re.findall(r"BR-\d\d", fr["labels"].get("Business rules", "") + " " + " ".join(fr["normal"] + fr["exceptions"]))


def ucs():
    t = pkv.old_table("gen_r3", "Use case descriptions")
    return [dict(id=r[0], name=r[1], actors=r[2], desc=r[3], fr=r[4]) for r in t["rows"]]


if __name__ == "__main__":
    for code, f in frs().items():
        print("==", code, f["title"])
        for k, v in f["labels"].items():
            print("  [%s] %s" % (k, v[:600]))
        print("  N:", " | ".join(x[:160] for x in f["normal"]))
        print("  E:", " | ".join(x[:160] for x in f["exceptions"]))
        if f["paras"]:
            print("  P:", " | ".join(x[:200] for x in f["paras"]))

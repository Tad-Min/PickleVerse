"""Entity relationship diagrams for Report 4 v2 in the Visual Paradigm look (see vpdraw.py for the shared canvas).

Logical ERD: a rounded orange entity per table with the table name, then one row per column with its keys (PK, FK,
UK), its name (primary key bold, foreign key italic) and its data type. Crow's-foot relationships are drawn solid
when they are identifying (the foreign key is part of the primary key) and dashed otherwise, as Visual Paradigm does.
Conceptual ERD: green rounded entities with the name only and relationships labelled in business language.
"""
import math

from vpdraw import Canvas, GREEN, GREY, ORANGE, ORANGE_LIGHT, WHITE, tw


class Box:
    def __init__(self, name, x, y, w, h):
        self.name, self.x, self.y, self.w, self.h = name, x, y, w, h

    def anchor(self, side, f=0.5):
        if side == "left":
            return (self.x, self.y + self.h * f)
        if side == "right":
            return (self.x + self.w, self.y + self.h * f)
        if side == "top":
            return (self.x + self.w * f, self.y)
        return (self.x + self.w * f, self.y + self.h)


def route(a, b, sa=None, fa=None, sb=None, fb=None, via=None):
    """Orthogonal path from box a to box b. Without hints a straight line is used where the boxes overlap, otherwise
    an L-shaped line; sides (sa, sb), fractions along the side (fa, fb) and waypoints (via) override this."""
    if via is not None:
        return [a.anchor(sa, 0.5 if fa is None else fa)] + list(via) + [b.anchor(sb, 0.5 if fb is None else fb)]
    ox0, ox1 = max(a.x, b.x), min(a.x + a.w, b.x + b.w)
    oy0, oy1 = max(a.y, b.y), min(a.y + a.h, b.y + b.h)
    if sa is None and sb is None:
        if ox1 - ox0 >= 16 and oy1 - oy0 <= 0:
            x = (ox0 + ox1) / 2
            if a.y + a.h <= b.y:
                return [(x, a.y + a.h), (x, b.y)]
            return [(x, a.y), (x, b.y + b.h)]
        if oy1 - oy0 >= 10:
            y = (oy0 + oy1) / 2
            if a.x + a.w <= b.x:
                return [(a.x + a.w, y), (b.x, y)]
            return [(a.x, y), (b.x + b.w, y)]
        sa = "right" if b.x > a.x + a.w else "left"
        sb = "top" if b.y > a.y else "bottom"
    if sa is None:
        sa = "right" if b.x > a.x + a.w else "left" if b.x + b.w < a.x else ("bottom" if b.y > a.y else "top")
    if sb is None:
        sb = "left" if a.x > b.x + b.w else "right" if a.x + a.w < b.x else ("top" if a.y > b.y else "bottom")
    pa = a.anchor(sa, 0.5 if fa is None else fa)
    pb = b.anchor(sb, 0.5 if fb is None else fb)
    ha, hb = sa in ("left", "right"), sb in ("left", "right")
    if ha and hb:
        if abs(pa[1] - pb[1]) < 0.5:
            return [pa, pb]
        mx = (pa[0] + pb[0]) / 2
        return [pa, (mx, pa[1]), (mx, pb[1]), pb]
    if not ha and not hb:
        if abs(pa[0] - pb[0]) < 0.5:
            return [pa, pb]
        my = (pa[1] + pb[1]) / 2
        return [pa, (pa[0], my), (pb[0], my), pb]
    if ha:
        return [pa, (pb[0], pa[1]), pb]
    return [pa, (pa[0], pb[1]), pb]


def _out(points, at_start):
    (x1, y1), (x2, y2) = (points[0], points[1]) if at_start else (points[-1], points[-2])
    L = math.hypot(x2 - x1, y2 - y1) or 1
    return ((x2 - x1) / L, (y2 - y1) / L)


def relationship(c, points, end_a, end_b, dashed=False, label=None, label_at=None, label_dir=None):
    c.line(points, lw=0.7, dash=(3, 2) if dashed else None)
    c.crow_end(points[0], _out(points, True), end_a)
    c.crow_end(points[-1], _out(points, False), end_b)
    if not label:
        return
    rows = label.split("\n")
    w = max(tw(r, 6.4, italic=True) for r in rows)
    h = len(rows) * 6.4 * 1.18
    if label_at is None:
        segs = list(zip(points, points[1:]))
        (x1, y1), (x2, y2) = max(segs, key=lambda s: math.hypot(s[1][0] - s[0][0], s[1][1] - s[0][1]))
        label_at = ((x1 + x2) / 2, (y1 + y2) / 2)
        if label_dir is None:
            label_dir = "right" if abs(x2 - x1) < abs(y2 - y1) else "above"
    x, y = label_at
    label_dir = label_dir or "above"
    if label_dir == "right":
        bx, by = x + 3, y - h / 2
    elif label_dir == "left":
        bx, by = x - 3 - w, y - h / 2
    elif label_dir == "below":
        bx, by = x - w / 2, y + 2
    elif label_dir == "center":
        bx, by = x - w / 2, y - h / 2
    else:
        bx, by = x - w / 2, y - h - 2
    c.rect(bx - 1.5, by - 0.5, w + 3, h + 1.5, fill=WHITE, outline=None)
    c.lines(bx, by, rows, 6.4, italic=True, align="left")


class LogicalErd:
    FONT = 6.3
    ROW = 8.2
    HEAD = 12.5
    TAG = 5.2

    def __init__(self, tables, focus, refs=()):
        self.T = tables
        self.focus = list(focus)
        self.refs = list(refs)
        self.boxes = {}
        self.routes = {}

    def _cols(self, name):
        t = self.T[name.lower()]
        return [c for c in t["columns"] if c["pk"]] if name in self.refs else t["columns"]

    @staticmethod
    def tag(c):
        return " ".join(k for k, v in (("PK", c["pk"]), ("FK", c["fk"]), ("UK", c["uk"] and not c["pk"])) if v)

    def size(self, name):
        cols = self._cols(name)
        tagw = max([tw(self.tag(c), self.TAG, True) for c in cols] + [9]) + 4
        namew = max(tw(c["name"], self.FONT, c["pk"], c["fk"] and not c["pk"]) for c in cols)
        typew = max(tw(c["type"], self.FONT) for c in cols)
        w = max(tw(self.T[name.lower()]["name"], 7.0, True) + 14, 5 + tagw + namew + 8 + typew + 6)
        h = self.HEAD + len(cols) * self.ROW + 4 + (self.ROW if name in self.refs else 0)
        return w, h, tagw, namew

    def place(self, name, x, y, w=None):
        bw, bh, _, _ = self.size(name)
        self.boxes[name] = Box(name, x, y, max(bw, w or 0), bh)
        return self.boxes[name]

    def relations(self):
        out = []
        for name in self.focus:
            t = self.T[name.lower()]
            for cols, ref in t["fks"]:
                target = next((n for n in self.boxes if n.lower() == ref.lower()), None)
                if target is None:
                    continue
                info = [c for c in t["columns"] if c["name"] in cols]
                mandatory = all(c["notnull"] for c in info)
                pk = set(t["pk"])
                one_to_one = set(cols) == pk or any(set(u) == set(cols) for u in t["uks"])
                identifying = set(cols) <= pk
                out.append((name, target, tuple(cols), "zero_one" if one_to_one else "many",
                            "one" if mandatory else "zero_one", not identifying))
        return out

    def draw(self, path, width, height):
        c = Canvas(width, height)
        for child, parent, cols, end_child, end_parent, dashed in self.relations():
            spec = self.routes.get((child, parent, cols)) or self.routes.get((child, parent)) or {}
            pts = route(self.boxes[child], self.boxes[parent], spec.get("sa"), spec.get("fa"), spec.get("sb"), spec.get("fb"), spec.get("via"))
            relationship(c, pts, end_child, end_parent, dashed=dashed)
        for name, b in self.boxes.items():
            self._entity(c, name, b)
        return c.save(path)

    def _entity(self, c, name, b):
        ref = name in self.refs
        c.rect(b.x, b.y, b.w, b.h, fill=ORANGE_LIGHT if ref else ORANGE, r=4)
        c.text(b.x + b.w / 2, b.y + 2.8, self.T[name.lower()]["name"], 7.0, bold=True, anchor="ma")
        c.line([(b.x, b.y + self.HEAD), (b.x + b.w, b.y + self.HEAD)])
        _, _, tagw, namew = self.size(name)
        y = b.y + self.HEAD + 2.2
        for col in self._cols(name):
            t = self.tag(col)
            if t:
                c.text(b.x + 4, y + 1.0, t, self.TAG, bold=True, color=(120, 40, 0))
            c.text(b.x + 4 + tagw, y, col["name"], self.FONT, bold=col["pk"], italic=col["fk"] and not col["pk"])
            c.text(b.x + 4 + tagw + namew + 8, y, col["type"], self.FONT, color=(60, 60, 60))
            y += self.ROW
        if ref:
            c.text(b.x + 4 + tagw, y - 1.5, "…", self.FONT, color=GREY)


class ConceptualErd:
    def __init__(self):
        self.boxes = {}
        self.rels = []

    def place(self, name, x, y, w=None, h=20):
        self.boxes[name] = Box(name, x, y, w or tw(name, 7.2, True) + 16, h)
        return self.boxes[name]

    def rel(self, a, end_a, b, end_b, label, **spec):
        self.rels.append((a, end_a, b, end_b, label, spec))

    def draw(self, path, width, height):
        c = Canvas(width, height)
        for a, end_a, b, end_b, label, spec in self.rels:
            if spec.get("loop"):
                box = self.boxes[a]
                x0 = box.x + box.w * spec.get("fx", 0.3)
                x1 = x0 + spec.get("lw", 20)
                depth = spec.get("depth", 16)
                if spec["loop"] == "bottom":
                    yb = box.y + box.h
                    pts = [(x0, yb), (x0, yb + depth), (x1, yb + depth), (x1, yb)]
                else:
                    yb = box.y
                    pts = [(x0, yb), (x0, yb - depth), (x1, yb - depth), (x1, yb)]
                relationship(c, pts, end_a, end_b, label=label, label_at=spec.get("at", ((x0 + x1) / 2, pts[1][1])),
                             label_dir=spec.get("dir", "below" if spec["loop"] == "bottom" else "above"))
                continue
            pts = route(self.boxes[a], self.boxes[b], spec.get("sa"), spec.get("fa"), spec.get("sb"), spec.get("fb"), spec.get("via"))
            relationship(c, pts, end_a, end_b, label=label, label_at=spec.get("at"), label_dir=spec.get("dir"))
        for name, b in self.boxes.items():
            c.rect(b.x, b.y, b.w, b.h, fill=GREEN, r=5)
            c.text(b.x + b.w / 2, b.y + b.h / 2, name, 7.2, bold=True, anchor="mm")
        return c.save(path)

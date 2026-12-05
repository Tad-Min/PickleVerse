"""Small drawing library for the Report 4 v2 diagrams in the notation and look of Visual Paradigm.

Visual Paradigm draws UML shapes (lifelines, activations, components, nodes, artifacts) with a light-blue fill
(122, 207, 245) and thin black outlines, and ERD entities as rounded boxes (orange in the logical/physical model,
light green in the conceptual model) joined by crow's-foot lines: solid for identifying and dashed for
non-identifying relationships. One drawing unit is one typographic point at the printed size, so the font sizes
below are the sizes on paper.
"""
import math
import re

from PIL import Image, ImageDraw, ImageFont

PX = 5            # output pixels per point (360 dpi)
SS = 2            # supersampling factor
K = PX * SS       # drawing pixels per point

BLACK = (0, 0, 0)
GREY = (110, 110, 110)
WHITE = (255, 255, 255)
BLUE = (122, 207, 245)        # Visual Paradigm UML fill
BLUE_LIGHT = (196, 234, 251)  # nested execution environment
ORANGE = (245, 182, 122)      # Visual Paradigm ERD entity (logical / physical)
ORANGE_LIGHT = (252, 228, 205)
GREEN = (226, 240, 140)       # Visual Paradigm conceptual entity
NOTE = (255, 255, 196)
LW = 0.7

_FONTS = {}


def font(size, bold=False, italic=False):
    key = (size, bold, italic)
    if key not in _FONTS:
        name = {(False, False): "arial.ttf", (True, False): "arialbd.ttf", (False, True): "ariali.ttf", (True, True): "arialbi.ttf"}[(bold, italic)]
        _FONTS[key] = ImageFont.truetype("C:/Windows/Fonts/" + name, max(1, int(round(size * K))))
    return _FONTS[key]


def tw(s, size=7.5, bold=False, italic=False):
    return font(size, bold, italic).getlength(s) / K


def wrap(text, width, size=7.5, bold=False):
    """Greedy wrap to the given width in points; a line may break after a space or an opening parenthesis."""
    out = []
    for para in text.split(chr(10)):
        cur = ""
        pieces = [x for x in re.split(r"(?<=[ (])", para) if x]
        for k, piece in enumerate(pieces):
            cand = cur + piece
            rest = "".join(pieces[k:]).strip()
            limit = width * 1.2 if len(rest) <= 10 else width
            if cur.strip() and tw(cand.rstrip(), size, bold) > limit:
                out.append(cur.rstrip())
                cur = piece
            else:
                cur = cand
        out.append(cur.rstrip())
    return out


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new("RGB", (int(math.ceil(w * K)), int(math.ceil(h * K))), WHITE)
        self.d = ImageDraw.Draw(self.im)

    # ------------------------------------------------------------------ primitives
    @staticmethod
    def _p(x, y):
        return (x * K, y * K)

    def rect(self, x, y, w, h, fill=None, outline=BLACK, lw=LW, r=0, dash=None):
        box = [x * K, y * K, (x + w) * K, (y + h) * K]
        if dash:
            if fill:
                self.d.rounded_rectangle(box, radius=r * K, fill=fill)
            self.line([(x, y), (x + w, y), (x + w, y + h), (x, y + h), (x, y)], lw=lw, dash=dash, color=outline)
            return
        if r:
            self.d.rounded_rectangle(box, radius=r * K, fill=fill, outline=outline, width=max(1, round(lw * K)))
        else:
            self.d.rectangle(box, fill=fill, outline=outline, width=max(1, round(lw * K)))

    def poly(self, pts, fill=None, outline=BLACK, lw=LW):
        q = [self._p(*p) for p in pts]
        if fill:
            self.d.polygon(q, fill=fill)
        if outline:
            self.d.line(q + [q[0]], fill=outline, width=max(1, round(lw * K)), joint="curve")

    def ellipse(self, cx, cy, rx, ry, fill=None, outline=BLACK, lw=LW):
        self.d.ellipse([(cx - rx) * K, (cy - ry) * K, (cx + rx) * K, (cy + ry) * K], fill=fill, outline=outline,
                       width=max(1, round(lw * K)))

    def arc(self, cx, cy, r, start, end, lw=LW, color=BLACK):
        self.d.arc([(cx - r) * K, (cy - r) * K, (cx + r) * K, (cy + r) * K], start, end, fill=color, width=max(1, round(lw * K)))

    def line(self, pts, lw=LW, dash=None, color=BLACK):
        width = max(1, round(lw * K))
        if not dash:
            self.d.line([self._p(*p) for p in pts], fill=color, width=width, joint="curve")
            return
        on, off = dash
        carry = 0.0
        drawing = True
        for (x1, y1), (x2, y2) in zip(pts, pts[1:]):
            seg = math.hypot(x2 - x1, y2 - y1)
            if seg == 0:
                continue
            ux, uy = (x2 - x1) / seg, (y2 - y1) / seg
            pos = 0.0
            while pos < seg:
                step = (on if drawing else off) - carry
                end = min(seg, pos + step)
                if drawing:
                    self.d.line([self._p(x1 + ux * pos, y1 + uy * pos), self._p(x1 + ux * end, y1 + uy * end)], fill=color, width=width)
                if pos + step <= seg:
                    drawing = not drawing
                    carry = 0.0
                else:
                    carry += end - pos
                pos = end

    def text(self, x, y, s, size=7.5, bold=False, italic=False, color=BLACK, anchor="la"):
        self.d.text((x * K, y * K), s, font=font(size, bold, italic), fill=color, anchor=anchor)

    def lines(self, x, y, rows, size=7.5, bold=False, italic=False, align="center", lead=1.18, color=BLACK):
        """Draws rows of text; x is the centre (align=center) or the left edge; y is the top of the first row."""
        for k, row in enumerate(rows):
            yy = y + k * size * lead
            if align == "center":
                self.text(x, yy, row, size, bold, italic, color, anchor="ma")
            elif align == "right":
                self.text(x, yy, row, size, bold, italic, color, anchor="ra")
            else:
                self.text(x, yy, row, size, bold, italic, color, anchor="la")

    def save(self, path):
        out = self.im.resize((int(round(self.w * PX)), int(round(self.h * PX))), Image.LANCZOS)
        out.save(path, dpi=(PX * 72, PX * 72))
        return path

    # ------------------------------------------------------------------ arrow heads and line ends
    def head(self, tip, frm, kind="filled", size=6.0, lw=LW):
        """Arrow head at tip for a line coming from frm: filled (synchronous), open (return, dependency), hollow."""
        (x, y), (fx, fy) = tip, frm
        L = math.hypot(x - fx, y - fy) or 1
        ux, uy = (x - fx) / L, (y - fy) / L
        half = size * 0.45
        b = (x - ux * size, y - uy * size)
        p1 = (b[0] - uy * half, b[1] + ux * half)
        p2 = (b[0] + uy * half, b[1] - ux * half)
        if kind == "filled":
            self.poly([tip, p1, p2], fill=BLACK, outline=BLACK, lw=lw)
        elif kind == "hollow":
            self.poly([tip, p1, p2], fill=WHITE, outline=BLACK, lw=lw)
        else:
            self.line([p1, tip, p2], lw=lw)

    def crow_end(self, end, outward, kind):
        """Crow's-foot end at point `end` on an entity border; outward is the unit vector leaving the entity.
        kind: one (||), zero_one (o|), many (o<, zero or many), one_many (|<)."""
        ex, ey = end
        ux, uy = outward
        px, py = -uy, ux

        def at(d):
            return ex + ux * d, ey + uy * d

        def bar(d, half=3.6):
            cx, cy = at(d)
            self.line([(cx - px * half, cy - py * half), (cx + px * half, cy + py * half)])

        def circle(d, r=2.4):
            cx, cy = at(d)
            self.ellipse(cx, cy, r, r, fill=WHITE)

        if kind == "one":
            bar(4.5)
            bar(7.5)
        elif kind == "zero_one":
            bar(4.5)
            circle(10.5)
        elif kind in ("many", "one_many"):
            fx, fy = at(8)
            for s in (-4.2, 0, 4.2):
                self.line([(fx, fy), (ex + px * s, ey + py * s)])
            if kind == "many":
                circle(11.2)
            else:
                bar(11)


# ====================================================================== shared UML shapes
def component_icon(c, x, y, s=1.0):
    """The UML component icon drawn at the top-right corner of a component (x, y = its top-left)."""
    c.rect(x + 2 * s, y, 9 * s, 11 * s, fill=BLUE)
    c.rect(x, y + 2 * s, 5 * s, 2.4 * s, fill=BLUE)
    c.rect(x, y + 6.4 * s, 5 * s, 2.4 * s, fill=BLUE)


def artifact_icon(c, x, y, s=1.0):
    w, h, f = 8 * s, 10 * s, 3 * s
    c.poly([(x, y), (x + w - f, y), (x + w, y + f), (x + w, y + h), (x, y + h)], fill=WHITE)
    c.line([(x + w - f, y), (x + w - f, y + f), (x + w, y + f)])


def stick_figure(c, cx, top, h=26):
    r = h * 0.14
    c.ellipse(cx, top + r, r, r, fill=WHITE)
    neck = top + 2 * r
    c.line([(cx, neck), (cx, top + h * 0.62)])
    c.line([(cx - h * 0.28, neck + h * 0.14), (cx + h * 0.28, neck + h * 0.14)])
    c.line([(cx - h * 0.22, top + h), (cx, top + h * 0.62), (cx + h * 0.22, top + h)])


def node_box(c, x, y, w, h, fill=BLUE, depth=6):
    """UML node: a box with a 3-D top and right face."""
    c.poly([(x, y + depth), (x + depth, y), (x + w + depth, y), (x + w, y + depth)], fill=fill)
    c.poly([(x + w, y + depth), (x + w + depth, y), (x + w + depth, y + h - depth), (x + w, y + h)], fill=fill)
    c.rect(x, y + depth, w, h - depth, fill=fill)


def note_box(c, x, y, w, h, rows, size=7.0):
    f = 6
    c.poly([(x, y), (x + w - f, y), (x + w, y + f), (x + w, y + h), (x, y + h)], fill=NOTE)
    c.line([(x + w - f, y), (x + w - f, y + f), (x + w, y + f)])
    c.lines(x + 5, y + 4, rows, size=size, align="left")


# ====================================================================== sequence diagrams
class Seq:
    """Parses the PlantUML sequence subset used by the report sources and draws it in the Visual Paradigm style:
    rectangular lifeline heads (actors as stick figures), activation bars, numbered synchronous messages with filled
    heads, dashed return messages with open heads, and alt/opt/loop combined fragments with guards."""

    NAME = 7.6
    MSG = 7.0
    GAP = 9.5

    def __init__(self, text, min_gap=0, max_label=210, width=546):
        self.parts, self.order, self.events = {}, [], []
        self.min_gap = min_gap
        self.target = width
        self.self_label = 135
        self.max_label = max_label
        self._parse(text)

    # ------------------------------------------------------------------ parsing
    def _part(self, kind, disp, alias):
        disp = disp.replace("\\n", "\n")
        if alias not in self.parts:
            self.parts[alias] = {"kind": kind, "name": disp}
            self.order.append(alias)

    def _parse(self, text):
        auto = False
        n = 0
        for raw in text.splitlines():
            t = raw.strip()
            if not t or t.startswith(("@", "!", "skinparam", "hide", "'")):
                continue
            m = re.match(r"autonumber(?:\s+(\d+))?$", t)
            if m:
                auto = True
                n = int(m.group(1)) - 1 if m.group(1) else 0
                continue
            m = re.match(r'(actor|participant|boundary|control|entity|database)\s+(?:"([^"]+)"\s+as\s+(\w+)|(\w+))$', t)
            if m:
                kind = "actor" if m.group(1) == "actor" else "part"
                if m.group(4):
                    self._part(kind, m.group(4), m.group(4))
                else:
                    self._part(kind, m.group(2), m.group(3))
                continue
            m = re.match(r"(\w+)\s*(-->|->)\s*(\w+)\s*:\s*(.*)$", t)
            if m:
                a, arrow, b, label = m.groups()
                n += 1
                label = label.replace("\\n", "\n")
                self.events.append(("msg", a, b, ("%d: " % n if auto else "") + label, arrow == "-->"))
                continue
            m = re.match(r"(activate|deactivate)\s+(\w+)$", t)
            if m:
                self.events.append((m.group(1), m.group(2)))
                continue
            m = re.match(r"(alt|opt|loop|par|critical|break)\s*(.*)$", t)
            if m:
                self.events.append(("frag", m.group(1), m.group(2).strip()))
                continue
            m = re.match(r"else\s*(.*)$", t)
            if m:
                g = m.group(1).strip()
                self.events.append(("else", "else" if g in ("", "else") else g))
                continue
            if t == "end":
                self.events.append(("end",))
                continue
            m = re.match(r"==\s*(.*?)\s*==$", t)
            if m:
                self.events.append(("divider", m.group(1)))
                continue
            m = re.match(r"note\s+over\s+([\w, ]+?)\s*:\s*(.*)$", t)
            if m:
                self.events.append(("note", [x.strip() for x in m.group(1).split(",")], m.group(2).replace("\\n", "\n")))
                continue
            raise ValueError("unsupported sequence line: " + t)

    # ------------------------------------------------------------------ layout
    NAME_MAX = 56.0

    def _name_rows(self, a):
        p = self.parts[a]
        if "rows" in p:
            return p["rows"]
        rows = []
        for row in p["name"].split(chr(10)):
            if tw(row, self.NAME) <= self.NAME_MAX:
                rows.append(row)
                continue
            if " " in row:
                rows.extend(wrap(row, self.NAME_MAX, self.NAME))
                continue
            cur = ""
            for piece in re.split(r"(?<=[a-z0-9])(?=[A-Z])", row):
                if cur and tw(cur + piece, self.NAME) > self.NAME_MAX:
                    rows.append(cur)
                    cur = piece
                else:
                    cur += piece
            rows.append(cur)
        p["rows"] = rows
        return rows

    def _head_size(self, a):
        p = self.parts[a]
        rows = self._name_rows(a)
        w = max(tw(r, self.NAME) for r in rows) + 10
        if p["kind"] == "actor":
            return max(w, 30), 26 + 4 + len(rows) * self.NAME * 1.2
        return max(w, 50), len(rows) * self.NAME * 1.2 + 8

    def _label(self, text):
        return wrap(text, self.max_label, self.MSG)

    def layout(self):
        idx = {a: i for i, a in enumerate(self.order)}
        sizes = [self._head_size(a) for a in self.order]
        n = len(self.order)
        gaps = [max(sizes[i][0] / 2 + sizes[i + 1][0] / 2 + 10, self.min_gap) for i in range(n - 1)]
        right_extra = 0
        self.rows = {}
        msgs = [(k, e) for k, e in enumerate(self.events) if e[0] == "msg"]
        # natural gaps: every label on one line
        nat = list(gaps)
        for k, e in msgs:
            a, b = idx[e[1]], idx[e[2]]
            if a != b:
                w = max(tw(r, self.MSG) for r in e[3].split(chr(10))) + 18
                lo, hi = min(a, b), max(a, b)
                have = sum(nat[lo:hi])
                if have < w:
                    for j in range(lo, hi):
                        nat[j] += (w - have) / (hi - lo)
        room = self.target - 20 - sizes[0][0] / 2 - sizes[-1][0] / 2
        if sum(nat) <= room:
            spare = (room - sum(nat)) / max(1, n - 1)
            gaps = [g + spare for g in nat]
        else:
            f = max(0.0, (room - sum(gaps)) / max(1e-6, sum(nat) - sum(gaps)))
            gaps = [g + (m - g) * f for g, m in zip(gaps, nat)]
        for _ in range(4):
            needs = []
            for k, e in msgs:
                a, b = idx[e[1]], idx[e[2]]
                label = e[3]
                full = tw(label.replace(chr(10), " "), self.MSG)
                longest = max(tw(wd, self.MSG) for wd in re.split(r"(?<=[ (])", label) if wd)
                if a == b:
                    room_right = gaps[a] - 24 if a < n - 1 else 0
                    avail = room_right if room_right >= 90 else self.self_label
                else:
                    avail = sum(gaps[min(a, b):max(a, b)]) - 18
                width = max(avail, longest, full / 3.0, 60)
                rows = wrap(label, min(width, self.max_label), self.MSG)
                self.rows[k] = rows
                w = max(tw(r, self.MSG) for r in rows)
                if a == b:
                    if a == n - 1:
                        right_extra = max(right_extra, w + 30)
                elif w > avail:
                    needs.append((min(a, b), max(a, b), w + 18))
            if not needs:
                break
            for lo, hi, w in sorted(needs, key=lambda t: t[1] - t[0]):
                have = sum(gaps[lo:hi])
                if have < w:
                    extra = (w - have) / (hi - lo)
                    for j in range(lo, hi):
                        gaps[j] += extra
        xs = [10 + sizes[0][0] / 2]
        for g in gaps:
            xs.append(xs[-1] + g)
        self.x = {a: xs[i] for i, a in enumerate(self.order)}
        self.sizes = {a: sizes[i] for i, a in enumerate(self.order)}
        self.head_h = max(s[1] for s in sizes)
        self.width = xs[-1] + sizes[-1][0] / 2 + 10 + right_extra
        # a self-message label is drawn to the right of its lifeline; widen the canvas when it would pass the edge
        for k, e in msgs:
            a = idx[e[1]]
            if a == idx[e[2]] and self.rows.get(k):
                w = max(tw(r, self.MSG) for r in self.rows[k])
                self.width = max(self.width, xs[a] + 24 + w + 6)
        return self

    # ------------------------------------------------------------------ drawing
    def measure(self):
        self.layout()
        _, height = self._run()
        return self.width, height

    def render(self, path):
        self.layout()
        # dry run to get the height and the horizontal extent of each fragment
        ops, height = self._run()
        c = Canvas(self.width, height)
        top = 6
        life_top = top + self.head_h
        for a in self.order:
            x = self.x[a]
            p = self.parts[a]
            w, h = self.sizes[a]
            rows = self._name_rows(a)
            if p["kind"] == "actor":
                stick_figure(c, x, life_top - h, 26)
                c.lines(x, life_top - len(rows) * self.NAME * 1.2, rows, self.NAME)
            else:
                c.rect(x - w / 2, life_top - h, w, h, fill=BLUE)
                c.lines(x, life_top - h + 4.5, rows, self.NAME, bold=False)
            c.line([(x, life_top), (x, height - 4)], lw=0.6, dash=(3, 2.5), color=GREY)
        for op in ops:
            op(c)
        return c.save(path)

    def _run(self):
        ops = []
        y = 6 + self.head_h + 12
        stack = {a: [] for a in self.order}
        frames = []
        bars = []
        idx = {a: i for i, a in enumerate(self.order)}

        self._last = None

        def edge(a, side):
            lvl = len(stack[a])
            if lvl == 0:
                return self.x[a]
            return self.x[a] + 3.5 * (lvl - 1) + 3 * side

        def touch(*names):
            for f in frames:
                for nm in names:
                    f["cols"].add(idx[nm])

        for k, e in enumerate(self.events):
            kind = e[0]
            if kind == "msg":
                _, a, b, label, ret = e
                rows = self.rows[k]
                lh = len(rows) * self.MSG * 1.18
                touch(a, b)
                if a == b:
                    x0 = edge(a, 1)
                    yt = y + lh
                    yy = yt + 2

                    def op(c, x0=x0, yy=yy, rows=rows, lh=lh, ret=ret):
                        c.lines(x0 + 4, yy - lh - 2, rows, self.MSG, align="left")
                        pts = [(x0, yy), (x0 + 16, yy), (x0 + 16, yy + 9), (x0 + 1.5, yy + 9)]
                        c.line(pts, dash=(3, 2) if ret else None)
                        c.head((x0 + 1.5, yy + 9), (x0 + 16, yy + 9), "open" if ret else "filled")
                    ops.append(op)
                    self._last = None
                    y = yy + 9 + self.GAP * 0.55
                    continue
                side = 1 if self.x[b] > self.x[a] else -1
                xa = edge(a, side)
                yy = y + lh + 1
                # a synchronous call lands on the activation that the receiver opens next (set by "activate")
                m = {"xb": edge(b, -side)}

                def op(c, xa=xa, yy=yy, rows=rows, lh=lh, ret=ret, m=m):
                    xb = m["xb"]
                    c.lines((xa + xb) / 2, yy - lh - 1.5, rows, self.MSG)
                    c.line([(xa, yy), (xb, yy)], dash=(3.2, 2.2) if ret else None)
                    c.head((xb, yy), (xa, yy), "open" if ret else "filled")
                ops.append(op)
                self._last = (m, b, side)
                y = yy + self.GAP * 0.6
            elif kind == "activate":
                a = e[1]
                after_call = self._last is not None and self._last[1] == a
                start = y - self.GAP * 0.6 - 1 if after_call else y - 4
                lvl = len(stack[a])
                stack[a].append(start)
                if after_call:
                    m, _, side = self._last
                    m["xb"] = self.x[a] + 3.5 * lvl - 3 * side
                self._last = None
            elif kind == "deactivate":
                a = e[1]
                if stack[a]:
                    start = stack[a].pop()
                    lvl = len(stack[a])
                    end = y - self.GAP * 0.35
                    bars.append((a, lvl, start, max(end, start + 8)))
            elif kind == "frag":
                y += 3
                frames.append({"op": e[1], "guards": [(y, e[2])], "top": y, "cols": set(), "depth": len(frames)})
                y += 19
            elif kind == "else":
                f = frames[-1]
                y += 2
                f["guards"].append((y, e[1]))
                y += 16
            elif kind == "end":
                f = frames.pop()
                y += 2
                f["bottom"] = y
                y += 8
                f["inner"] = f.get("inner", 0)
                if frames:
                    frames[-1]["cols"] |= f["cols"]
                    frames[-1]["inner"] = max(frames[-1].get("inner", 0), f["inner"] + 1)
                ops.insert(0, self._frame_op(f))
                ops.append(self._frame_op(f, labels=True))
            elif kind == "divider":
                txt = e[1]
                yy = y + 2

                def op(c, yy=yy, txt=txt):
                    w = tw(txt, self.MSG, True) + 14
                    x0 = self.width / 2 - w / 2
                    c.line([(4, yy + 7), (self.width - 4, yy + 7)], lw=0.6, dash=(1.5, 1.5), color=GREY)
                    c.rect(x0, yy, w, 14, fill=WHITE)
                    c.text(self.width / 2, yy + 3.5, txt, self.MSG, bold=True, anchor="ma")
                ops.append(op)
                y += 24
            elif kind == "note":
                names, txt = e[1], e[2]
                rows = txt.split("\n")
                w = max(tw(r, 7.0) for r in rows) + 14
                h = len(rows) * 7.0 * 1.18 + 8
                cx = sum(self.x[nm] for nm in names) / len(names)
                x0 = max(4, cx - w / 2)

                def op(c, x0=x0, y0=y, w=w, h=h, rows=rows):
                    note_box(c, x0, y0, w, h, rows)
                ops.append(op)
                y += h + 8
        for a in self.order:
            while stack[a]:
                start = stack[a].pop()
                bars.append((a, len(stack[a]), start, y - 4))

        def bar_op(c):
            for a, lvl, s, e2 in sorted(bars, key=lambda t: t[1]):
                x = self.x[a] - 3 + 3.5 * lvl
                c.rect(x, s, 6, e2 - s, fill=BLUE)
        # frames first, then activation bars, then messages on top
        frame_ops = [o for o in ops if getattr(o, "is_frame", False)]
        label_ops = [o for o in ops if getattr(o, "is_label", False)]
        msg_ops = [o for o in ops if not getattr(o, "is_frame", False) and not getattr(o, "is_label", False)]
        return frame_ops + [bar_op] + msg_ops + label_ops, y + 6

    def _frame_op(self, f, labels=False):
        def op(c):
            cols = sorted(f["cols"]) or [0]
            pad = 10 + 7 * f.get("inner", 0)
            xs = [self.x[self.order[i]] for i in cols]
            x0 = max(3, min(xs) - pad - 6)
            x1 = max(xs) + pad + 6
            name = f["op"]
            nw = tw(name, self.MSG, True) + 14
            label_w = max(tw("[%s]" % g, self.MSG) for _, g in f["guards"]) + nw + 16
            x1 = min(self.width - 3, max(x1, x0 + label_w))
            top, bottom = f["top"], f["bottom"]
            if not labels:
                c.rect(x0, top, x1 - x0, bottom - top, fill=None, lw=0.8)
                for gy, _ in f["guards"][1:]:
                    c.line([(x0, gy), (x1, gy)], lw=0.7, dash=(3, 2.5))
                return
            c.poly([(x0, top), (x0 + nw, top), (x0 + nw, top + 8), (x0 + nw - 5, top + 13), (x0, top + 13)], fill=WHITE, lw=0.8)
            c.text(x0 + 5, top + 3, name, self.MSG, bold=True)
            for k, (gy, guard) in enumerate(f["guards"]):
                txt = "[%s]" % guard
                gx, gy2 = (x0 + nw + 6, top + 3) if k == 0 else (x0 + 6, gy + 3)
                c.rect(gx - 1.5, gy2 - 1, tw(txt, self.MSG) + 3, self.MSG + 2.5, fill=WHITE, outline=None)
                c.text(gx, gy2, txt, self.MSG)
        if labels:
            op.is_label = True
        else:
            op.is_frame = True
        return op

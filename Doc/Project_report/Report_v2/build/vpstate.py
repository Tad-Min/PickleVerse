"""UML state machine diagrams of Report 3 §4.4 in the notation and look of Visual Paradigm.

States are rounded rectangles with the light-blue UML fill and a bold name; the initial pseudo-state is a filled
circle, a final state a bull's eye and a choice a diamond. Transitions are orthogonal lines with an open arrow head
and a label "TR-xx event [guard] / action" placed next to its own segment on a white background, so that no label
crosses a line. Every layout is drawn at the printed width (one unit = one point), so 7 pt here is 7 pt on paper.
The transition IDs are those of Report 5 (tc.TRANSITIONS) and of the transition tables of Report 3.
"""
import os

from vpdraw import BLACK, BLUE, WHITE, Canvas, tw

FS = 7.2          # label font size (points)
NAME = 8.4        # state name font size
LEAD = 1.22


def state(c, x, y, w, h, name):
    c.rect(x, y, w, h, fill=BLUE, r=7)
    c.text(x + w / 2, y + h / 2, name, NAME, bold=True, anchor="mm")
    return (x, y, w, h)


def initial(c, x, y):
    c.ellipse(x, y, 4.6, 4.6, fill=BLACK, outline=BLACK)


def final(c, x, y):
    c.ellipse(x, y, 6.0, 6.0, fill=WHITE, outline=BLACK, lw=0.8)
    c.ellipse(x, y, 3.6, 3.6, fill=BLACK, outline=BLACK)


def choice(c, x, y, s=8.0):
    c.poly([(x, y - s), (x + s, y), (x, y + s), (x - s, y)], fill=WHITE, outline=BLACK, lw=0.8)


def arrow(c, pts):
    c.line(pts, lw=0.8)
    c.head(pts[-1], pts[-2], kind="open", size=5.5, lw=0.8)


def label(c, x, y, rows, align="left"):
    """Rows of a transition label; the first word of the first row (the TR ID) is bold. (x, y) is the top-left corner,
    the top-right corner (align="right") or the top centre (align="center")."""
    width = max(tw(r, FS, bold=(k == 0)) for k, r in enumerate(rows)) + 3
    height = len(rows) * FS * LEAD + 1.5
    left = x if align == "left" else (x - width if align == "right" else x - width / 2)
    c.rect(left, y - 0.8, width, height, fill=WHITE, outline=WHITE, lw=0.1)
    for k, row in enumerate(rows):
        yy = y + k * FS * LEAD
        xx = left + 1.5
        if k == 0 and row.startswith("TR-"):
            tid, rest = row.split(" ", 1)
            c.text(xx, yy, tid, FS, bold=True)
            c.text(xx + tw(tid + " ", FS, bold=True), yy, rest, FS)
        else:
            c.text(xx, yy, row, FS)
    return (left, y, width, height)


# ------------------------------------------------------------------------------------------------ SM-03
def training(path):
    c = Canvas(440, 262)
    initial(c, 250, 14)
    act = state(c, 205, 46, 90, 30, "Active")
    arrow(c, [(250, 18.6), (250, 46)])
    label(c, 256, 19, ["TR-01 start [lesson unlocked and published]", "/ createAttempt()"])
    # TR-02 self loop on the right side
    arrow(c, [(295, 54), (318, 54), (318, 68), (295, 68)])
    label(c, 322, 56, ["TR-02 checkpoint [trial played]"])
    # TR-03 to Abandoned (left)
    ab = state(c, 18, 46, 90, 30, "Abandoned")
    arrow(c, [(205, 61), (108, 61)])
    label(c, 156, 34, ["TR-03 start [another", "attempt started]"], align="center")
    arrow(c, [(63, 76), (63, 104)])
    final(c, 63, 110)
    # complete -> choice
    choice(c, 250, 128)
    arrow(c, [(250, 76), (250, 120)])
    label(c, 256, 87, ["complete [last trial played]", "/ recomputeStars()"])
    # Passed (left) and Failed (right)
    passed = state(c, 122, 182, 116, 30, "Completed – Passed")
    failed = state(c, 262, 182, 116, 30, "Completed – Failed")
    arrow(c, [(242, 128), (180, 128), (180, 182)])
    label(c, 174, 140, ["TR-04 [successes ≥ required]", "/ grantFirstPassRewardOnce()", "(a repeat is DUPLICATE, BR-21)"], align="right")
    arrow(c, [(258, 128), (320, 128), (320, 182)])
    label(c, 326, 140, ["TR-05 [successes < required]", "/ no currency (BR-20)"])
    for x in (180, 320):
        arrow(c, [(x, 212), (x, 240)])
        final(c, x, 246)
    return c.save(path)


# ------------------------------------------------------------------------------------------------ SM-08
def match(path):
    c = Canvas(440, 330)
    initial(c, 65, 12)
    prep = state(c, 15, 44, 100, 32, "PREPARING")
    arrow(c, [(65, 16.6), (65, 44)])
    label(c, 71, 14, ["TR-06 offerOnline [pairing found or room started]", "/ addMatch()"])
    canc = state(c, 285, 44, 100, 32, "CANCELLED")
    arrow(c, [(115, 60), (285, 60)])
    label(c, 200, 62.5, ["TR-08 decline, ready-check timeout", "or startOnline [start failed]"], align="center")
    arrow(c, [(385, 60), (413, 60)])
    final(c, 419, 60)
    play = state(c, 15, 158, 100, 120, "PLAYING")
    arrow(c, [(65, 76), (65, 158)])
    label(c, 71, 98, ["TR-07 startOnline", "[all required players accepted]"])
    fin = state(c, 285, 158, 100, 120, "FINISHED")
    rows = [
        (184, ["TR-09 complete [trusted result]", "/ saveScoresAndElo()"]),
        (222, ["TR-10 complete [forfeit or team surrender]", "/ saveForfeitLoss()"]),
        (260, ["TR-11 stop [admin stop or lease lost]", "/ markInterrupted() – no Elo, no reward"]),
    ]
    for y, text in rows:
        arrow(c, [(115, y), (285, y)])
        label(c, 200, y - 2.5 - len(text) * FS * LEAD, text, align="center")
    # TR-12 self loop below FINISHED
    arrow(c, [(315, 278), (315, 296), (355, 296), (355, 278)])
    label(c, 335, 299.5, ["TR-12 complete [result already saved] / ignore()"], align="center")
    arrow(c, [(385, 218), (413, 218)])
    final(c, 419, 218)
    return c.save(path)


# ------------------------------------------------------------------------------------------------ SM-11
def report(path):
    c = Canvas(440, 300)
    initial(c, 220, 10)
    pend = state(c, 170, 46, 100, 30, "PENDING")
    arrow(c, [(220, 14.6), (220, 46)])
    label(c, 226, 10, ["TR-13 reportPlayer [reporter took part in the finished", "match, once per match, not about themself]"])
    chk = state(c, 170, 140, 100, 30, "CHECKING")
    arrow(c, [(220, 76), (220, 140)])
    label(c, 226, 100, ["TR-14 startReview [administrator]"])
    acc = state(c, 20, 222, 100, 30, "ACCEPTED")
    dec = state(c, 320, 222, 100, 30, "DECLINED")
    # TR-15: PENDING decided directly
    arrow(c, [(170, 61), (45, 61), (45, 222)])
    label(c, 108, 64, ["TR-15 reviewReport", "[accepted with a reason]", "/ applySanction()"], align="center")
    arrow(c, [(270, 61), (395, 61), (395, 222)])
    label(c, 332, 64, ["TR-15 reviewReport", "[declined with a reason]"], align="center")
    # TR-16 / TR-17 from CHECKING
    arrow(c, [(170, 155), (105, 155), (105, 222)])
    label(c, 111, 174, ["TR-16 reviewReport", "[accepted with a reason]", "/ applySanction()"])
    arrow(c, [(270, 155), (335, 155), (335, 222)])
    label(c, 329, 174, ["TR-17 reviewReport", "[declined with a reason]"], align="right")
    for x in (70, 370):
        arrow(c, [(x, 252), (x, 278)])
        final(c, x, 284)
    return c.save(path)


def render(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    return [training(os.path.join(out_dir, "r3v2_sm_training.png")), match(os.path.join(out_dir, "r3v2_sm_match.png")),
            report(os.path.join(out_dir, "r3v2_sm_report.png"))]


if __name__ == "__main__":
    import v2lib
    for p in render(v2lib.NEW_DIAGRAMS):
        print(p)

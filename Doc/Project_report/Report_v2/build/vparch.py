"""UML component and deployment diagrams of Report 4 §1.1 and §1.2 in the Visual Paradigm look.

Content: the components, interfaces, nodes and communication paths of Report 4 v1.7 (r4_architecture.puml and
r4_deployment.puml in Doc/Project_report/Report/diagrams/src); the users and external systems are those of the
context diagram of Report 3. Positions are given in points at the printed size (landscape page).
"""
from vpdraw import BLACK, BLUE, BLUE_LIGHT, Canvas, GREY, WHITE, artifact_icon, component_icon, stick_figure, tw

SMALL = 6.4
NAME = 7.2
EXTERNAL = (205, 232, 246)


def component(c, x, y, w, h, stereo, name, sub=(), fill=BLUE, icon=True):
    c.rect(x, y, w, h, fill=fill)
    if icon:
        component_icon(c, x + w - 14, y + 4, 0.9)
    yy = y + 4
    c.text(x + w / 2, yy, "«%s»" % stereo, SMALL, anchor="ma")
    yy += SMALL * 1.25
    c.text(x + w / 2, yy, name, NAME, bold=True, anchor="ma")
    yy += NAME * 1.25
    for s in sub:
        c.text(x + w / 2, yy, s, SMALL, anchor="ma")
        yy += SMALL * 1.18


def lollipop(c, attach, ball, r=4.5):
    (ax, ay), (bx, by) = attach, ball
    if ax == bx:
        end = (bx, by + r if ay > by else by - r)
    else:
        end = (bx + r if ax > bx else bx - r, by)
    c.line([attach, end])
    c.ellipse(bx, by, r, r, fill=WHITE)


def use(c, pts):
    """Dependency of a consumer on a provided interface: dashed line with an open arrow head."""
    c.line(pts, dash=(3, 2))
    c.head(pts[-1], pts[-2], "open", size=5.5)


def label(c, x, y, rows, align="left", italic=False, size=SMALL, bg=True):
    if isinstance(rows, str):
        rows = [rows]
    w = max(tw(r, size, italic=italic) for r in rows)
    h = len(rows) * size * 1.18
    x0 = x if align == "left" else x - w if align == "right" else x - w / 2
    if bg:
        c.rect(x0 - 1.2, y - 0.6, w + 2.4, h + 1.2, fill=WHITE, outline=None)
    c.lines(x0, y, rows, size, italic=italic, align="left")


def actor(c, cx, top, name):
    stick_figure(c, cx, top, 22)
    c.text(cx, top + 24, name, SMALL, anchor="ma")


def architecture(path):
    W, H = 648, 440
    c = Canvas(W, H)
    R = 4.5
    # users (context diagram) and their association with the client components
    actor(c, 80, 4, "Administrator")
    actor(c, 310, 4, "Player")
    c.line([(80, 37), (80, 50)])
    c.line([(310, 37), (310, 50)])
    # interfaces and dependencies (drawn first, the components on top)
    lollipop(c, (80, 150), (80, 128))
    use(c, [(80, 92), (80, 128 - R)])
    use(c, [(265, 92), (265, 128), (80 + R, 128)])
    label(c, 92, 114, "HTTPS (REST JSON, SignalR)")
    lollipop(c, (190, 290), (168, 290))
    use(c, [(80, 190), (80, 290), (168 - R, 290)])
    label(c, 150, 297, "Web API /api (JWT)", align="center")
    lollipop(c, (400, 245), (400, 223))
    use(c, [(460, 197), (460, 223), (400 + R, 223)])
    label(c, 393, 212, "Server API (service key)", align="right")
    lollipop(c, (440, 171), (418, 171))
    use(c, [(360, 92), (360, 171), (418 - R, 171)])
    label(c, 340, 177, ["Fusion match session", "(UDP 3669+, signed ticket)"])
    lollipop(c, (568, 92), (568, 114))
    use(c, [(380, 71), (470, 71), (470, 114), (568 - R, 114)])
    use(c, [(568, 145), (568, 114 + R)])
    label(c, 478, 100, "Fusion lobby and relay")
    lollipop(c, (470, 395), (470, 373))
    label(c, 416, 360, "Analyze API (X-AI-Key)")
    lollipop(c, (240, 395), (240, 373))
    use(c, [(240, 340), (240, 373 - R)])
    label(c, 247, 375, "SQL (Npgsql EF Core)")
    lollipop(c, (335, 395), (335, 373))
    use(c, [(335, 340), (335, 373 - R)])
    label(c, 342, 375, "Redis protocol")
    lollipop(c, (75, 395), (75, 373))
    use(c, [(190, 325), (75, 325), (75, 373 - R)])
    label(c, 82, 375, "S3 API")
    lollipop(c, (505, 248), (483, 248))
    use(c, [(430, 248), (483 - R, 248)])
    label(c, 436, 236, "SMTP (STARTTLS)")
    lollipop(c, (505, 310), (483, 310))
    use(c, [(430, 310), (483 - R, 310)])
    label(c, 436, 289, ["PayOS API", "(HMAC-SHA256)"])
    lollipop(c, (430, 332), (452, 332))
    use(c, [(505, 332), (452 + R, 332)])
    label(c, 468, 339, "Webhook (signed)", align="center")
    # components
    component(c, 20, 50, 120, 42, "component", "Admin Web", ["(React SPA)"])
    component(c, 240, 50, 140, 42, "component", "Unity Game Client", ["(Windows, Android)"])
    component(c, 505, 50, 125, 42, "external system", "Photon Cloud", ["(Fusion 2.1.3)"], fill=EXTERNAL)
    component(c, 20, 150, 120, 40, "component", "HTTPS Reverse Proxy", ["(Caddy)"])
    component(c, 440, 145, 190, 52, "component", "Dedicated Game Server", ["(Unity Linux headless build,", "one container per match)"])
    component(c, 190, 245, 240, 95, "component", "Web API", ["(ASP.NET Core 10, SignalR SocialHub)"])
    component(c, 300, 282, 122, 48, "component", "Background Workers", ["(hosted services)"])
    component(c, 505, 230, 125, 36, "external system", "Gmail SMTP", fill=EXTERNAL)
    component(c, 505, 300, 125, 40, "external system", "PayOS", ["(payment provider)"], fill=EXTERNAL)
    component(c, 20, 395, 115, 38, "object storage", "S3-compatible Storage", fill=EXTERNAL)
    component(c, 195, 395, 90, 38, "database", "PostgreSQL 16", fill=EXTERNAL)
    component(c, 295, 395, 80, 38, "database", "Redis 7.4", fill=EXTERNAL)
    component(c, 420, 395, 130, 38, "component", "AI Coaching Service", ["(Python FastAPI)"])
    use(c, [(410, 330), (410, 373), (470 - R, 373)])
    return c.save(path)


# ====================================================================== deployment
def node(c, x, y, w, h, stereo, name, sub=(), fill=BLUE, depth=7):
    c.poly([(x, y + depth), (x + depth, y), (x + w + depth, y), (x + w, y + depth)], fill=fill)
    c.poly([(x + w, y + depth), (x + w + depth, y), (x + w + depth, y + h - depth), (x + w, y + h)], fill=fill)
    c.rect(x, y + depth, w, h - depth, fill=fill)
    yy = y + depth + 3
    c.text(x + w / 2, yy, "«%s»" % stereo, SMALL, anchor="ma")
    yy += SMALL * 1.22
    c.text(x + w / 2, yy, name, NAME, bold=True, anchor="ma")
    yy += NAME * 1.22
    for s in sub:
        c.text(x + w / 2, yy, s, SMALL, anchor="ma")
        yy += SMALL * 1.16
    return yy


def artifact(c, x, y, w, h, name, sub=()):
    c.rect(x, y, w, h, fill=WHITE)
    artifact_icon(c, x + w - 11, y + 3, 0.8)
    yy = y + 3
    c.text(x + w / 2 - 4, yy, "«artifact»", SMALL, anchor="ma")
    yy += SMALL * 1.22
    c.text(x + w / 2 - 4, yy, name, NAME, bold=True, anchor="ma")
    yy += NAME * 1.22
    for s in sub:
        c.text(x + w / 2 - 4, yy, s, SMALL, anchor="ma")
        yy += SMALL * 1.16


def path(c, pts, text=None, at=None, align="left", rows=None):
    c.line(pts)
    if text:
        label(c, at[0], at[1], text.split("\n"), align=align, italic=True)


def container(c, x, y, w, h, name, sub):
    c.rect(x, y, w, h, fill=WHITE)
    yy = y + 3
    c.text(x + w / 2, yy, "«container»", SMALL, anchor="ma")
    yy += SMALL * 1.22
    c.text(x + w / 2, yy, name, 6.8, bold=True, anchor="ma")
    yy += 6.8 * 1.22
    for t in sub:
        c.text(x + w / 2, yy, t, SMALL, anchor="ma")
        yy += SMALL * 1.16


def deployment(path_png):
    W, H = 664, 448
    Y = 10
    c = Canvas(W, H)
    ext = (205, 232, 246)
    # nodes that contain other elements
    node(c, 205, 8 + Y, 331, 370, "device", "tad-min.io.vn", ["Ubuntu 24.04"])
    c.rect(222, 50 + Y, 150, 36, fill=BLUE_LIGHT)
    c.text(297, 53 + Y, "«executionEnvironment»", SMALL, anchor="ma")
    c.text(297, 61 + Y, "Caddy reverse proxy (host)", NAME, bold=True, anchor="ma")
    c.text(297, 71 + Y, ":80 redirect, :443 TLS", SMALL, anchor="ma")
    c.rect(214, 100 + Y, 314, 270, fill=BLUE_LIGHT)
    c.text(371, 103 + Y, "«executionEnvironment» Docker Engine (docker compose)", SMALL, anchor="ma")
    yy = node(c, 8, 8 + Y, 175, 58, "device", "Admin workstation")
    c.rect(28, yy + 1, 135, 13, fill=BLUE_LIGHT)
    c.text(95, yy + 4, "«executionEnvironment» Web browser", SMALL, anchor="ma")
    node(c, 8, 84 + Y, 175, 128, "device", "Player PC or phone")
    node(c, 8, 232 + Y, 175, 43, "cloud service", "Photon Cloud", ["Fusion 2.1.3"], fill=ext)
    node(c, 561, 22 + Y, 95, 63, "cloud service", "PayOS", ["api-merchant.payos.vn,", "pay.payos.vn"], fill=ext)
    node(c, 581, 228 + Y, 75, 42, "cloud service", "Gmail SMTP", [":587"], fill=ext)
    node(c, 250, 398 + Y, 135, 40, "service", "GitHub Actions", ["plan, checks, build, publish, deploy"], fill=ext)
    node(c, 470, 398 + Y, 120, 40, "service", "Docker Hub", ["tadminm/pickelverse"], fill=ext)
    stick_figure(c, 150, 400 + Y, 20)
    c.text(150, 421 + Y, "Developer", SMALL, anchor="ma")
    # communication paths
    lines = [
        ([(183, 58), (222, 58)], "HTTPS", (187, 49), "left"),
        ([(183, 100), (196, 100), (196, 78), (222, 78)], "HTTPS JSON", (226, 89), "left"),
        ([(183, 145), (224, 145)], "UDP", (189, 136), "left"),
        ([(95, 212), (95, 232)], "UDP", (100, 216), "left"),
        ([(224, 162), (200, 162), (200, 253), (183, 253)], "UDP", (186, 241), "left"),
        ([(8, 110), (3, 110), (3, -7), (606, -7), (606, 22)], "payment page (browser)", (536, -6), "left"),
        ([(561, 57), (372, 57)], "HTTPS webhook", (466, 47), "center"),
        ([(372, 67), (518, 67), (518, 325), (510, 325)], "HTTPS pgadmin.tad-min.io.vn", (378, 69), "left"),
        ([(372, 79), (446, 79), (446, 120)], "other paths", (450, 90), "left"),
        ([(368, 86), (368, 210)], "/api (incl. WebSocket hub)|/health/ready", (373, 181), "left"),
        ([(330, 170), (330, 210)], "HTTP (service key)", (326, 186), "right"),
        ([(300, 240), (251, 240), (251, 300)], "HTTP 8000", (255, 268), "left"),
        ([(309, 268), (309, 300)], "TCP 5432", (313, 278), "left"),
        ([(367, 268), (367, 300)], "TCP 6379", (371, 278), "left"),
        ([(425, 268), (425, 300)], "HTTP 9000", (429, 278), "left"),
        ([(502, 249), (581, 249)], "SMTP|STARTTLS", (546, 252), "left"),
        ([(502, 222), (551, 222), (551, 70), (561, 70)], "HTTPS (signed|requests)", (556, 120), "left"),
        ([(160, 410), (250, 410)], "push to main", (205, 401), "center"),
        ([(385, 418), (470, 418)], "push changed images", (428, 409), "center"),
        ([(318, 398), (318, 378)], "SSH: verified pg_dump, image digests, docker compose up", (313, 382), "right"),
        ([(500, 398), (500, 378)], "pull by digest", (504, 383), "left"),
    ]
    for pts, text, at, align in lines:
        c.line([(x, y + Y) for x, y in pts])
    # elements on top of the paths
    artifact(c, 18, 116 + Y, 155, 40, "PickleVerse.exe", ["Windows 10+, Unity 6000.6.4f1, Mono"])
    artifact(c, 18, 162 + Y, 155, 40, "PickleVerse.apk", ["Android 8.0+ (API 26), ARM64, IL2CPP"])
    container(c, 224, 120 + Y, 130, 50, "game-server × PKV_GAME_REPLICAS", ["Unity Linux Dedicated Server", "host network, own UDP port 3669–4168"])
    container(c, 390, 120 + Y, 112, 44, "web", ["nginx + React build", "127.0.0.1:3000"])
    container(c, 300, 210 + Y, 202, 58, "backend-api", ["ASP.NET Core 10, SignalR hub,", "background workers, ffprobe", "127.0.0.1:8080"])
    container(c, 224, 300 + Y, 54, 58, "ai-service", ["Python 3.12", "FastAPI", ":8000 (internal)"])
    container(c, 282, 300 + Y, 54, 50, "postgres", ["PostgreSQL 16", "127.0.0.1:15432"])
    container(c, 340, 300 + Y, 54, 50, "redis", ["Redis 7.4", "127.0.0.1:16379"])
    container(c, 398, 300 + Y, 54, 50, "s3-storage", ["S3-compatible", "127.0.0.1:19000"])
    container(c, 456, 300 + Y, 54, 50, "pgadmin", ["pgAdmin 4", "127.0.0.1:15050"])
    for pts, text, at, align in lines:
        if text:
            label(c, at[0], at[1] + Y, text.split("|"), align=align, italic=True)
    return c.save(path_png)

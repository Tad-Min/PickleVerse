"""UML class diagrams of Report 4 §3.1 in the notation and look of Visual Paradigm, drawn from the current code.

A class is a box with three compartments (stereotype and name, attributes, operations); interfaces carry «interface»
and an italic name. Lines: association with an open arrow (navigable), dependency as a dashed line with an open arrow,
realization as a dashed line with a hollow triangle, aggregation with a hollow diamond. Packages are folders with a
tab. One unit is one point at the printed width, so the text size given here is the size on paper.
"""
import os

from vpdraw import BLACK, BLUE, BLUE_LIGHT, WHITE, Canvas, tw

FS = 6.8
LEAD = 1.2
PAD = 3.0


class Box:
    def __init__(self, name, stereo=None, attrs=(), ops=(), interface=False):
        self.name, self.stereo, self.attrs, self.ops, self.interface = name, stereo, list(attrs), list(ops), interface
        rows = [name] + ([("«%s»" % stereo)] if stereo else []) + self.attrs + self.ops
        self.w = max(tw(r, FS, bold=(r == name)) for r in rows) + 2 * PAD + 4
        self.hh = (2 if stereo else 1) * FS * LEAD + 2 * PAD
        self.ha = (max(1, len(self.attrs)) * FS * LEAD + PAD) if self.attrs else 6
        self.ho = (len(self.ops) * FS * LEAD + PAD) if self.ops else 6
        self.h = self.hh + self.ha + self.ho
        self.x = self.y = 0

    def at(self, x, y):
        self.x, self.y = x, y
        return self

    # anchor points
    def top(self, f=0.5):
        return (self.x + self.w * f, self.y)

    def bottom(self, f=0.5):
        return (self.x + self.w * f, self.y + self.h)

    def left(self, f=0.5):
        return (self.x, self.y + self.h * f)

    def right(self, f=0.5):
        return (self.x + self.w, self.y + self.h * f)

    def draw(self, c):
        c.rect(self.x, self.y, self.w, self.h, fill=BLUE_LIGHT)
        c.rect(self.x, self.y, self.w, self.hh, fill=BLUE)
        y = self.y + PAD
        if self.stereo:
            c.text(self.x + self.w / 2, y, "«%s»" % self.stereo, FS, anchor="ma")
            y += FS * LEAD
        c.text(self.x + self.w / 2, y, self.name, FS, bold=True, italic=self.interface, anchor="ma")
        y = self.y + self.hh
        c.line([(self.x, y), (self.x + self.w, y)], lw=0.6)
        for k, a in enumerate(self.attrs):
            c.text(self.x + PAD + 1, y + PAD / 2 + k * FS * LEAD, a, FS)
        y += self.ha
        c.line([(self.x, y), (self.x + self.w, y)], lw=0.6)
        for k, o in enumerate(self.ops):
            c.text(self.x + PAD + 1, y + PAD / 2 + k * FS * LEAD, o, FS)


def package(c, x, y, w, h, name):
    tab = tw(name, FS, bold=True) + 10
    c.rect(x, y, tab, 11, fill=WHITE)
    c.text(x + 5, y + 2, name, FS, bold=True)
    c.rect(x, y + 11, w, h - 11, fill=None)


def link(c, pts, kind="assoc", label=None, label_at=None):
    dashed = kind in ("dep", "real")
    c.line(pts, lw=0.7, dash=(2.6, 2.0) if dashed else None)
    if kind == "real":
        c.head(pts[-1], pts[-2], kind="hollow", size=7.0, lw=0.7)
    elif kind == "agg":
        (x, y), (fx, fy) = pts[0], pts[1]
        import math
        L = math.hypot(fx - x, fy - y) or 1
        ux, uy = (fx - x) / L, (fy - y) / L
        s = 6.0
        p1 = (x + ux * s / 2 - uy * s / 3, y + uy * s / 2 + ux * s / 3)
        p2 = (x + ux * s, y + uy * s)
        p3 = (x + ux * s / 2 + uy * s / 3, y + uy * s / 2 - ux * s / 3)
        c.poly([(x, y), p1, p2, p3], fill=WHITE, outline=BLACK, lw=0.7)
        c.head(pts[-1], pts[-2], kind="open", size=5.5, lw=0.7)
    else:
        c.head(pts[-1], pts[-2], kind="open", size=5.5, lw=0.7)
    if label:
        lx, ly = label_at
        w = tw(label, FS) + 3
        c.rect(lx - 1.5, ly - 0.8, w, FS * LEAD + 0.6, fill=WHITE, outline=WHITE, lw=0.1)
        c.text(lx, ly, label, FS, italic=True)


# ------------------------------------------------------------------------------------------------ training
def training(path):
    director = Box("TrainingDirector", "MonoBehaviour",
                   ["+Phase : TrainingPhase", "+Lesson : TrainingDrill", "+Session : TrainingAttempt"],
                   ["+Catalogue() : void", "+Select(id : string) : void", "+StartLesson(retry : bool) : void",
                    "+Advance(dt, mask, movement, run, tap) : void", "+CommitTouchShot(mask : int) : void", "+SaveActive(force : bool) : void"])
    phase = Box("TrainingPhase", "enumeration", ["Catalogue", "Briefing", "Practice", "Recovery", "Finished"])
    engine = Box("TrainingEngine", "static", [],
                 ["+Unlocked(profile, drill) : bool", "+Start(profile, id, retry, catalog) : TrainingAttempt",
                  "+Complete(profile, attempt, catalog) : bool", "+Recommended(profile, catalog) : string"])
    runtime = Box("ProgressionRuntime", None, ["+Snapshot : OnlineGameSnapshot", "+IsOffline : bool", "+PendingOperations : int"],
                  ["+StartTrainingAsync(id, retry) : Task<OnlineGameSnapshot>", "+SaveTrainingAsync(attempt, completed) : Task<OnlineGameSnapshot>",
                   "+TryEnterOffline() : bool", "+SyncOfflineAsync() : Task"])
    store = Box("OfflineTrainingStore", None, ["+Owner : string", "+PendingCount : int"],
                ["+Start(code, retry) : OnlineGameSnapshot", "+Save(attempt, completed) : OnlineGameSnapshot",
                 "+UploadBatch() : List<TrainingAttempt>", "+Accept(result : OnlineTrainingSyncResult) : void"])
    attempt = Box("TrainingAttempt", None, ["+id : string", "+lessonId : string", "+trials : int", "+successes : int", "+stars : int",
                                            "+catalogVersion : string", "+progressEpoch : long"])
    ctrl = Box("GameTrainingController", "ApiController", [],
               ["+Start(StartTrainingRequest) : GameSnapshot", "+Checkpoint(TrainingCheckpointRequest) : GameSnapshot",
                "+Complete(TrainingCompleteRequest) : GameSnapshot", "+SyncTraining(TrainingSyncRequest) : TrainingSyncResult"])
    itrain = Box("IGameTrainingService", "interface", [],
                 ["+StartTraining(player, request) : Task<GameSnapshot>", "+UpdateTraining(player, request, completed) : Task<GameSnapshot>",
                  "+SyncTraining(player, request) : Task<TrainingSyncResult>"], interface=True)
    service = Box("OnlineGameService", None, ["-unitOfWork : IUnitOfWork", "-catalog : IGameCatalogService"], [])
    icat = Box("IGameCatalogService", "interface", [], ["+Load() : Task<GameCatalog>"], interface=True)

    # Unity client package
    x0, y0 = 10, 10
    director.at(x0 + 8, y0 + 18)
    phase.at(director.x, director.y + director.h + 22)
    engine.at(director.x + director.w + 26, director.y)
    runtime.at(engine.x, engine.y + engine.h + 22)
    store.at(runtime.x, max(runtime.y + runtime.h + 22, phase.y + phase.h + 20))
    attempt.at(phase.x, store.y)
    unity_w = max(runtime.x + runtime.w, engine.x + engine.w) - x0 + 8
    unity_h = max(store.y + store.h, attempt.y + attempt.h) - y0 + 8
    # Web API package
    wy = y0 + unity_h + 22
    ctrl.at(x0 + 8, wy + 18)
    itrain.at(ctrl.x + ctrl.w + 26, ctrl.y)
    service.at(itrain.x, itrain.y + itrain.h + 22)
    icat.at(ctrl.x, service.y)
    api_w = max(itrain.x + itrain.w, ctrl.x + ctrl.w) - x0 + 8
    api_h = max(service.y + service.h, icat.y + icat.h) - wy + 8
    W = max(unity_w, api_w) + 20
    H = wy + api_h + 10
    c = Canvas(W, H)
    package(c, x0, y0, W - 20, unity_h, "Unity client")
    package(c, x0, wy, W - 20, api_h, "Web API")
    for b in (director, phase, engine, runtime, store, attempt, ctrl, itrain, service, icat):
        b.draw(c)
    link(c, [director.bottom(0.3), (director.x + director.w * 0.3, phase.y)])
    link(c, [director.right(0.3), (engine.x, director.y + director.h * 0.3)], "dep", "«use»", (director.x + director.w + 6, director.y + director.h * 0.3 - 9))
    yy = runtime.y + runtime.h * 0.5
    link(c, [director.right(0.8), (director.x + director.w + 13, director.y + director.h * 0.8), (director.x + director.w + 13, yy), (runtime.x, yy)])
    link(c, [runtime.bottom(0.5), (runtime.x + runtime.w * 0.5, store.y)])
    ya = store.y + store.h * 0.5
    link(c, [(store.x, ya), (attempt.x + attempt.w, ya)], "agg")
    c.text(store.x - 8, ya - 9, "1", FS, anchor="ra")
    c.text(attempt.x + attempt.w + 8, ya - 9, "0..*", FS)
    # client to API
    xr = runtime.x + runtime.w + 6
    link(c, [runtime.right(0.3), (xr, runtime.y + runtime.h * 0.3), (xr, wy + 4), (ctrl.x + ctrl.w * 0.5, wy + 4), (ctrl.x + ctrl.w * 0.5, ctrl.y)],
         "dep", "HTTPS JSON (api/Game/training/*)", (ctrl.x + ctrl.w * 0.5 + 4, wy - 7))
    link(c, [ctrl.right(0.5), (itrain.x, ctrl.y + ctrl.h * 0.5)])
    link(c, [service.top(0.5), (service.x + service.w * 0.5, itrain.y + itrain.h)], "real")
    link(c, [service.left(0.5), (icat.x + icat.w, service.y + service.h * 0.5)])
    return c.save(path)


# ------------------------------------------------------------------------------------------------ dedicated server
def dedicated(path):
    worker = Box("DedicatedWorker", "MonoBehaviour", ["-serviceKey : string", "-job : Allocation", "-workerId : string"],
                 ["+Record(player, shot : ShotTelemetry) : void", "+SubmitResults(json : string) : void", "+Abort() : void",
                  "-Loop() : Task", "-Admit(runner, peer, claims, lease, gate) : Task"])
    admission = Box("DedicatedAdmission", "static", [],
                    ["+Verify(token, key, match, lease, now) : Claims", "+ConnectionIdentity(player, authVersion) : string"])
    wctrl = Box("DedicatedWorkerController", "ApiController  api/Server", [],
                ["+Poll(protocol) : DedicatedAllocation", "+Ready(command) : DedicatedHeartbeat", "+Heartbeat(command) : DedicatedHeartbeat",
                 "+Acknowledge(command)", "+AuthorizeAdmission(command)", "+Complete(completion)", "+Release(command)",
                 "+Telemetry(lease, batch) : TelemetryReceipt", "+Replay(lease, metadata) : ReplayMetadata",
                 "+Chunk(lease, index, chunk) : ReplayChunkInfo", "+ReplayBatch(lease, batch) : ReplayBatchReceipt"])
    pctrl = Box("DedicatedController", "ApiController", [], ["+Ticket(command) : DedicatedTicket"])
    monitor = Box("DedicatedLeaseMonitor", "BackgroundService", [], ["#ExecuteAsync(token) : Task", "(every 5 s: InterruptExpired)"])
    iserv = Box("IDedicatedServerService", "interface", [],
                ["+Authenticate(key) : bool", "+Ticket(player, command, authVersion) : Task<DedicatedTicket>",
                 "+Poll(worker, protocol) : Task<DedicatedAllocation>", "+Renew(command, ready, worker) : Task<DedicatedHeartbeat>",
                 "+Acknowledge(command, worker) : Task", "+AuthorizeAdmission(command, worker) : Task", "+Complete(completion, worker) : Task",
                 "+Release(command, worker) : Task", "+InterruptExpired() : Task", "+Telemetry(lease, batch, worker) : Task<TelemetryReceipt>",
                 "+SaveReplay / UploadReplay / UploadReplayBatch(…)", "+LiveMatches() : Task<List<LiveMatchDto>>"], interface=True)
    serv = Box("DedicatedServerService", None, ["-unit : IUnitOfWork", "-leases : DedicatedLeaseRepository", "-settings : ServerSettings"], [])
    repo = Box("DedicatedLeaseRepository", "Redis, Lua scripts", [],
               ["+Reserve(job, limit, seconds) : DedicatedAllocation", "+Activate(match, seconds) : DedicatedAllocation",
                "+Poll(worker, seconds) : DedicatedAllocation", "+Renew(lease, worker, state, seconds) : bool",
                "+Release(lease, worker) : DedicatedAllocation", "+ReadMatch(match) / ReadLease(lease, worker)", "+IsWaiting(match) : bool",
                "+CancelReservation(match)", "+SaveLive(match, live) / Live(match)"])

    x0, y0 = 10, 10
    worker.at(x0 + 8, y0 + 18)
    admission.at(worker.x + worker.w + tw("«use» (verify ticket)", FS, italic=True) + 16, worker.y)
    unity_h = worker.h + 26
    wy = y0 + unity_h + 26
    wctrl.at(x0 + 8, wy + 18)
    pctrl.at(wctrl.x + wctrl.w + 26, wctrl.y)
    monitor.at(pctrl.x, pctrl.y + pctrl.h + 18)
    iserv.at(pctrl.x, monitor.y + monitor.h + 26)
    serv.at(wctrl.x, max(wctrl.y + wctrl.h + 26, iserv.y))
    repo.at(wctrl.x, serv.y + serv.h + 26)
    W = max(admission.x + admission.w, iserv.x + iserv.w, monitor.x + monitor.w) + 18
    api_h = max(iserv.y + iserv.h, repo.y + repo.h) - wy + 10
    H = wy + api_h + 10
    c = Canvas(W, H)
    package(c, x0, y0, W - 20, unity_h, "Dedicated game server (Unity Linux build)")
    package(c, x0, wy, W - 20, api_h, "Web API")
    for b in (worker, admission, wctrl, pctrl, monitor, iserv, serv, repo):
        b.draw(c)
    link(c, [worker.right(0.35), (admission.x, worker.y + worker.h * 0.35)], "dep", "«use» (verify ticket)", (worker.x + worker.w + 5, worker.y + worker.h * 0.35 - 10))
    xm = worker.x + worker.w * 0.5
    link(c, [worker.bottom(0.5), (xm, wctrl.y)], "dep", "HTTPS api/Server/* (service key)", (xm + 4, worker.y + worker.h + 8))
    # controllers and monitor to the interface
    xi = iserv.x + iserv.w * 0.25
    link(c, [wctrl.right(0.85), (iserv.x, wctrl.y + wctrl.h * 0.85)] if wctrl.y + wctrl.h * 0.85 > iserv.y + 6 else
         [wctrl.right(0.85), (iserv.x - 10, wctrl.y + wctrl.h * 0.85), (iserv.x - 10, iserv.y + 12), (iserv.x, iserv.y + 12)])
    xp = pctrl.x + pctrl.w + 8
    link(c, [pctrl.right(0.5), (xp + max(0, monitor.x + monitor.w - pctrl.x - pctrl.w), pctrl.y + pctrl.h * 0.5),
             (xp + max(0, monitor.x + monitor.w - pctrl.x - pctrl.w), iserv.y - 8), (iserv.x + iserv.w * 0.75, iserv.y - 8), (iserv.x + iserv.w * 0.75, iserv.y)])
    link(c, [monitor.bottom(0.3), (monitor.x + monitor.w * 0.3, iserv.y)])
    # realization and repository
    ys = serv.y + serv.h * 0.5
    link(c, [serv.right(0.5), (iserv.x, ys)], "real")
    link(c, [serv.bottom(0.5), (serv.x + serv.w * 0.5, repo.y)])
    return c.save(path)


def render(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    return [training(os.path.join(out_dir, "r4v2_cls_training.png")), dedicated(os.path.join(out_dir, "r4v2_cls_dedicated.png"))]


if __name__ == "__main__":
    import v2lib
    for p in render(v2lib.NEW_DIAGRAMS):
        print(p)

from collections import defaultdict
from dataclasses import dataclass
from .models import TIMING_TOLERANCE_SECONDS, AnalyzeRequest, Shot, has_raw_timing, observed_timing

# Mỗi mã lỗi có mức độ nghiêm trọng và một lời khuyên cố định để giải thích kết quả.
TIPS = {
    "Early": (1, "Thả nút muộn hơn để vợt đến bóng đúng thời điểm."),
    "Late": (1, "Chuẩn bị vợt và thả nút sớm hơn; di chuyển vào vị trí đón bóng."),
    "LateServe": (1, "Chuẩn bị giao bóng sớm và tiếp xúc trong cửa sổ thời điểm."),
    "Kitchen": (3, "Đưa cả hai chân ra ngoài vùng cấm vô lê trước khi vô lê."),
    "Momentum": (3, "Giữ thăng bằng sau vô lê, tránh để đà đưa chân vào vùng cấm vô lê."),
    "Net": (2, "Tiếp xúc bóng phía trước người và kiểm tra độ cao qua lưới."),
    "Out": (2, "Ưu tiên kiểm soát hướng và lực để giữ bóng trong sân."),
    "Target": (1, "Điều chỉnh hướng về vùng đích trước khi tăng lực."),
    "Movement": (2, "Hồi vị sau cú đánh và chuẩn bị cho bóng tiếp theo."),
    "DinkTooHigh": (2, "Bóng ngắn qua lưới cao hơn mức tham chiếu. So sánh điểm chạm và đường bóng với cú mẫu của bài tập."),
    "ServeFeet": (3, "Giữ chân sau đường biên cuối sân và trong ô giao trước khi tiếp bóng."),
    "WrongInput": (1, "Giữ đúng tổ hợp kỹ thuật theo hướng dẫn."),
    "Spacing": (2, "Giữ cùng hàng với đồng đội và che khoảng trống giữa sân."),
    "Miss": (2, "Di chuyển vào tầm bóng trước khi vung vợt; ưu tiên tiếp xúc bóng ổn định."),
    "DoubleBounce": (2, "Chuẩn bị vị trí đón bóng sớm để trả bóng trước lần nảy thứ hai."),
}
NAMES = {"Early": "Đánh sớm", "Late": "Đánh muộn", "LateServe": "Giao bóng muộn", "Kitchen": "Vô lê trong vùng cấm vô lê",
         "Momentum": "Đà vô lê vào vùng cấm vô lê", "Net": "Bóng chạm lưới", "Out": "Bóng ngoài sân", "Target": "Chưa trúng vùng đích",
         "Movement": "Chưa hồi vị", "DinkTooHigh": "Bóng ngắn quá cao", "ServeFeet": "Chân giao bóng sai",
         "WrongInput": "Sai tổ hợp kỹ thuật", "Spacing": "Khoảng cách đội hình",
         "Miss": "Đánh hụt", "DoubleBounce": "Không trả bóng trước lần nảy thứ hai"}
TECHNIQUES = {"Serve": "giao bóng", "Return": "trả giao bóng", "Drive": "đánh bạt", "Dink": "dink", "Volley": "vô lê",
              "Drop": "bỏ nhỏ", "Smash": "đập bóng", "Reset": "reset", "Lob": "lốp bóng"}


def observations(s: Shot, threshold: float | None):
    """Yield observable opportunities; missing/engine-controlled values are not failures."""
    # Mỗi yield trả mã lỗi, có mắc lỗi hay không và bằng chứng. Cú hợp lệ vẫn được tính vào mẫu số.
    outcome = "Miss" if s.outcome == "ServeMiss" else s.outcome
    timing = observed_timing(s)
    if timing is not None:
        # Sai số âm là đánh sớm, dương là đánh muộn. Ngưỡng mặc định là 65 ms.
        source = "rawRelease" if has_raw_timing(s) else "unassistedContact"
        if s.kind == "Serve":
            yield "LateServe", timing > TIMING_TOLERANCE_SECONDS, f"{source}={timing:.4f}s"
        else:
            yield "Early", timing < -TIMING_TOLERANCE_SECONDS, f"{source}={timing:.4f}s"
            yield "Late", timing > TIMING_TOLERANCE_SECONDS, f"{source}={timing:.4f}s"
    if s.outcome == "LateServe":
        if timing is None:
            yield "LateServe", True, "serve window expired"
    if timing is None:
        for code in ("Early", "Late"):
            if s.outcome in ("Early", "Late"):
                yield code, s.outcome == code, f"input outcome={s.outcome}"
    if s.volley is True and s.kitchen is not None:
        yield "Kitchen", s.kitchen, f"kitchen={s.kitchen}"
    if s.volley is True and s.momentum is not None:
        yield "Momentum", s.momentum, f"momentum={s.momentum}"
    if outcome != "unknown":
        for code in ("Net", "Out", "ServeFeet", "WrongInput", "Spacing", "Miss", "DoubleBounce"):
            yield code, outcome == code, f"outcome={s.outcome}"
    # Điểm rơi chỉ dùng để chấm khả năng ngắm khi người chơi tự điều khiển hướng bóng.
    if not s.engineAimed and s.targetHit is not None:
        yield "Target", not s.targetHit, f"targetHit={s.targetHit}"
    if s.recovered is not None:
        yield "Movement", not s.recovered, f"recovered={s.recovered}"
    if s.kind == "Dink" and s.netClearance is not None and s.netClearance >= 0 and threshold is not None:
        trajectory = "engineAimedTrajectory" if s.engineAimed else "trajectory"
        yield "DinkTooHigh", s.netClearance > threshold, f"{trajectory}.netClearance={s.netClearance:.3f}m"


def analyze(request: AnalyzeRequest, tier_predictor=None, drill_ranker=None):
    # findings giữ các lỗi cụ thể theo từng cú. rows và games giữ số lần lỗi trên số lần quan sát.
    findings, rows = [], {}
    games = {}
    seen = set()

    def count(target, technique, code, severity, failed):
        row = target.setdefault((technique, code), dict(
            technique=technique, code=code, opportunities=0, errors=0, severity=severity))
        row["opportunities"] += 1
        row["errors"] += int(failed)

    for s in sorted(request.shots, key=lambda x: x.sequence):
        if s.shotId in seen:
            raise ValueError("duplicate shotId")
        seen.add(s.shotId)
        game = games.setdefault(s.gameNumber, {}) if s.gameNumber is not None else None
        # Chỉ so chiều cao Dink với ngưỡng đã hiệu chỉnh trong cùng điều kiện hỗ trợ và cú mẫu.
        threshold = request.dinkClearanceThreshold
        if (request.dinkAssisted is not None and s.assisted != request.dinkAssisted
                or request.dinkEngineAimed is not None and s.engineAimed != request.dinkEngineAimed
                or request.dinkReferenceId is not None and s.referenceId != request.dinkReferenceId):
            threshold = None
        for code, failed, evidence in observations(s, threshold):
            severity, tip = TIPS[code]
            count(rows, s.technique, code, severity, failed)
            if game is not None:
                count(game, s.technique, code, severity, failed)
            if failed:
                findings.append(dict(shotId=s.shotId, technique=s.technique, code=code,
                                     severity=severity, tip=tip, evidence=evidence, ruleVersion=request.ruleVersion))
    metrics = list(rows.values())
    match_only = request.ruleVersion == "rules-v2"
    ranked = rank_errors(metrics, [] if match_only else request.history)
    # Lọc bài theo điều kiện tiên quyết trước khi xếp gợi ý.
    completed = set(request.completedLessons)
    available = [drill for drill in request.drills if set(drill.prerequisites) <= completed]
    tier = tier_predictor(request) if tier_predictor else dict(status="model_disabled", opportunities=0)
    recommendations = recommend_drills(available, ranked, tier, request.fallbackLesson, request.resumeActive, drill_ranker,
                                       match_only=match_only)
    return dict(sessionId=request.sessionId, ruleVersion=request.ruleVersion,
                summary=session_summary(request.shots, metrics, findings), findings=findings,
                metrics=metrics, recommendations=recommendations, tier=tier,
                gameMetrics=[dict(gameNumber=number, metrics=list(games[number].values())) for number in sorted(games)])


@dataclass
class ErrorHistory:
    opportunities: int = 0
    errors: int = 0
    severity: int = 0
    recency: int = 0


def rank_errors(current_metrics, history):
    aggregate = defaultdict(ErrorHistory)
    # Gộp phiên hiện tại và lịch sử theo cặp kỹ thuật và lỗi. age = 0 là phiên hiện tại.
    for age, metrics in enumerate([current_metrics] + [[m.model_dump() for m in h] for h in history]):
        for row in metrics:
            key = row["technique"], row["code"]
            counts = aggregate[key]
            counts.opportunities += row["opportunities"]
            counts.errors += row["errors"]
            counts.severity = max(counts.severity, row["severity"])
            if row["errors"]:
                counts.recency = max(counts.recency, 10 - age)
    # Cần ít nhất 5 lần quan sát và có lỗi mới đưa lỗi đó vào danh sách ưu tiên.
    eligible = [(key, counts) for key, counts in aggregate.items() if counts.opportunities >= 5 and counts.errors]

    def priority(entry):
        # sorted xếp tăng dần. Dấu âm đưa tỷ lệ lỗi cao, lỗi nặng và lỗi mới lên đầu theo thứ tự đó.
        key, counts = entry
        return -counts.errors / counts.opportunities, -counts.severity, -counts.recency, key

    return sorted(eligible, key=priority)


def recommend_drills(available, ranked_errors, tier, fallback_lesson, resume_active, drill_ranker=None, *, match_only=False):
    target_tier = None
    if not match_only and tier.get("status") == "ready":
        target_tier = {"beginner": 0, "intermediate": 1, "advanced": 2}.get(tier.get("tier"))
    if target_tier is not None:
        available.sort(key=lambda d: abs(d.tier - target_tier))
    recommendations, selected = [], set()
    for (technique, code), counts in ranked_errors:
        candidates = [drill for drill in available if drill.skill == technique and drill.id not in selected]
        # MiniLM thử xếp lại bài cùng kỹ thuật. Sau khi có thứ tự trả về, các nhóm sau dùng bộ luật.
        if drill_ranker is not None and len(candidates) >= 2:
            ranked = drill_ranker(technique, code, counts.errors, counts.opportunities, candidates)
            if ranked is not None:
                candidates = ranked
                drill_ranker = None
                if target_tier is not None:
                    # Sắp xếp ổn định giữ thứ tự MiniLM trong nhóm bài gần trình độ như nhau.
                    candidates.sort(key=lambda d: abs(d.tier - target_tier))
        for drill in candidates:
            if drill.id in selected:
                continue
            selected.add(drill.id)
            period = "trận này" if match_only else "các phiên gần đây"
            recommendations.append(dict(id=drill.id, title=drill.title,
                                        reason=f"{NAMES[code]} khi {TECHNIQUES.get(technique, technique)}: "
                                               f"{counts.errors}/{counts.opportunities} lần quan sát trong {period}"))
            if len(recommendations) == 3:
                break
        if len(recommendations) == 3:
            break
    # Khi chưa tìm được bài theo lỗi, dùng trình độ hoặc lộ trình có sẵn. Ưu tiên để người chơi tiếp tục lượt đang dở.
    if not match_only and not recommendations:
        fallback = next((d for d in available if d.id == fallback_lesson), None)
        tier_fallback = next((d for d in available if d.tier == target_tier), None) if target_tier is not None and not resume_active else None
        fallback = tier_fallback or fallback
        fallback = fallback or next(iter(available), None)
        if fallback:
            recommendations.append(dict(id=fallback.id, title=fallback.title, reason="Bài tập phù hợp với mức kỹ năng đã quan sát." if tier_fallback else "Tiếp tục lộ trình luyện tập hiện tại."))
    return recommendations


def session_summary(shots, metrics, findings):
    """Describe this session's measured events, even when it has no technique fault."""
    # Tóm tắt chỉ dùng số liệu của phiên đang xem. Lịch sử đã được dùng ở bước chọn bài gợi ý.
    if not shots:
        return "Phiên này chưa ghi nhận được cú đánh. Hãy hoàn thành một lượt có giao và trả bóng để HLV thống kê."
    contacts = sum(s.contact is not None for s in shots)
    serves = sum(s.kind == "Serve" for s in shots)
    lines = [f"Đã ghi nhận {len(shots)} lượt đánh, {contacts} lần tiếp xúc bóng và {serves} lượt giao bóng."]
    counts = defaultdict(lambda: [0, 0])
    for row in metrics:
        counts[row["code"]][0] += row["opportunities"]
        counts[row["code"]][1] += row["errors"]
    errors = sorted(((code, n) for code, n in counts.items() if n[1]), key=lambda item: (-item[1][1], item[0]))
    other_faults = sum(s.outcome in {"Fault", "ServeMotion", "ServeShort", "ServeWrongCourt", "OwnCourt", "TwoBounce",
                                   "DoubleHit", "NetTouch", "BodyHit", "PermanentObject"} for s in shots)
    if errors:
        lines.append("Cần cải thiện trong phiên này: " + "; ".join(f"{NAMES[code]} {n[1]}/{n[0]} lần quan sát" for code, n in errors[:2]) + ".")
    elif other_faults:
        lines.append(f"Có {other_faults} lượt ghi nhận vi phạm luật ngoài các tiêu chí kỹ thuật đang đo. Hãy xem thông báo trọng tài và luyện lại giao, trả bóng.")
    elif contacts:
        lines.append("Chưa ghi nhận lỗi trong các tiêu chí đã đo. Hãy duy trì khả năng tiếp xúc bóng và luyện kiểm soát điểm rơi.")
    else:
        lines.append("Chưa ghi nhận lần tiếp xúc bóng; hãy di chuyển vào tầm bóng và luyện giao, trả bóng trước.")
    if findings:
        priority = max(findings, key=lambda f: f["severity"])
        lines.append(priority["tip"])
    return "\n".join(lines)

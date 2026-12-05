import hmac
import os
from fastapi import Depends, FastAPI, Header, HTTPException
from .calibration import CoachingCalibration
from .engine import analyze
from .minilm import MiniLmDrillRanker
from .models import AnalyzeRequest
from .tier import TierPredictor

app = FastAPI(title="PickleVerse Hybrid AI", docs_url=None, redoc_url=None)
# Nạp các mô hình tùy chọn và ngưỡng đã duyệt một lần khi dịch vụ khởi động.
predictor = TierPredictor(os.getenv("AI_MODEL_PATH"), os.getenv("AI_ENABLE_MODEL", "false").lower() == "true")
drill_ranker = MiniLmDrillRanker(os.getenv("AI_DRILL_RANKER_PATH", "/app/minilm"),
                                os.getenv("AI_ENABLE_DRILL_RANKER", "false").lower() == "true")
calibration = CoachingCalibration(os.getenv("AI_COACHING_CALIBRATION_PATH"), os.getenv("AI_COACHING_CALIBRATION_SHA256"))


def authorize(x_ai_key: str = Header(default="")):
    expected = os.getenv("AI_SERVICE_KEY", "")
    if len(expected) < 32 or not hmac.compare_digest(expected, x_ai_key):
        raise HTTPException(401, "Service authentication required")


@app.get("/health")
def health():
    return {"status": "ok"}


@app.get("/ready")
def ready():
    if len(os.getenv("AI_SERVICE_KEY", "")) < 32:
        raise HTTPException(503, "Service key is not configured")
    return {"status": "ready", "ruleVersion": "rules-v1", "model": predictor.status,
            "drillRanker": drill_ranker.status, "coachingCalibration": calibration.status}


@app.post("/v1/analyze-session", dependencies=[Depends(authorize)])
def analyze_session(request: AnalyzeRequest):
    # Worker .NET gọi endpoint này. Bộ luật chấm cú đánh, còn hai mô hình hỗ trợ đề xuất bài tập.
    try:
        return analyze(calibration.bind(request), predictor.predict, drill_ranker.rank)
    except ValueError as error:
        raise HTTPException(422, str(error)) from error

from typing import Literal
from pydantic import BaseModel, ConfigDict, Field


class WireModel(BaseModel):
    model_config = ConfigDict(extra="forbid", allow_inf_nan=False)


class Shot(WireModel):
    # Mỗi bản ghi mô tả một lượt đánh hoặc cơ hội đánh hụt. None nghĩa là thiếu dữ liệu quan sát.
    shotId: str = Field(min_length=1, max_length=100)
    kind: str = Field(max_length=40)
    technique: str = Field(max_length=40)
    source: str = Field(default="", max_length=40)
    outcome: str = Field(default="unknown", max_length=40)
    sequence: int = Field(ge=0)
    rally: int = Field(default=0, ge=0)
    gameNumber: int | None = Field(default=None, ge=1, le=3)
    time: float = Field(default=0, ge=0)
    timingError: float | None = None
    # Nhóm raw ghi thao tác của người chơi trước khi game áp dụng hỗ trợ cho cú đánh.
    rawPressedAt: float | None = Field(default=None, ge=0)
    rawReleasedAt: float | None = Field(default=None, ge=0)
    rawTimingError: float | None = None
    rawInputMask: int | None = Field(default=None, ge=0, le=31)
    rawTechnique: str | None = Field(default=None, max_length=40)
    rawCrossCourt: bool | None = None
    rawPower: bool | None = None
    rawPosition: list[float] | None = Field(default=None, min_length=3, max_length=3)
    referenceId: str | None = Field(default=None, max_length=36)
    contact: list[float] | None = Field(default=None, min_length=3, max_length=3)
    leftFoot: list[float] | None = Field(default=None, min_length=3, max_length=3)
    rightFoot: list[float] | None = Field(default=None, min_length=3, max_length=3)
    intendedTarget: list[float] | None = Field(default=None, min_length=3, max_length=3)
    landing: list[float] | None = Field(default=None, min_length=3, max_length=3)
    kitchen: bool | None = None
    volley: bool | None = None
    momentum: bool | None = None
    recovered: bool | None = None
    targetHit: bool | None = None
    bounces: int | None = Field(default=None, ge=0)
    netClearance: float | None = None
    engineAimed: bool = True
    assisted: bool = True


TIMING_TOLERANCE_SECONDS = .065


def has_raw_timing(shot: Shot) -> bool:
    return shot.rawTimingError is not None and shot.rawReleasedAt is not None and shot.rawPosition is not None


def observed_timing(shot: Shot) -> float | None:
    # Ưu tiên thời điểm thả nút thực tế. Dùng sai số tiếp xúc khi cú đánh không được hỗ trợ.
    if has_raw_timing(shot):
        return shot.rawTimingError
    if not shot.assisted:
        return shot.timingError
    return None


class Metric(WireModel):
    technique: str
    code: str
    opportunities: int = Field(ge=0)
    errors: int = Field(ge=0)
    severity: int


class Drill(WireModel):
    id: str
    title: str
    skill: str
    tier: int = Field(default=0, ge=0, le=3)
    prerequisites: list[str] = Field(default_factory=list)


class AnalyzeRequest(WireModel):
    sessionId: str
    ruleVersion: Literal["rules-v1", "rules-v2"] = "rules-v1"
    mode: str
    gameVersion: str = Field(default="", max_length=80)
    # shots dùng để chấm phiên hiện tại. onboardingShots là dữ liệu để ước lượng trình độ.
    shots: list[Shot] = Field(max_length=100000)
    onboardingShots: list[Shot] = Field(default_factory=list, max_length=3000)
    useInitialTrainingEvidence: bool = False
    history: list[list[Metric]] = Field(default_factory=list, max_length=9)
    drills: list[Drill] = Field(default_factory=list)
    completedLessons: list[str] = Field(default_factory=list)
    fallbackLesson: str = "serve"
    resumeActive: bool = False
    # FastAPI chỉ gắn ngưỡng Dink từ tệp hiệu chỉnh hợp lệ cho đúng ngữ cảnh chơi.
    dinkClearanceThreshold: float | None = None
    dinkAssisted: bool | None = None
    dinkEngineAimed: bool | None = None
    dinkReferenceId: str | None = None

from app.main import analyze_session, ready
from app.models import AnalyzeRequest


if __name__ == "__main__":
    status = ready()
    assert status["drillRanker"] == "enabled", status
    session = AnalyzeRequest(
        sessionId="minilm-build-smoke",
        mode="training",
        shots=[dict(shotId=str(i), sequence=i, kind="Volley", technique="Volley", recovered=False)
               for i in range(6)],
        drills=[dict(id="volley", title="Volley", skill="Volley"),
                dict(id="volley-recovery", title="Volley and recover", skill="Volley", tier=2,
                     prerequisites=["volley", "footwork"])],
        completedLessons=["volley", "footwork"],
    )
    result = analyze_session(session)
    assert result["findings"][0]["code"] == "Movement", result
    assert result["recommendations"][0]["id"] == "volley-recovery", result["recommendations"]
    assert ready()["drillRanker"] == "enabled"
    print("MiniLM checkpoint loaded and ranked an unlocked recovery drill in the offline image build")

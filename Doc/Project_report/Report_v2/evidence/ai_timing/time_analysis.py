"""Timing of 50 analysis requests of the AI coaching service (NFR-04, TC-N05).

Starts the service of the repository (src/AiService, uvicorn, one worker as in the Dockerfile) on this computer
with the MiniLM drill ranker enabled (checkpoint of the pinned revision in the Dockerfile, checksums verified), sends
one warm-up request and then 50 requests with the shared contract fixture contracts/hybrid-ai/session-v1.json, and
writes the duration of each request over loopback. Usage: python time_analysis.py <repo> <minilm dir> <python>
"""
import json
import os
import secrets
import statistics
import subprocess
import sys
import time
import urllib.request

repo, minilm, python = sys.argv[1], sys.argv[2], sys.argv[3]
out_dir = os.path.dirname(os.path.abspath(__file__))
key = secrets.token_hex(24)  # throw-away key for this local run only
env = dict(os.environ, AI_SERVICE_KEY=key, AI_ENABLE_DRILL_RANKER="true", AI_DRILL_RANKER_PATH=minilm, TOKENIZERS_PARALLELISM="false")
service = subprocess.Popen([python, "-m", "uvicorn", "app.main:app", "--host", "127.0.0.1", "--port", "8765", "--workers", "1"],
                           cwd=os.path.join(repo, "src", "AiService"), env=env, stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
try:
    ready = None
    for _ in range(120):
        try:
            ready = json.load(urllib.request.urlopen("http://127.0.0.1:8765/ready", timeout=2))
            break
        except Exception:
            time.sleep(0.5)
    body = open(os.path.join(repo, "contracts", "hybrid-ai", "session-v1.json"), "rb").read()

    def analyse():
        request = urllib.request.Request("http://127.0.0.1:8765/v1/analyze-session", data=body, method="POST",
                                         headers={"Content-Type": "application/json", "X-AI-Key": key})
        start = time.perf_counter()
        with urllib.request.urlopen(request, timeout=30) as response:
            payload = json.load(response)
            status = response.status
        return (time.perf_counter() - start) * 1000, status, payload

    _, _, sample = analyse()
    rows = [analyse()[:2] for _ in range(50)]
    times = sorted(t for t, _ in rows)
    p95 = times[int(round(0.95 * len(times))) - 1]
    result = {
        "date": time.strftime("%Y-%m-%d %H:%M:%S"),
        "ready": ready,
        "requests": len(rows),
        "status_200": sum(1 for _, s in rows if s == 200),
        "ms_min": round(times[0], 1), "ms_median": round(statistics.median(times), 1),
        "ms_p95": round(p95, 1), "ms_max": round(times[-1], 1),
        "threshold_ms": 1000,
        "sample_keys": sorted(sample.keys()) if isinstance(sample, dict) else str(type(sample)),
        "durations_ms": [round(t, 1) for t, _ in rows],
    }
    with open(os.path.join(out_dir, "ai_timing_50.json"), "w", encoding="utf-8") as f:
        json.dump(result, f, indent=1)
    print(json.dumps({k: v for k, v in result.items() if k != "durations_ms"}, indent=1))
finally:
    service.terminate()
    service.wait(timeout=20)

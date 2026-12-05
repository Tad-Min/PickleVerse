"""Summarise network-quality-*.jsonl files: RTT and frame rate per match and overall (NFR-02 / TC-N02, TC-N03)."""
import glob, json, sys, os, statistics as st
def pct(v, p):
    v = sorted(v); return v[min(len(v) - 1, int(round((len(v) - 1) * p)))] if v else float("nan")
files = sorted(glob.glob(sys.argv[1]))
rows, order = {}, []
for f in files:
    for line in open(f, encoding="utf-8"):
        line = line.strip()
        if not line: continue
        s = json.loads(line); m = s["matchId"] or "?"
        if m not in rows: rows[m] = []; order.append(m)
        rows[m].append(dict(s, file=os.path.basename(f)))
allrtt, allfps, allfp95 = [], [], []
for m in order:
    r = rows[m]; rtt = [x["rttSeconds"] * 1000 for x in r if x["rttSeconds"] > 0]
    fps = [x["fps"] for x in r]; fp95 = [x["frameP95Milliseconds"] for x in r if x["frameP95Milliseconds"] > 0]
    conn = sorted({x["connection"] for x in r}); reg = sorted({x["region"] for x in r})
    allrtt += rtt; allfps += fps; allfp95 += fp95
    print("match %s  %s–%s UTC  %s  region %s  samples %d  RTT p50 %3.0f ms  p95 %3.0f ms  max %3.0f ms  FPS mean %.1f  frame-time p95 (median of windows) %.1f ms"
          % (m[:8], r[0]["utc"][11:19], r[-1]["utc"][11:19], "/".join(conn), "/".join(reg), len(r), pct(rtt, .5), pct(rtt, .95), max(rtt) if rtt else float("nan"),
             st.mean(fps), st.median(fp95) if fp95 else float("nan")))
print("ALL: matches %d, samples %d, RTT p50 %.0f ms, p95 %.0f ms, max %.0f ms; FPS mean %.1f, frame-time p95 median %.1f ms (≈ %.0f FPS), worst window %.1f ms"
      % (len(order), len(allrtt), pct(allrtt, .5), pct(allrtt, .95), max(allrtt), st.mean(allfps), st.median(allfp95), 1000 / st.median(allfp95), max(allfp95)))

// Load test of the public read endpoints of the PickleVerse Web API on staging (NFR-03, TC-N04).
// Run: k6 run -e VUS=<n> -e HOLD=<duration> --summary-export <file> read_mix.js
// Only anonymous endpoints are called: the test does not sign in to any account. Each virtual user reads the
// leaderboard, then the public profile of a player from it, and every fifth iteration the readiness probe,
// with 1-3 s of think time between iterations.
import http from "k6/http";
import { check, sleep } from "k6";

const BASE = __ENV.BASE || "https://tad-min.io.vn";
const VUS = parseInt(__ENV.VUS || "150", 10);
const HOLD = __ENV.HOLD || "2m";

export const options = {
  scenarios: {
    read_mix: {
      executor: "ramping-vus",
      startVUs: 0,
      stages: [
        { duration: VUS > 500 ? "1m" : "30s", target: VUS },
        { duration: HOLD, target: VUS },
        { duration: "30s", target: 0 },
      ],
      gracefulRampDown: "10s",
    },
  },
  thresholds: {
    http_req_duration: ["p(95)<500"],
    http_req_failed: ["rate<0.01"],
  },
  summaryTrendStats: ["avg", "min", "med", "p(90)", "p(95)", "p(99)", "max"],
  userAgent: "PickleVerse-capstone-load-test/1.0 (k6)",
};

export function setup() {
  const res = http.get(`${BASE}/api/Profiles/leaderboard`);
  const ids = (res.json("data") || []).map((p) => p.userId).filter(Boolean);
  if (ids.length === 0) throw new Error("The leaderboard returned no players.");
  return { ids };
}

export default function (data) {
  const board = http.get(`${BASE}/api/Profiles/leaderboard`, { tags: { endpoint: "leaderboard" } });
  check(board, { "leaderboard 200": (r) => r.status === 200 });
  const id = data.ids[Math.floor(Math.random() * data.ids.length)];
  const profile = http.get(`${BASE}/api/Profiles/${id}`, { tags: { endpoint: "profile" } });
  check(profile, { "profile 200": (r) => r.status === 200 });
  if (__ITER % 5 === 0) {
    const ready = http.get(`${BASE}/health/ready`, { tags: { endpoint: "health" } });
    check(ready, { "ready 200": (r) => r.status === 200 });
  }
  sleep(1 + Math.random() * 2);
}

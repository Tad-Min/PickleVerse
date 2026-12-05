"""Individual contribution figures for Report 7 §VIII.4, generated from Git and the GitHub REST API (public repository)."""
import json
import os
import subprocess
import urllib.error
import urllib.request

from v2lib import REPO

API = "https://api.github.com/repos/Tad-Min/PickleVerse"
LOGIN = {"Huy19N": "Nguyễn Gia Huy", "Tad-Min": "Nguyễn Văn Thành Đạt", "Kienht7704": "Huỳnh Trung Kiên", "anhbathung": "Trần Nguyễn Hiếu Thuận"}
AUTHOR = {"Nguyễn Gia Huy": "Nguyễn Gia Huy", "Nguyễn Văn Thành Đạt": "Nguyễn Văn Thành Đạt", "Kienht7704": "Huỳnh Trung Kiên", "anhbathung": "Trần Nguyễn Hiếu Thuận"}
CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "old", "github_api_cache.json")
_MEMO = {}


def _get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "report-builder", "Accept": "application/vnd.github+json"})
    with urllib.request.urlopen(req, timeout=30) as r:
        return json.loads(r.read().decode("utf-8"))


def _github():
    """Pull requests, their reviews and the closed issues from the GitHub API. The last successful answer is kept in
    CACHE and used when the anonymous rate limit is reached; the Git figures are always read fresh."""
    if "data" in _MEMO:
        return _MEMO["data"]
    try:
        pulls = _get(API + "/pulls?state=all&per_page=100")
        reviews = {str(p["number"]): _get(API + "/pulls/%d/reviews" % p["number"]) for p in pulls}
        issues = [i for i in _get(API + "/issues?state=closed&per_page=100") if "pull_request" not in i]
        details = {str(i["number"]): _get(API + "/issues/%d" % i["number"]) for i in issues}
        data = dict(pulls=pulls, reviews=reviews, details=details)
        with open(CACHE, "w", encoding="utf-8") as f:
            json.dump(data, f)
    except (urllib.error.URLError, OSError):
        with open(CACHE, encoding="utf-8") as f:
            data = json.load(f)
    _MEMO["data"] = data
    return data


def collect(ref="origin/main"):
    out = subprocess.run(["git", "-C", REPO, "shortlog", "-sn", ref], capture_output=True, text=True, encoding="utf-8").stdout
    commits = {}
    for line in out.splitlines():
        n, name = line.strip().split("\t", 1)
        commits[AUTHOR.get(name, name)] = int(n)
    head = subprocess.run(["git", "-C", REPO, "rev-parse", "--short", ref], capture_output=True, text=True).stdout.strip()
    gh = _github()
    pulls = gh["pulls"]
    merged, reviewed = {}, {}
    for p in pulls:
        if p.get("merged_at"):
            who = LOGIN.get(p["user"]["login"], p["user"]["login"])
            merged.setdefault(who, []).append(p["number"])
        for rv in gh["reviews"].get(str(p["number"]), []):
            who = LOGIN.get(rv["user"]["login"], rv["user"]["login"])
            reviewed.setdefault(who, set()).add(p["number"])
    closed = {}
    for num, detail in gh["details"].items():
        who = LOGIN.get((detail.get("closed_by") or {}).get("login", ""), "")
        if who:
            closed.setdefault(who, []).append(int(num))
    return dict(head=head, commits=commits, merged=merged, reviewed={k: sorted(v) for k, v in reviewed.items()}, closed=closed,
                pulls=[(p["number"], p["title"], LOGIN.get(p["user"]["login"], p["user"]["login"]), (p.get("merged_at") or "")[:10]) for p in pulls])


if __name__ == "__main__":
    import pprint
    pprint.pprint(collect())

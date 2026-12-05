"""Regenerates the API endpoint list from the current controllers with the extractor of the v1.x reports and
writes it to Report_v2/build/api_endpoints.json (the v1.x file is left unchanged)."""
import json
import os

import v2lib  # noqa: F401  (adds the old build folder to sys.path)
import api_extract as A

OUT = os.path.join(v2lib.HERE, "api_endpoints.json")


def main():
    endpoints = A.parse()
    files = A.sources()
    for e in endpoints:
        who = A.literal_usage(e["route"], files) | A.dynamic_usage(e["route"], e["method"], files)
        e["usedBy"] = A.OVERRIDES.get((e["method"], e["route"])) or ", ".join(sorted(who)) or "Not called"
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(endpoints, f, ensure_ascii=False, indent=1)
    print(len(endpoints), "endpoints in", len({e["controller"] for e in endpoints}), "controller classes ->", OUT)


def load():
    with open(OUT, encoding="utf-8") as f:
        return json.load(f)


if __name__ == "__main__":
    main()

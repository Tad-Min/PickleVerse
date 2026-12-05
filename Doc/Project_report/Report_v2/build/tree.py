"""Folder trees of the codebases, generated from the files tracked by Git (git ls-files), for Report 4 §1.5."""
import collections
import subprocess

from v2lib import REPO

REF = "origin/main"

ROOTS = [
    ("Unity client and dedicated server", "My project/Assets/Scripts", 2),
    ("Web API", "src/Backend", 2),
    ("AI coaching service", "src/AiService", 2),
    ("Administration web application", "src/Frontend/src", 2),
    ("Tests", "src/Testing", 1),
]


def tracked(prefix):
    # files of origin/main (not of the checked-out branch), so that the trees describe the main branch
    out = subprocess.run(["git", "-C", REPO, "ls-tree", "-r", "--name-only", REF, "--", prefix], capture_output=True, text=True, encoding="utf-8").stdout
    return [l for l in out.splitlines() if l and not l.endswith(".meta")]


def tree(prefix, depth):
    files = tracked(prefix)
    counts = collections.Counter()
    for f in files:
        rel = f[len(prefix) + 1:].split("/")
        for d in range(1, min(depth, len(rel) - 1) + 1):
            counts["/".join(rel[:d])] += 1
    lines = ["%s/  (%d files)" % (prefix, len(files))]

    def walk(parent, level):
        kids = sorted(k for k in counts if k.count("/") == level and (k.startswith(parent + "/") if parent else True))
        for i, k in enumerate(kids):
            last = i == len(kids) - 1
            indent = "".join("    " if x else "│   " for x in stack)
            lines.append("%s%s %s/  (%d)" % (indent, "└──" if last else "├──", k.split("/")[-1], counts[k]))
            if level + 1 < depth:
                stack.append(last)
                walk(k, level + 1)
                stack.pop()
    stack = []
    walk("", 0)
    return lines


def head():
    return subprocess.run(["git", "-C", REPO, "rev-parse", "--short", REF], capture_output=True, text=True).stdout.strip()


if __name__ == "__main__":
    for title, p, d in ROOTS:
        print("==", title)
        print("\n".join(tree(p, d)))

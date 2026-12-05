"""Reads src/Database.sql (the single schema source) and lists tables, keys, constraints and indexes.

Used by Report 4 §2.2 and §2.3 so that the logical and physical model are generated from the schema, not typed.
"""
import os
import re

from v2lib import REPO

SQL = os.path.join(REPO, "src", "Database.sql")


def _split_top(body):
    parts, depth, cur = [], 0, ""
    for ch in body:
        if ch == "(":
            depth += 1
        elif ch == ")":
            depth -= 1
        if ch == "," and depth == 0:
            parts.append(cur.strip())
            cur = ""
        else:
            cur += ch
    if cur.strip():
        parts.append(cur.strip())
    return parts


def _balanced(text, open_pos):
    """Text between the parenthesis at open_pos and its matching closing parenthesis."""
    depth = 0
    for i in range(open_pos, len(text)):
        if text[i] == "(":
            depth += 1
        elif text[i] == ")":
            depth -= 1
            if depth == 0:
                return text[open_pos + 1:i]
    raise ValueError("unbalanced")


def parse():
    with open(SQL, encoding="utf-8") as f:
        text = f.read()
    text = re.sub(r"--[^\n]*", "", text)
    tables = {}
    order = []
    for m in re.finditer(r"CREATE TABLE\s+(?:IF NOT EXISTS\s+)?(\w+)\s*\(", text, re.I):
        name = m.group(1)
        body = _balanced(text, m.end() - 1)
        t = {"name": name, "columns": [], "pk": [], "fk": [], "unique": [], "checks": 0, "indexes": []}
        for part in _split_top(body):
            p = re.sub(r"\s+", " ", part).strip()
            up = p.upper()
            if up.startswith("CONSTRAINT") or up.startswith("PRIMARY KEY") or up.startswith("FOREIGN KEY") or up.startswith("UNIQUE") or up.startswith("CHECK"):
                pk = re.search(r"PRIMARY KEY\s*\(([^)]*)\)", p, re.I)
                if pk:
                    t["pk"] = [c.strip() for c in pk.group(1).split(",")]
                for fk in re.finditer(r"FOREIGN KEY\s*\(([^)]*)\)\s*REFERENCES\s+(\w+)", p, re.I):
                    t["fk"].append((fk.group(1).replace(" ", ""), fk.group(2)))
                un = re.search(r"\bUNIQUE\s*\(([^)]*)\)", p, re.I)
                if un:
                    t["unique"].append(un.group(1).replace(" ", ""))
                if re.search(r"\bCHECK\b", p, re.I):
                    t["checks"] += 1
                continue
            col = p.split(" ")[0]
            t["columns"].append(col)
            if re.search(r"\bPRIMARY KEY\b", p, re.I):
                t["pk"].append(col)
            ref = re.search(r"\bREFERENCES\s+(\w+)", p, re.I)
            if ref:
                t["fk"].append((col, ref.group(1)))
            if re.search(r"\bUNIQUE\b", p, re.I):
                t["unique"].append(col)
            if re.search(r"\bCHECK\b", p, re.I):
                t["checks"] += 1
        tables[name.lower()] = t
        order.append(name)
    for m in re.finditer(r"CREATE\s+(UNIQUE\s+)?INDEX\s+(?:IF NOT EXISTS\s+)?(\w+)\s+ON\s+(\w+)\s*(?:USING\s+\w+\s*)?\(", text, re.I):
        uniq, iname, tname = m.group(1), m.group(2), m.group(3)
        cols = _balanced(text, m.end() - 1)
        rest = text[m.end() + len(cols) + 1:].split(";", 1)[0]
        where = rest.strip() if rest.strip().upper().startswith("WHERE") else ""
        tt = tables.get(tname.lower())
        if tt is not None:
            tt["indexes"].append((iname, bool(uniq), re.sub(r"\s+", " ", cols).strip(), (where or "").strip()))
    return [tables[n.lower()] for n in order]


def summary():
    ts = parse()
    return {"tables": len(ts), "fks": sum(len(t["fk"]) for t in ts), "indexes": sum(len(t["indexes"]) for t in ts),
            "checks": sum(t["checks"] for t in ts), "uniques": sum(len(t["unique"]) for t in ts)}


if __name__ == "__main__":
    for t in parse():
        print(t["name"], "PK", t["pk"], "FK", t["fk"], "U", t["unique"], "CHK", t["checks"], "IX", t["indexes"])
    print(summary())

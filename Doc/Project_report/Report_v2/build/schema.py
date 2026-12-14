"""Reads src/Database.sql (the single schema source) and lists tables, keys, constraints and indexes.

Used by Report 4 §2.2 and §2.3 so that the logical and physical model are generated from the schema, not typed.
"""
import os
import re

from v2lib import REPO

SQL = os.environ.get("PKV_SCHEMA_SQL") or os.path.join(REPO, "src", "Database.sql")  # PKV_SCHEMA_SQL: schema of another commit (release)


def _split_top(body):
    """Split a column list on the commas at depth 0 that are outside quoted text (JSON defaults contain commas)."""
    parts, depth, cur, quote = [], 0, "", None
    for ch in body:
        if quote:
            if ch == quote:
                quote = None
        elif ch in "'\"":
            quote = ch
        elif ch == "(":
            depth += 1
        elif ch == ")":
            depth -= 1
        if ch == "," and depth == 0 and not quote:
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
    for m in re.finditer(r"CREATE TABLE\s+(?:IF NOT EXISTS\s+)?(?:public\.)?(\w+)\s*\(", text, re.I):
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
            ref = re.search(r"\bREFERENCES\s+(?:public\.)?(\w+)", p, re.I)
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


def _split_quoted(body):
    parts, depth, cur, quoted = [], 0, "", False
    for ch in body:
        if ch == "'":
            quoted = not quoted
        if not quoted and ch == "(":
            depth += 1
        elif not quoted and ch == ")":
            depth -= 1
        if ch == "," and depth == 0 and not quoted:
            parts.append(cur.strip())
            cur = ""
        else:
            cur += ch
    if cur.strip():
        parts.append(cur.strip())
    return parts


def detail():
    """Columns with their types, keys and nullability for the ERD drawings (Report 4 §2.2)."""
    with open(SQL, encoding="utf-8") as f:
        text = re.sub(r"--[^\n]*", "", f.read())
    out = {}
    for m in re.finditer(r"CREATE TABLE\s+(?:IF NOT EXISTS\s+)?(?:public\.)?(\w+)\s*\(", text, re.I):
        name = m.group(1)
        body = _balanced(text, m.end() - 1)
        cols, pk, fks, uks = [], [], [], []
        for part in _split_quoted(body):
            p = re.sub(r"\s+", " ", part).strip()
            up = p.upper()
            if up.startswith(("CONSTRAINT", "PRIMARY KEY", "FOREIGN KEY", "UNIQUE", "CHECK")):
                k = re.search(r"PRIMARY KEY\s*\(([^)]*)\)", p, re.I)
                if k:
                    pk = [c.strip() for c in k.group(1).split(",")]
                for fk in re.finditer(r"FOREIGN KEY\s*\(([^)]*)\)\s*REFERENCES\s+(\w+)", p, re.I):
                    fks.append(([c.strip() for c in fk.group(1).split(",")], fk.group(2)))
                u = re.search(r"\bUNIQUE\s*\(([^)]*)\)", p, re.I)
                if u:
                    uks.append([c.strip() for c in u.group(1).split(",")])
                continue
            mt = re.match(r"(\w+)\s+(DOUBLE PRECISION|\w+)(\s*\([^)]*\))?", p)
            if not mt:
                raise ValueError(name + ": " + p)
            col, typ = mt.group(1), (mt.group(2) + (mt.group(3) or "").replace(" ", "")).lower()
            cols.append({"name": col, "type": typ, "notnull": bool(re.search(r"NOT NULL|PRIMARY KEY", p, re.I))})
            if re.search(r"\bPRIMARY KEY\b", p, re.I):
                pk.append(col)
            ref = re.search(r"\bREFERENCES\s+(?:public\.)?(\w+)", p, re.I)
            if ref:
                fks.append(([col], ref.group(1)))
            if re.search(r"\bUNIQUE\b", p, re.I):
                uks.append([col])
        fkcols = {c for cs, _ in fks for c in cs}
        ukcols = {c for cs in uks for c in cs}
        for c in cols:
            c["pk"] = c["name"] in pk
            c["fk"] = c["name"] in fkcols
            c["uk"] = c["name"] in ukcols
        out[name.lower()] = {"name": name, "columns": cols, "pk": pk, "fks": fks, "uks": uks}
    return out

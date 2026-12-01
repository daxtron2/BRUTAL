#!/usr/bin/env python3
"""Generate a public type index for a BRUTAL library.

Usage:
  python docs/tools/gen_type_index.py Brutal.Gli --output docs/api/gli.index.md

The index lists every public type declaration found in the library source,
including nested types and generated bindings. Partial declarations are merged
by namespace, kind, and qualified name. Skipped or undocumented entries are
recorded in the API page, not in this index.
"""
from __future__ import annotations

import argparse
import os
import re
import sys
from collections import OrderedDict

TYPE_KEYWORDS = {"class", "struct", "interface", "enum", "record", "delegate"}
SKIP_BEFORE_TYPE = {":", "new", "where", "is", "as", "typeof", "sizeof"}


def strip_code(src: str) -> str:
    """Replace comments and literals with spaces, preserving newlines."""
    out = []
    i = 0
    n = len(src)
    state = "code"
    while i < n:
        c = src[i]
        if state == "code":
            if c == "/" and i + 1 < n and src[i + 1] == "/":
                state = "line"
                out.append("  ")
                i += 2
                continue
            if c == "/" and i + 1 < n and src[i + 1] == "*":
                state = "block"
                out.append("  ")
                i += 2
                continue
            if src.startswith('"""', i):
                state = "triple"
                out.append("   ")
                i += 3
                continue
            if c == '"':
                state = "string"
                out.append(" ")
                i += 1
                continue
            if c == "'":
                state = "char"
                out.append(" ")
                i += 1
                continue
            out.append(c)
            i += 1
        elif state == "line":
            if c == "\n":
                out.append("\n")
                state = "code"
            else:
                out.append(" ")
            i += 1
        elif state == "block":
            if c == "*" and i + 1 < n and src[i + 1] == "/":
                out.append("  ")
                state = "code"
                i += 2
            else:
                out.append("\n" if c == "\n" else " ")
                i += 1
        elif state == "triple":
            if src.startswith('"""', i):
                out.append("   ")
                state = "code"
                i += 3
            else:
                out.append("\n" if c == "\n" else " ")
                i += 1
        elif state in ("string", "char"):
            quote = '"' if state == "string" else "'"
            if c == "\\":
                out.append("  ")
                i += 2
            elif c == quote:
                out.append(" ")
                state = "code"
                i += 1
            else:
                out.append("\n" if c == "\n" else " ")
                i += 1
    return "".join(out)


TOKEN_RE = re.compile(r"@?[A-Za-z_][A-Za-z0-9_]*|[0-9]+|[^\s]")


def tokenize(text: str):
    tokens = []
    line = 1
    last = 0
    for m in TOKEN_RE.finditer(text):
        line += text.count("\n", last, m.start())
        tokens.append((m.group(0), line))
        last = m.start()
    return tokens


def parse_int_value(text: str):
    cleaned = text.strip().rstrip("uUlL")
    try:
        return int(cleaned, 0)
    except ValueError:
        return None


def parse_enum_segment(segment):
    while segment and segment[0] == "[":
        depth = 0
        end = None
        for idx, token in enumerate(segment):
            if token == "[":
                depth += 1
            elif token == "]":
                depth -= 1
                if depth == 0:
                    end = idx
                    break
        if end is None:
            return None, None
        segment = segment[end + 1 :]
    name = None
    rest = []
    for idx, token in enumerate(segment):
        if re.match(r"@?[A-Za-z_][A-Za-z0-9_]*$", token):
            name = token.lstrip("@")
            rest = segment[idx + 1 :]
            break
    if name is None:
        return None, None
    if rest and rest[0] == "=":
        return name, "".join(rest[1:])
    return name, None


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("library")
    ap.add_argument("--output")
    ap.add_argument("--enums-output")
    ap.add_argument("--command")
    args = ap.parse_args()

    root = args.library.rstrip("/\\")
    if not os.path.isdir(root):
        print(f"not a directory: {root}", file=sys.stderr)
        return 2

    found = OrderedDict()
    found_enums = []
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames.sort()
        for filename in sorted(filenames):
            if not filename.endswith(".cs"):
                continue
            path = os.path.join(dirpath, filename).replace("\\", "/")
            rel = os.path.relpath(path, os.getcwd()).replace("\\", "/")
            with open(path, encoding="utf-8", errors="ignore") as fh:
                text = strip_code(fh.read())
            tokens = tokenize(text)
            stack = []  # (kind, name)
            pending = None
            file_ns = ""
            last_boundary = 0
            i = 0
            while i < len(tokens):
                value, line = tokens[i]

                if value == "namespace":
                    j = i + 1
                    parts = []
                    while j < len(tokens) and tokens[j][0] not in ("{", ";"):
                        if tokens[j][0] != ".":
                            parts.append(tokens[j][0])
                        j += 1
                    ns = ".".join(parts)
                    if j < len(tokens) and tokens[j][0] == ";":
                        file_ns = ns
                        last_boundary = j + 1
                        i = j + 1
                        continue
                    if j < len(tokens) and tokens[j][0] == "{":
                        pending = ("namespace", ns)
                    i = j
                    continue

                if value in TYPE_KEYWORDS:
                    if value == "delegate" and i + 1 < len(tokens) and tokens[i + 1][0] == "*":
                        i += 1
                        continue
                    prev = tokens[i - 1][0] if i > 0 else ""
                    is_declaration = prev not in SKIP_BEFORE_TYPE
                    ctx_kind = stack[-1][0] if stack else "namespace"
                    next_index = i + 1
                    if is_declaration and ctx_kind != "other":
                        public = any(t[0] == "public" for t in tokens[last_boundary:i])
                        if public:
                            kind = "record" if value == "record" else value
                            j = i + 1
                            if value == "record" and j < len(tokens) and tokens[j][0] in ("class", "struct"):
                                j += 1
                            name = None
                            arity = 0
                            if value == "delegate":
                                k = j
                                last_ident = None
                                while k < len(tokens) and tokens[k][0] != "(":
                                    if re.match(r"@?[A-Za-z_][A-Za-z0-9_]*$", tokens[k][0]):
                                        last_ident = tokens[k][0]
                                    k += 1
                                name = last_ident
                                j = k
                            else:
                                if j < len(tokens) and re.match(r"@?[A-Za-z_][A-Za-z0-9_]*$", tokens[j][0]):
                                    name = tokens[j][0]
                                    j += 1
                                    if j < len(tokens) and tokens[j][0] == "<":
                                        arity = 1
                                        depth = 0
                                        while j < len(tokens):
                                            if tokens[j][0] == "<":
                                                depth += 1
                                            elif tokens[j][0] == ">":
                                                depth -= 1
                                                if depth == 0:
                                                    break
                                            elif tokens[j][0] == "," and depth == 1:
                                                arity += 1
                                            j += 1
                            if name:
                                name = name.lstrip("@")
                                parent = None
                                ns = file_ns
                                for kind_name, scope_name in stack:
                                    if kind_name == "type" and scope_name:
                                        parent = scope_name if parent is None else parent + "." + scope_name
                                    elif kind_name == "namespace" and scope_name:
                                        ns = scope_name
                                qualified = name + (f"<{arity}>" if arity else "")
                                if parent:
                                    qualified = parent + "." + qualified
                                key = (ns, qualified, kind)
                                entry = found.setdefault(key, {"files": []})
                                if rel not in entry["files"]:
                                    entry["files"].append(rel)
                                if value != "delegate" and kind != "enum":
                                    pending = ("type", name + (f"<{arity}>" if arity else ""))
                                if kind == "enum":
                                    body_i = j
                                    while body_i < len(tokens) and tokens[body_i][0] not in ("{", ";"):
                                        body_i += 1
                                    if body_i < len(tokens) and tokens[body_i][0] == "{":
                                        depth = 0
                                        bracket_depth = 0
                                        k = body_i
                                        segment = []
                                        next_value = 0
                                        member_numbers = {}
                                        while k < len(tokens):
                                            tok = tokens[k][0]
                                            if tok == "[":
                                                bracket_depth += 1
                                                segment.append(tok)
                                            elif tok == "]":
                                                bracket_depth -= 1
                                                segment.append(tok)
                                            elif tok == "{":
                                                depth += 1
                                                if depth > 1:
                                                    segment.append(tok)
                                            elif tok == "}":
                                                depth -= 1
                                                if depth == 0:
                                                    break
                                                segment.append(tok)
                                            elif tok == "," and depth == 1 and bracket_depth == 0:
                                                member, raw_value = parse_enum_segment(segment)
                                                if member:
                                                    if raw_value is None:
                                                        value_text = "" if next_value is None else str(next_value)
                                                        if next_value is not None:
                                                            member_numbers[member] = next_value
                                                            next_value += 1
                                                    else:
                                                        value_text = raw_value
                                                        parsed = parse_int_value(raw_value)
                                                        if parsed is None:
                                                            parsed = member_numbers.get(raw_value)
                                                        if parsed is not None:
                                                            member_numbers[member] = parsed
                                                            next_value = parsed + 1
                                                        else:
                                                            next_value = None
                                                    found_enums.append((ns, qualified, member, value_text, rel))
                                                segment = []
                                            else:
                                                segment.append(tok)
                                            k += 1
                                        member, raw_value = parse_enum_segment(segment)
                                        if member:
                                            if raw_value is None:
                                                value_text = "" if next_value is None else str(next_value)
                                            else:
                                                value_text = raw_value
                                            found_enums.append((ns, qualified, member, value_text, rel))
                                        next_index = k + 1
                                next_index = j if kind != "enum" or next_index == j else next_index
                            else:
                                if value != "delegate":
                                    pending = ("other", None)
                        else:
                            if value != "delegate":
                                pending = ("other", None)
                    i = next_index
                    continue

                if value == "{":
                    if pending is not None:
                        stack.append(pending)
                        pending = None
                    else:
                        stack.append(("other", None))
                    last_boundary = i + 1
                elif value == "}":
                    if stack:
                        stack.pop()
                    last_boundary = i + 1
                elif value == ";":
                    last_boundary = i + 1
                i += 1

    lines = [
        f"# {root} public type index",
        "",
        f"Command: `{args.command or ('python ' + ' '.join(sys.argv))}`",
        "",
        f"Source: `{root}/`. Every public type declaration is listed, including nested and generated types. "
        "Partial declarations are merged by namespace, kind, and qualified name. "
        "Entries not documented individually are marked `skipped` with a reason in the API page, not here.",
        "",
        "| Type | Arity | Kind | Namespace | File |",
        "| --- | --- | --- | --- | --- |",
    ]
    for (ns, name, kind), entry in sorted(found.items(), key=lambda kv: (kv[0][0], kv[0][1].lower(), kv[0][2])):
        files = "<br>".join(f"`{f}`" for f in sorted(entry["files"]))
        match = re.match(r"^(.*)<(\d+)>$", name)
        if match:
            display_name, arity = match.group(1), match.group(2)
        else:
            display_name, arity = name, "0"
        lines.append(f"| `{display_name}` | {arity} | {kind} | `{ns}` | {files} |")
    output = "\n".join(lines) + "\n"
    if args.output:
        os.makedirs(os.path.dirname(args.output) or ".", exist_ok=True)
        with open(args.output, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(output)
        print(f"wrote {args.output} ({len(found)} types)")
    else:
        print(output, end="")

    if args.enums_output:
        enum_lines = [
            f"# {root} public enum members",
            "",
            f"Command: `{args.command or ('python ' + ' '.join(sys.argv))}`",
            "",
            f"Source: `{root}/`. Every member of every public enum is listed with its value. "
            "A value shown as an expression is the initializer copied from source. "
            "A value shown as a number is either an explicit literal or the implicit ordinal.",
            "",
            "| Enum | Member | Value | File |",
            "| --- | --- | --- | --- |",
        ]
        if found_enums:
            for ns, enum_name, member, value, rel in sorted(
                found_enums, key=lambda row: (row[0], row[1].lower(), row[2].lower())
            ):
                safe_value = value.replace("|", "\\|")
                enum_lines.append(f"| `{enum_name}` | `{member}` | `{safe_value}` | `{rel}` |")
        else:
            enum_lines.append("| None | | | |")
        enum_output = "\n".join(enum_lines) + "\n"
        os.makedirs(os.path.dirname(args.enums_output) or ".", exist_ok=True)
        with open(args.enums_output, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(enum_output)
        print(f"wrote {args.enums_output} ({len(found_enums)} enum members)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

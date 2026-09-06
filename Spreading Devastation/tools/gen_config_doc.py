"""Build CONFIG.md from the XML doc comments in SpreadingDevastationConfig.cs.

Run from the "Spreading Devastation" folder:  python tools/gen_config_doc.py

Every public property becomes one table row; its description is the
/// <summary> block directly above it. Lines like "// === Rift Ward Settings ==="
become section headers. The source comments stay the only place documentation
is written.
"""
import re, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "SpreadingDevastationConfig.cs")
OUT = os.path.join(ROOT, "CONFIG.md")

PROP = re.compile(r'^\s*public\s+([\w<>\[\], ]+?)\s+(\w+)\s*\{\s*get;\s*set;\s*\}\s*(?:=\s*(.+?);)?\s*(?://\s*(.*))?$')
SECTION = re.compile(r'^\s*//\s*===\s*(.*?)\s*===\s*$')

rows = []
summary = []
in_class = False
for line in open(SRC, encoding="utf-8"):
    s = line.rstrip("\n")
    if "public class SpreadingDevastationConfig" in s:
        in_class = True
        continue
    if not in_class:
        continue
    st = s.strip()
    sec = SECTION.match(s)
    if sec:
        rows.append(("__header__", sec.group(1), "", ""))
        summary = []
        continue
    if st.startswith("///"):
        txt = st[3:].strip()
        txt = re.sub(r"</?summary>", "", txt).strip()
        if txt:
            summary.append(txt)
        continue
    m = PROP.match(s)
    if m:
        typ, name, default, trail = m.groups()
        desc = " ".join(summary).strip()
        if trail:
            desc = (desc + " " + trail.strip()).strip()
        default = (default or "").strip()
        if default.startswith("new ") or default.startswith("Default"):
            default = "see source"
        rows.append((name, typ.strip(), default, desc))
        summary = []
        continue
    if st == "" or st.startswith("private") or st.startswith("public static") or st.startswith("public void"):
        summary = []

out = []
out.append("# Spreading Devastation config reference")
out.append("")
out.append("File: `VintagestoryData/ModConfig/SpreadingDevastationConfig.json`. Written with defaults the first time the mod runs. Edit it with the server stopped, or use the `/devastate` commands where one exists.")
out.append("")
out.append("Generated from the source comments by `tools/gen_config_doc.py`; do not edit by hand.")
out.append("")
out.append("| Setting | Type | Default | What it does |")
out.append("|---|---|---|---|")
for name, typ, default, desc in rows:
    if name == "__header__":
        out.append(f"| **{typ}** | | | |")
        continue
    desc = desc.replace("|", "\\|")
    default = default.replace("|", "\\|")
    out.append(f"| `{name}` | {typ} | `{default}` | {desc} |")
out.append("")
open(OUT, "w", encoding="utf-8", newline="\n").write("\n".join(out))
print(f"wrote {OUT}: {sum(1 for r in rows if r[0] != '__header__')} settings")

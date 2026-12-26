"""Adds one line at the end of Up() or Down() of a migration: edit.py <migration name> <Up|Down> <line of C#>."""
import glob
import re
import sys

name, method, line = sys.argv[1:4]
path = glob.glob(f"Migrations/*_{name}.cs")[0]
with open(path, encoding="utf-8-sig", newline="") as file:
    text = file.read()
end_of_line = "\r\n" if "\r\n" in text else "\n"
text = text.replace("\r\n", "\n")
pattern = re.compile(r"(protected override void " + method + r"\(MigrationBuilder migrationBuilder\)\n    \{\n)(.*?)(\n    \}\n)", re.S)
text, count = pattern.subn(lambda m: m[1] + (m[2].rstrip() + "\n\n" if m[2].strip() else "") + "        " + line + m[3], text)
with open(path, "w", encoding="utf-8", newline="") as file:
    file.write(text.replace("\n", end_of_line))
print(f"edited {method}() of {name}: {count} place")

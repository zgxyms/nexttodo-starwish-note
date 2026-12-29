"""Validate the actual Windows note_put JSON against the manifest shipped in the ZIP.

Only the JSON Schema keywords present in this manifest are implemented; fail closed
if an unsupported keyword appears. No NextTodo account or installed plugin is used.
"""
from pathlib import Path
import json, zipfile, sys, copy, math

root = Path(__file__).resolve().parents[1]

def validate(value, schema, path="$"):
    allowed = {"type", "properties", "required", "additionalProperties", "items",
               "enum", "maxLength", "maxItems", "minimum", "maximum"}
    assert set(schema) <= allowed, f"{path}: unsupported schema keywords: {set(schema)-allowed}"
    types = {"object": lambda x: isinstance(x, dict),
             "array": lambda x: isinstance(x, list),
             "string": lambda x: isinstance(x, str),
             "boolean": lambda x: type(x) is bool,
             "integer": lambda x: type(x) is int or (type(x) is float and math.isfinite(x) and x.is_integer()),
             "number": lambda x: type(x) in (int, float) and math.isfinite(x)}
    if "type" in schema:
        assert types[schema["type"]](value), f"{path}: wrong type ({schema['type']})"
    if "enum" in schema:
        assert value in schema["enum"], f"{path}: not in enum"
    if isinstance(value, dict):
        properties = schema.get("properties", {})
        assert all(k in value for k in schema.get("required", [])), f"{path}: missing required property"
        for key, item in value.items():
            if key in properties:
                validate(item, properties[key], f"{path}.{key}")
            elif schema.get("additionalProperties") is False:
                raise AssertionError(f"{path}.{key}: additional property rejected")
            elif isinstance(schema.get("additionalProperties"), dict):
                validate(item, schema["additionalProperties"], f"{path}.{key}")
    elif isinstance(value, str):
        assert len(value) <= schema.get("maxLength", len(value)), f"{path}: too long"
    elif isinstance(value, list):
        assert len(value) <= schema.get("maxItems", len(value)), f"{path}: too many items"
        if "items" in schema:
            for index, item in enumerate(value):
                validate(item, schema["items"], f"{path}[{index}]")
    elif type(value) in (int, float):
        if "minimum" in schema:
            assert value >= schema["minimum"], f"{path}: too small"
        if "maximum" in schema:
            assert value <= schema["maximum"], f"{path}: too large"

def rejected(value, schema):
    try:
        validate(value, schema)
    except AssertionError:
        return
    raise AssertionError("Invalid request was accepted")

with zipfile.ZipFile(root / "dist" / "plugin.zip") as package:
    m = json.loads(package.read("plugin.json"))
    schema = next(a["params"] for a in m["agent"]["actions"] if a["id"] == "note_put")
payload = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
# Exactly the C# request object used by CliClient.Put.
validate(payload, schema)
n = payload["note"]
assert n["v"] == 5 and n["trashed"] and n["tag_id"] and n["created_at"] > 0 and n["archived"] and n["pinned"] and n["blocks"][0]["pinned"]
assert isinstance(n["sort_order"], int) and abs(n["sort_order"]) <= 9007199254740991
# Reproduce the old schema rejection, then verify the precise fix.
old_m = json.loads((root / "tests" / "fixtures" / "v0.2.1-plugin.json").read_text(encoding="utf-8"))
old_schema = next(a["params"] for a in old_m["agent"]["actions"] if a["id"] == "note_put")
rejected(payload, old_schema)
legacy = copy.deepcopy(payload)
legacy["note"]["v"] = 4
for prop in ("created_at", "trashed", "trashed_at", "tag_id"):
    legacy["note"].pop(prop)
validate(legacy, schema)
validate(legacy, old_schema)
for key, invalid in (("archived", "true"), ("pinned", 1), ("sort_order", "first"), ("height", 180), ("trashed", 1), ("tag_id", 3), ("created_at", "today")):
    bad = copy.deepcopy(payload)
    bad["note"][key] = invalid
    rejected(bad, schema)
print("PASS: actual C# V5 CLI request matches shipped note_put schema; confirmed 0.2.1 rejects it, current version accepts; legacy payloads accepted, incorrect/local-only fields rejected.")

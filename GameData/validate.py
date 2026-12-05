"""Structural catalog validator; run python3 GameData/validate.py from root. No dependencies."""
import json
from pathlib import Path
p = Path(__file__).resolve().parent
tables = {f.stem: json.loads(f.read_text(encoding="utf-8"))["records"] for f in p.glob("*.json")}
ids = {}
for name, rows in tables.items():
    keys = [r["id"] for r in rows if "id" in r]
    assert len(keys) == len(set(keys)), f"duplicate IDs: {name}"
    ids[name] = set(keys)
def valid(table, key):
    assert key in ids[table], f"unknown {table}: {key}"
for d in tables["dragons"]:
    valid("families", d["family"])
    valid("elements", d["primary_element"])
    valid("skills", d["innate_skill"])
    valid("art_assets", d["asset_id"])
    assert len(d["secondary_elements"]) <= 2
for g in tables["founder_genomes"]:
    valid("dragons", g["id"])
    assert g["potential_total"] <= g["potential_budget"]
for e in tables["evolutions"]:
    valid("dragons", e["dragon_id"])
    assert e["parent"] in ids["dragons"] | ids["evolutions"]
    valid("art_assets", e["asset_id"])
    for item in e.get("items", {}): valid("items", item)
for s in tables["skills"]:
    assert len(s["level_values"]) == len(s["cooldown_seconds"]) == 5
    valid("items", s["learn"]["scroll_id"])
    valid("art_assets", s["vfx"])
for b in tables["buildings"]:
    assert len(b["levels"]) == b["max_level"]
    valid("art_assets", b["asset_id"])
    for l in b["levels"]:
        for k, v in l["cost"].items():
            valid("resources", k)
            assert isinstance(v, int) and v >= 0
for s in tables["pve"]:
    assert len(s["enemy_team"]) <= 5
    for enemy in s["enemy_team"]:
        assert enemy["id"] in ids["enemies"] | ids["bosses"]
    if s["previous"]: valid("pve", s["previous"])
    for item in s["first_reward"].get("items", {}): valid("items", item)
for n in tables["research"]:
    for pre in n["prerequisites"]: valid("research", pre["id"])
for r in tables["recipes"]:
    assert r["output"]["id"] in ids["items"] | ids["equipment"]
    for item in r["inputs"]: valid("items", item)
for pair in tables["breeding_pairs"]:
    for species in pair["parent_species"]: valid("dragons", species)
    for species in pair["offspring_species"]: valid("dragons", species["id"])
    assert sum(s["weight"] for s in pair["offspring_species"]) == 100
    assert pair["success_pct"] == 100 and pair["eggs"] == 1
for q in tables["quests"]:
    for item in q.get("reward", {}).get("items", {}): valid("items", item)
    if "egg_species" in q.get("reward", {}): valid("dragons", q["reward"]["egg_species"])
print(f"PASS: {len(tables)} catalogs, {sum(len(r) for r in tables.values())} records (structure only)")

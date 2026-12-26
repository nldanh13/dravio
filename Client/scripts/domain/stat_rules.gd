class_name StatRules
extends RefCounted
## Nguồn của chỉ số chiến đấu (S32 §2.2) và chỉ số sau khi đổi trang bị (S35 §3). Số gốc do máy chủ tính.

const SPLIT: Array[String] = ["hp", "atk", "def"]


static func total(stats: DragonState.Stats, stat: String) -> int:
	return stats.hp if stat == "hp" else stats.atk if stat == "atk" else stats.def


## Phần cộng theo phần trăm: kỹ năng bị động, chỉ số phụ, ngọc và nghiên cứu.
static func bonus(stats: DragonState.Stats, stat: String) -> int:
	return total(stats, stat) - stats.body.get(stat, 0) - stats.gear.get(stat, 0)


## Chỉ số nếu rồng mặc [param item] thay món cùng ô. -1 nếu không tính được từ những gì đã biết.
static func after(state: IslandState, dragon: DragonState, item: GearState) -> int:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	if dragon.stats == null or dragon.stats.body.is_empty() or def.percent or not SPLIT.has(def.stat):
		return -1
	var now: GearState = GearRules.worn(state, dragon.id, def.slot)
	# Chỉ số phụ và ngọc cộng theo phần trăm lên cả ba chỉ số nên không suy ra được từ một con số.
	if ForgeRules.make_of(state, item.id) != null or now != null and ForgeRules.make_of(state, now.id) != null:
		return -1
	var change: int = _flat(def, item.enhance)
	if now != null:
		var old: Catalog.Gear = Catalog.p1().gear(now.def_id)
		if old.stat != def.stat or old.percent:
			return -1
		change -= _flat(old, now.enhance)
	var base: int = dragon.stats.body[def.stat] + dragon.stats.gear[def.stat]
	return total(dragon.stats, def.stat) * (base + change) / base if base > 0 else -1


## Chỉ số sau khi tiến hóa theo [param node]: hình mới là phần thân rồng nên cộng trước trang bị, và các bậc cộng dồn
## trên thân gốc (D08-Detail §4.1). -1 nếu chưa tính được.
static func evolved(dragon: DragonState, node: Catalog.Evolution, stat: String) -> int:
	if dragon.stats == null or dragon.stats.body.is_empty() or not node.gains.has(stat) or dragon.form != node.from and not EvolutionRules.is_switch(dragon, node):
		return -1
	var body: int = dragon.stats.body[stat]
	var base: int = body + dragon.stats.gear[stat]
	var had: int = EvolutionRules.gained(dragon.form, stat)
	# Máy chủ cộng từ thân gốc; ở đây chỉ biết thân đã cộng các bậc trước.
	var plain: int = body if had == 0 else roundi(body * 100.0 / (100 + had))
	return total(dragon.stats, stat) * (base - body + plain + plain * EvolutionRules.gained(node.id, stat) / 100) / base if base > 0 else -1


## Đúng tuyệt đối khi không có phần cộng theo phần trăm nào, kể cả của hình đang có; nếu có thì lệch nhiều nhất vài điểm vì làm tròn.
static func is_exact(dragon: DragonState, stat: String) -> bool:
	return dragon.form.is_empty() and bonus(dragon.stats, stat) == 0


## Máy chủ làm tròn từng món trước khi cộng.
static func _flat(def: Catalog.Gear, enhance: int) -> int:
	return floori(GearRules.value(def, enhance) + 0.5)

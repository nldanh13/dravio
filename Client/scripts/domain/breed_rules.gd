class_name BreedRules
extends RefCounted
## Điều kiện, giá, thời gian và dự báo của một cặp lai, tính từ dữ liệu công khai. Máy chủ quyết định cuối cùng.

const CONFIRM: String = "UI_breed_confirm"
const SIZES: Array[String] = ["small", "medium", "large"]


## Khóa chữ của lý do đầu tiên rồng chưa lai được, chưa xét bạn đôi; rỗng nếu được.
static func reason(dragon: DragonState, now: int) -> String:
	var rules: Dictionary = _rules()
	if dragon.age != DragonState.Age.ADULT:
		return "ui.breed.reason.age"
	if dragon.evolving or (dragon.task != null and dragon.task.end_at > now):
		return "ui.breed.reason.busy"
	if dragon.breed_ready_at > now:
		return "ui.breed.reason.rest"
	if dragon.satiety < int(rules["satiety"]):
		return "ui.breed.reason.hungry"
	if dragon.energy < int(rules["energy"]):
		return "ui.breed.reason.tired"
	if dragon.health < int(rules["health"]):
		return "ui.breed.reason.health"
	return ""


## Bố mẹ và con, hoặc chung tổ tiên trong hai đời.
static func kin(state: IslandState, a: DragonState, b: DragonState) -> bool:
	var of_a: Dictionary[String, bool] = _ancestors(state, a)
	var of_b: Dictionary[String, bool] = _ancestors(state, b)
	if of_a.has(b.id) or of_b.has(a.id):
		return true
	for id: String in of_a:
		if of_b.has(id):
			return true
	return false


static func compatible(a: DragonState, b: DragonState) -> bool:
	var first: Catalog.Species = Catalog.p1().species(a.species_id)
	var second: Catalog.Species = Catalog.p1().species(b.species_id)
	if first == null or second == null:
		return false
	var family: Catalog.Family = Catalog.p1().family(first.family)
	return family != null and family.compatible.has(second.family) and not Catalog.p1().offspring(first.id, second.id).is_empty()


## Khóa chữ giải thích vì sao cặp chưa lai được, rỗng nếu được.
static func pair_block(state: IslandState, a: DragonState, b: DragonState, now: int) -> String:
	if HatchRules.egg_used(state) >= HatchRules.egg_cap(state):
		return "ui.breed.egg_full"
	if a == null or b == null:
		return "ui.breed.need_pair"
	if a.id == b.id or not compatible(a, b):
		return "error.PAIR_INVALID"
	for dragon: DragonState in [a, b] as Array[DragonState]:
		var own: String = reason(dragon, now)
		if not own.is_empty():
			return "error.BUSY" if own == "ui.breed.reason.rest" else own
	if kin(state, a, b):
		return "error.KINSHIP_BLOCKED"
	var price: Dictionary[String, int] = cost(a, b, state.account.hq_level)
	for id: String in price:
		if state.balance(id) < price[id]:
			return "error.INSUFFICIENT"
	return ""


static func cost(a: DragonState, b: DragonState, hq: int) -> Dictionary[String, int]:
	var rules: Dictionary = _rules()
	var eras: Array = Catalog.p1().rules["era"]
	var era: int = int(eras[clampi(hq, 1, eras.size()) - 1])
	var factor: float = _at(rules["cost_rarity"], _average_rarity(a, b)) * _at(rules["cost_era"], era - 1)
	return {"food": roundi(float(rules["food"]) * factor), "gold": roundi(float(rules["gold"]) * factor)}


static func seconds(a: DragonState, b: DragonState) -> int:
	var rules: Dictionary = _rules()
	var bigger: String = SIZES[maxi(SIZES.find(_size(a)), SIZES.find(_size(b)))]
	var sizes: Dictionary = rules["time_size"]
	var value: float = float(rules["seconds"]) * _at(rules["time_rarity"], _average_rarity(a, b)) * float(sizes[bigger])
	return clampi(roundi(value), int(rules["seconds"]), int(rules["seconds_max"]))


## Thời gian nghỉ của một bố hoặc mẹ sau khi lai xong.
static func rest(dragon: DragonState) -> int:
	var rules: Dictionary = _rules()
	var sizes: Dictionary = rules["rest_size"]
	var value: float = float(rules["rest"]) * float(sizes[_size(dragon)]) * (1.0 + float(rules["rest_rarity"]) * Rarity.index(dragon.rarity))
	return mini(int(rules["rest_max"]), roundi(value))


## Độ hiếm của con → phần vạn, chỉ gồm bậc có thể ra.
static func rarity_odds(a: DragonState, b: DragonState) -> Dictionary[String, int]:
	var rules: Dictionary = _rules()
	var tier: int = (Rarity.index(a.rarity) + Rarity.index(b.rarity)) / 2
	var out: Dictionary[String, int] = {}
	for weight: Array in rules["rarity_weights"]:
		var id: String = Rarity.at(clampi(tier + int(weight[0]), 0, int(rules["rarity_cap"])))
		out[id] = out.get(id, 0) + int(weight[1])
	return out


static func element_odds(a: DragonState, b: DragonState) -> Dictionary[String, int]:
	var first: int = int(_rules()["primary_bp"])
	var out: Dictionary[String, int] = {a.element: first}
	out[b.element] = out.get(b.element, 0) + 10000 - first
	return out


## Mã xem trước gắn với đúng dữ liệu đang hiện; rồng đổi thì máy chủ trả PREVIEW_EXPIRED.
static func payload(state: IslandState, a: DragonState, b: DragonState) -> String:
	var preview: String = "pv_%d_%d" % [state.session_epoch, state.account.hq_level]
	for dragon: DragonState in [a, b] as Array[DragonState]:
		preview += "_%s_%s_%s_%s_%d" % [dragon.id, dragon.species_id, dragon.rarity, dragon.element, dragon.breed_ready_at]
	return "parent_a_id=%s&parent_b_id=%s&preview_id=%s" % [a.id, b.id, preview]


static func _ancestors(state: IslandState, dragon: DragonState) -> Dictionary[String, bool]:
	var out: Dictionary[String, bool] = {}
	for parent: String in dragon.parent_ids:
		if parent.is_empty():
			continue
		out[parent] = true
		for grandparent: String in Lineage.parents_of(state, parent):
			if not grandparent.is_empty():
				out[grandparent] = true
	return out


## Trung bình cộng hai bậc, nửa bậc thì làm tròn lên.
static func _average_rarity(a: DragonState, b: DragonState) -> int:
	return (Rarity.index(a.rarity) + Rarity.index(b.rarity) + 1) / 2


static func _size(dragon: DragonState) -> String:
	var species: Catalog.Species = Catalog.p1().species(dragon.species_id)
	return species.size if species != null else SIZES[0]


static func _at(values: Array, index: int) -> float:
	return float(values[index])


static func _rules() -> Dictionary:
	return Catalog.p1().rules["breed"]

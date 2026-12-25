class_name GearRules
extends RefCounted
## Mặc, tháo, bộ trang bị và cường hóa. Kết quả cường hóa do máy chủ tung, client chỉ hiện tỷ lệ.

const EQUIP: String = "UI_gear_view_equip"
const UNEQUIP: String = "UI_gear_view_unequip"
const PRESET: String = "UI_gear_view_preset_apply"
const ENHANCE: String = "UI_gear_view_enhance"
const SLOTS: Array[String] = ["attack", "defense", "support"]


static func slot_level(slot: int) -> int:
	return _number("slot_levels", slot)


static func max_enhance() -> int:
	return int(_rules()["max_enhance"])


static func presets() -> int:
	return int(_rules()["presets"])


static func stone_id() -> String:
	return str(_rules()["stone"])


static func gold_cost(target: int) -> int:
	return _number("gold", target - 1)


static func stone_cost(target: int) -> int:
	return _number("stones", target - 1)


## Số lần trượt tối đa trước khi chắc chắn thành công.
static func pity(target: int) -> int:
	return _number("pity", target - 1)


static func chance(target: int, fails: int) -> int:
	var base: int = _number("success", target - 1)
	var limit: int = pity(target)
	if base >= 100 or limit <= 0:
		return base
	return 100 if fails >= limit else base + (100 - base) * fails / limit


## Chỉ số ở cấp cường hóa, làm tròn xuống hai chữ số thập phân.
static func value(def: Catalog.Gear, enhance: int) -> float:
	var percent: int = 100
	for i: int in mini(enhance, def.steps.size()):
		percent += def.steps[i]
	return def.value * percent / 100.0


static func worn(state: IslandState, dragon_id: String, slot: String) -> GearState:
	for item: GearState in state.gear:
		var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
		if item.dragon_id == dragon_id and def != null and def.slot == slot:
			return item
	return null


## Phần bùa đang mặc giúp việc trên đảo, phần trăm × 100.
static func work_bonus(dragon: DragonState, stat: String, state: IslandState) -> int:
	var item: GearState = worn(state, dragon.id, "support")
	var extra: int = 100 * ForgeRules.total(state, dragon, stat)
	if item == null:
		return extra
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	return extra + (roundi(value(def, item.enhance) * 100) if def.stat == stat else 0)


## Chỉ số thêm hoặc bớt nếu đổi từ món đang mặc sang món này. Hai món cộng hai chỉ số khác nhau thì không so được: 0.
static func gain(state: IslandState, dragon_id: String, item: GearState) -> float:
	var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
	var now: GearState = worn(state, dragon_id, def.slot)
	if now == null:
		return value(def, item.enhance)
	var old: Catalog.Gear = Catalog.p1().gear(now.def_id)
	return value(def, item.enhance) - value(old, now.enhance) if old.stat == def.stat else 0.0


## Món thuộc một ô: đang mặc trước, rồi chỉ số giảm dần.
static func items_for(state: IslandState, dragon_id: String, slot: String) -> Array[GearState]:
	var out: Array[GearState] = []
	for item: GearState in state.gear:
		var def: Catalog.Gear = Catalog.p1().gear(item.def_id)
		if def != null and def.slot == slot:
			out.append(item)
	out.sort_custom(func(a: GearState, b: GearState) -> bool:
		if (a.dragon_id == dragon_id) != (b.dragon_id == dragon_id):
			return a.dragon_id == dragon_id
		var first: float = value(Catalog.p1().gear(a.def_id), a.enhance)
		var second: float = value(Catalog.p1().gear(b.def_id), b.enhance)
		return first > second if first != second else a.id < b.id)
	return out


## Câu giải thích vì sao rồng chưa mặc được, rỗng nếu được.
static func equip_block(dragon: DragonState, def: Catalog.Gear) -> String:
	var level: int = slot_level(SLOTS.find(def.slot))
	if dragon.level < level:
		return I18n.t("ui.gear.slot_locked", {"n": str(level)})
	if dragon.level < def.min_level:
		return I18n.t("ui.gear.need_level", {"n": str(def.min_level)})
	var species: Catalog.Species = Catalog.p1().species(dragon.species_id)
	if species == null or not def.families.has(species.family):
		return I18n.error_text("GEAR_INCOMPATIBLE")
	return I18n.error_text("DRAGON_BUSY") if is_fixed(dragon) else ""


## Rồng đang tiến hóa, đi xa hoặc giữ Lõi Đảo thì máy chủ không cho đổi đồ trên người nó.
static func is_fixed(dragon: DragonState) -> bool:
	return dragon != null and (dragon.evolving or FeedRules.reserved(dragon))


## Món mới nhất thuộc loại này chưa ai mặc, null nếu không có.
static func spare(state: IslandState, def_id: String) -> GearState:
	for i: int in range(state.gear.size() - 1, -1, -1):
		if state.gear[i].def_id == def_id and state.gear[i].dragon_id.is_empty():
			return state.gear[i]
	return null


## Rồng mặc được món này đứng trước, chưa có gì ở ô đó thì trước nữa.
static func wearers(state: IslandState, def: Catalog.Gear) -> Array[DragonState]:
	var out: Array[DragonState] = state.dragons.duplicate()
	var rank: Dictionary[String, int] = {}
	for i: int in out.size():
		var order: int = 2 if not equip_block(out[i], def).is_empty() else 1 if worn(state, out[i].id, def.slot) != null else 0
		rank[out[i].id] = order * out.size() + i
	out.sort_custom(func(a: DragonState, b: DragonState) -> bool: return rank[a.id] < rank[b.id])
	return out


static func equip_payload(dragon: DragonState, gear: GearState, def: Catalog.Gear) -> String:
	return "dragon_id=%s&gear_id=%s&slot=%s" % [dragon.id, gear.id, def.slot]


static func unequip_payload(dragon: DragonState, slot: String) -> String:
	return "dragon_id=%s&slot=%s" % [dragon.id, slot]


## Ô khóa, món đã mất hoặc đang ở rồng khác thì để trống.
static func preset_payload(state: IslandState, dragon: DragonState, index: int) -> String:
	var ids: PackedStringArray = []
	for slot: int in SLOTS.size():
		var item: GearState = state.gear_by_id(dragon.gear_presets[index][slot])
		var usable: bool = item != null and dragon.level >= slot_level(slot) and (item.dragon_id.is_empty() or item.dragon_id == dragon.id)
		ids.append(item.id if usable else "")
	return "dragon_id=%s&preset_index=%d&gear_ids=%s" % [dragon.id, index, ",".join(ids)]


static func enhance_payload(gear: GearState) -> String:
	return "gear_id=%s&target_level=%d&preview_id=local" % [gear.id, gear.enhance + 1]


static func _number(key: String, index: int) -> int:
	var values: Array = _rules()[key]
	return int(values[index])


static func _rules() -> Dictionary:
	return Catalog.p1().rules["gear"]

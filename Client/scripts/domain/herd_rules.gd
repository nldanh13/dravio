class_name HerdRules
extends RefCounted
## Tìm, lọc và xếp thứ tự đàn rồng (S30 §3–4). Chỉ là cách xem trên máy này.

const SORTS: Array[String] = ["level", "rarity", "newest", "care"]
const STATES: Array[String] = ["idle", "busy", "hungry", "tired", "evolving"]
const AGES: Array[String] = ["age.baby", "age.juvenile", "age.adult"]
## Chữ có dấu quy về chữ gốc để gõ "hoa" vẫn ra "Hỏa".
const FOLDS: Dictionary[String, String] = {
	"a": "àáảãạăằắẳẵặâầấẩẫậ", "d": "đ", "e": "èéẻẽẹêềếểễệ", "i": "ìíỉĩị",
	"o": "òóỏõọôồốổỗộơờớởỡợ", "u": "ùúủũụưừứửữự", "y": "ỳýỷỹỵ",
}

## Lựa chọn đang dùng. Trong một nhóm thì khớp một là đủ, giữa các nhóm thì phải khớp hết.
class Filter extends RefCounted:
	var sort: String = "level"
	var query: String = ""
	var elements: Array[String] = []
	var ages: Array[String] = []
	var states: Array[String] = []

	func count() -> int:
		return elements.size() + ages.size() + states.size() + (1 if not query.strip_edges().is_empty() else 0)

	func clear() -> void:
		query = ""
		elements.clear()
		ages.clear()
		states.clear()


static func view(dragons: Array[DragonState], filter: Filter) -> Array[DragonState]:
	var words: PackedStringArray = fold(filter.query).split(" ", false)
	var out: Array[DragonState] = dragons.filter(func(dragon: DragonState) -> bool: return _matches(dragon, filter, words))
	out.sort_custom(func(a: DragonState, b: DragonState) -> bool: return _before(a, b, filter.sort))
	return out


## Chuyện mới của đàn giữa hai bản đảo: rồng lớn lên, trứng lai về kho, tiến hóa tới giờ nhận.
static func news(before: IslandState, after: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for dragon: DragonState in after.dragons:
		var old: DragonState = before.dragon(dragon.id)
		if old != null and dragon.age > old.age:
			out.append(I18n.t("ui.growth.ready", {"name": dragon.display_name(I18n.locale), "age": I18n.t(dragon.age_key())}))
	for item: EvolutionRules.Running in after.evolution_ready:
		var dragon: DragonState = after.dragon(item.dragon)
		if dragon != null and not before.evolution_ready.any(func(old: EvolutionRules.Running) -> bool: return old.dragon == item.dragon):
			out.append(I18n.t("ui.evo.ready_for", {"name": dragon.display_name(I18n.locale)}))
	var laid: int = 0
	for job: JobState in before.jobs_of(JobState.Kind.BREED):
		laid += int(not after.jobs.any(func(other: JobState) -> bool: return other.id == job.id))
	if laid > 0 and after.eggs.size() > before.eggs.size():
		out.append(I18n.t("ui.breed.new_egg"))
	return out


## Con rồng vừa được thả về tự nhiên giữa hai bản đảo, null nếu không có. Vào Khu bảo tồn thì không phải là rời đi.
static func departed(before: IslandState, after: IslandState) -> DragonState:
	for dragon: DragonState in before.dragons + before.preserved:
		if after.any_dragon(dragon.id) == null:
			return dragon
	return null


static func is_hungry(dragon: DragonState) -> bool:
	return dragon.satiety < MoodRules.HUNGRY


static func is_tired(dragon: DragonState) -> bool:
	return dragon.energy < MoodRules.TIRED


## Khóa chữ của huy hiệu duy nhất trên thẻ, rỗng khi không có gì đáng báo. Rồng bảo tồn đã có nhãn riêng.
static func badge(dragon: DragonState) -> String:
	if is_hungry(dragon):
		return "ui.badge.hungry"
	if is_tired(dragon):
		return "ui.badge.tired"
	if dragon.evolving:
		return "ui.badge.evolving"
	if ExpeditionRules.is_away(dragon):
		return "ui.world.away"
	return "ui.dlist.state.busy" if dragon.task != null else ""


static func fold(text: String) -> String:
	var out: String = text.to_lower()
	for plain: String in FOLDS:
		for letter: String in FOLDS[plain]:
			out = out.replace(letter, plain)
	return out


static func _matches(dragon: DragonState, filter: Filter, words: PackedStringArray) -> bool:
	if not filter.elements.is_empty() and not filter.elements.has(dragon.element):
		return false
	if not filter.ages.is_empty() and not filter.ages.has(dragon.age_key()):
		return false
	if not filter.states.is_empty() and not filter.states.any(func(id: String) -> bool: return _is(dragon, id)):
		return false
	if words.is_empty():
		return true
	var about: String = fold(" ".join([dragon.display_name(I18n.locale), I18n.name_of(dragon.species_name), I18n.t("element." + dragon.element)]))
	for word: String in words:
		if not about.contains(word):
			return false
	return true


static func _is(dragon: DragonState, id: String) -> bool:
	match id:
		"hungry": return is_hungry(dragon)
		"tired": return is_tired(dragon)
		"evolving": return dragon.evolving
		"busy": return dragon.task != null and not dragon.evolving
		_: return dragon.task == null and not dragon.evolving and not is_tired(dragon)


static func _before(a: DragonState, b: DragonState, sort: String) -> bool:
	match sort:
		"newest":
			if a.born_at != b.born_at:
				return a.born_at > b.born_at
		"care":
			if _need(a) != _need(b):
				return _need(a) > _need(b)
	var tiers: Vector2i = Vector2i(Rarity.index(a.rarity), Rarity.index(b.rarity))
	if sort == "rarity" and tiers.x != tiers.y:
		return tiers.x > tiers.y
	if a.level != b.level:
		return a.level > b.level
	if tiers.x != tiers.y:
		return tiers.x > tiers.y
	return a.id < b.id


## Đói đứng trước mệt; con thiếu nhiều hơn đứng trước.
static func _need(dragon: DragonState) -> int:
	return 200 - dragon.satiety if is_hungry(dragon) else 100 - dragon.energy if is_tired(dragon) else 0

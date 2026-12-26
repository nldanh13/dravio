class_name BagRules
extends RefCounted
## Phân tab, thứ tự và lượng dùng của vật phẩm trong túi.

const USE: String = "UI_bag_use"
const CATALYST: String = "ITM_087"
const TABS: Array[String] = ["all", "skill", "material", "speedup", "evolution"]
const SORTS: Array[String] = ["type", "qty", "new"]
const ORDER: Array[String] = [
	"speedup", "growth_speedup", "skill_book", "skill_scroll", "material", "enhance_material", "socket_atk", "socket_def", "socket_hp", "blueprint",
	"evolution_fragment", "evolution_essence", "evolution_branch_material", "evolution_reset",
]


static func tab_of(category: String) -> String:
	match category:
		"skill_book", "skill_scroll": return "skill"
		"material", "enhance_material", "socket_atk", "socket_def", "socket_hp", "blueprint": return "material"
		"speedup", "growth_speedup": return "speedup"
		_: return "evolution"


## Vật phẩm đang có của một tab, xếp theo loại rồi theo mã.
static func owned(tab: String, state: IslandState) -> Array[Catalog.Item]:
	var out: Array[Catalog.Item] = []
	for item: Catalog.Item in Catalog.p1().items:
		if state.item_count(item.id) > 0 and (tab == "all" or tab_of(item.category) == tab):
			out.append(item)
	out.sort_custom(func(a: Catalog.Item, b: Catalog.Item) -> bool:
		var first: int = ORDER.find(a.category)
		var second: int = ORDER.find(b.category)
		return first < second if first != second else a.id < b.id)
	return out


## [param items] còn lại sau khi tìm theo tên hoặc loại, rồi xếp lại. Cùng hạng thì giữ thứ tự theo loại.
static func view(items: Array[Catalog.Item], query: String, sort: String, fresh: Dictionary[String, bool], state: IslandState) -> Array[Catalog.Item]:
	var words: PackedStringArray = HerdRules.fold(query).split(" ", false)
	var out: Array[Catalog.Item] = items.filter(func(item: Catalog.Item) -> bool:
		var about: String = HerdRules.fold("%s %s" % [I18n.name_of(item.name), I18n.t("ui.bag.cat." + item.category)])
		return Array(words).all(func(word: String) -> bool: return about.contains(word)))
	if sort == "type":
		return out
	var rank: Dictionary[String, int] = {}
	for i: int in out.size():
		rank[out[i].id] = i
	out.sort_custom(func(a: Catalog.Item, b: Catalog.Item) -> bool:
		var first: int = state.item_count(a.id) if sort == "qty" else int(fresh.has(a.id))
		var second: int = state.item_count(b.id) if sort == "qty" else int(fresh.has(b.id))
		return first > second if first != second else rank[a.id] < rank[b.id])
	return out


## Nơi kiếm được vật phẩm trên máy chủ này.
static func sources(item: Catalog.Item, state: IslandState) -> Array[Catalog.ItemSource]:
	return item.sources.filter(func(source: Catalog.ItemSource) -> bool:
		match source.kind:
			"scroll_weekly", "pve_gift": return state.scrolls_enabled
			"weekly_more": return state.more_weekly
			"pve_daily": return state.third_forms_enabled
			"evolution": return state.form_gifts_enabled
		return true)


## Màn dẫn tới một nguồn.
class Place extends RefCounted:
	var screen: String
	var args: Dictionary

	func _init(id: String, with: Dictionary = {}) -> void:
		screen = id
		args = with


## Nơi mở ra để kiếm [param item] từ [param source], null khi chưa tới được.
static func place(source: Catalog.ItemSource, item: Catalog.Item, state: IslandState) -> Place:
	match source.kind:
		"main", "daily", "weekly": return Place.new("quests", {"tab": source.kind})
		"weekly_more": return Place.new("quests", {"tab": "weekly"})
		"achievement": return Place.new("leader", {"tab": "achievements"}) if state.achievements_enabled else null
		"evolution": return Place.new("codex", {"tab": "forms"})
		"scroll_weekly": return Place.new("scroll")
		"craft_weekly", "blueprint": return Place.new("craft") if state.forge_enabled else null
		"recipe":
			for recipe: Catalog.Recipe in Catalog.p1().recipes:
				if recipe.item == item.id:
					return Place.new("craft", {"recipe": recipe.id})
	if source.kind.begins_with("pve") and state.account.hq_level >= TodoRules.PVE_HQ:
		return Place.new("pve", {"stage": source.stage})
	return null


## Tên các món làm ra được từ vật phẩm này, chỉ kể công thức người chơi đang thấy.
static func made_from(item_id: String, state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for recipe: Catalog.Recipe in Catalog.p1().recipes:
		var name: String = CraftRules.output_name(recipe)
		if recipe.inputs.has(item_id) and (state.forge_enabled or not recipe.forge) and not out.has(name):
			out.append(name)
	return out


## Món tăng tốc hợp nhất cho một việc: lớn nhất mà không phí, không có thì món nhỏ nhất. Null khi túi không có.
static func best_speedup(job: JobState, state: IslandState, now: int) -> Catalog.Item:
	var left: int = job.seconds_left(now)
	var best: Catalog.Item = null
	for item: Catalog.Item in Catalog.p1().items:
		if item.category != "speedup" or state.item_count(item.id) == 0:
			continue
		var wastes: bool = best != null and best.seconds > left
		if best == null or (item.seconds <= left and (wastes or item.seconds > best.seconds)) or (wastes and item.seconds < best.seconds):
			best = item
	return best


## Việc xây và nghiên cứu đang chạy, xong sớm trước (D12.40, D19.28).
static func speedup_targets(state: IslandState, now: int) -> Array[JobState]:
	var out: Array[JobState] = []
	for job: JobState in state.jobs:
		if job.is_construction() and job.end_at > now and not job.is_paused():
			out.append(job)
	for slot: ResearchState.Slot in state.research.used_slots:
		if state.research.enabled and not slot.tech_id.is_empty() and slot.end_at > now:
			out.append(research_job(slot))
	out.sort_custom(func(a: JobState, b: JobState) -> bool: return a.end_at < b.end_at)
	return out


## Cấp nghiên cứu đang chạy dưới dạng một việc, để dùng chung hộp tăng tốc với việc xây.
static func research_job(slot: ResearchState.Slot) -> JobState:
	var job: JobState = JobState.new()
	job.id = "research." + slot.tech_id
	job.building_name = Text2.new(ResearchRules.name_of(slot.tech_id))
	job.target_level = slot.level
	job.start_at = slot.start_at
	job.end_at = slot.end_at
	return job


## Rồng còn rút ngắn được thời gian lớn, sắp lớn trước.
static func growing(state: IslandState) -> Array[DragonState]:
	var out: Array[DragonState] = state.dragons.filter(func(dragon: DragonState) -> bool: return dragon.catalyst_cut > 0)
	out.sort_custom(func(a: DragonState, b: DragonState) -> bool: return a.grows_at < b.grows_at)
	return out


static func growth_payload(dragon: DragonState) -> String:
	return "item_id=%s&quantity=1&target_id=%s" % [CATALYST, dragon.id]


## Số vật phẩm vừa đủ để xong việc, không quá số đang có.
static func enough(item: Catalog.Item, job: JobState, state: IslandState, now: int) -> int:
	return clampi((job.seconds_left(now) + item.seconds - 1) / item.seconds, 1, mini(999, state.item_count(item.id)))


static func use_payload(item: Catalog.Item, quantity: int, job: JobState) -> String:
	return "item_id=%s&quantity=%d&target_id=%s&preview_id=local" % [item.id, quantity, job.id]

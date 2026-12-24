class_name BagRules
extends RefCounted
## Phân tab, thứ tự và lượng dùng của vật phẩm trong túi.

const USE: String = "UI_bag_use"
const CATALYST: String = "ITM_087"
const TABS: Array[String] = ["all", "skill", "material", "speedup", "evolution"]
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


## Nơi kiếm được vật phẩm trên máy chủ này.
static func sources(item: Catalog.Item, state: IslandState) -> Array[Catalog.ItemSource]:
	return item.sources.filter(func(source: Catalog.ItemSource) -> bool:
		match source.kind:
			"scroll_weekly", "pve_gift": return state.scrolls_enabled
			"weekly_more": return state.more_weekly
		return true)


## Việc xây đang chạy, xong sớm trước.
static func speedup_targets(state: IslandState, now: int) -> Array[JobState]:
	var out: Array[JobState] = []
	for job: JobState in state.jobs:
		if job.is_construction() and job.end_at > now and not job.is_paused():
			out.append(job)
	out.sort_custom(func(a: JobState, b: JobState) -> bool: return a.end_at < b.end_at)
	return out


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

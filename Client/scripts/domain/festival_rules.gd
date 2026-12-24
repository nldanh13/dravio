class_name FestivalRules
extends RefCounted
## Sự kiện tuần (LIVEOPS_28D_V1): bốn sự kiện nối nhau, mỗi cái từ thứ Hai tới Chủ nhật giờ UTC. Có làm việc hợp lệ trong ngày thì ngày đó được tính.
## Quà chỉ là đồ trưng bày. Lịch khớp Festivals.cs; máy chủ chốt ngày và quà thật.

const CLAIM: String = "event.claim"
const WEAR: String = "cosmetic.wear"
const SLOTS: Array[String] = ["badge", "frame", "card"]
const DAY: int = 86400
const FAMILY: String = "EVT_FAMILY_TRIAL"
const FAIR: String = "EVT_SEASON_FAIR"

## Tuần này và bộ trưng bày, như máy chủ gửi.
class Book extends RefCounted:
	var enabled: bool = false
	var week: int = 0
	## Mỗi bit là một ngày, từ thứ Hai.
	var days: int = 0
	## Mỗi bit là một mốc đã nhận.
	var claimed: int = 0
	var owned: PackedStringArray = []
	var worn: Dictionary[String, String] = {}
	var rewards: PackedStringArray = []


static func is_open(state: IslandState) -> bool:
	return state.festival.enabled and state.account.tutorial_done and state.festival.week > 0


# ── Lịch ────────────────────────────────────────────────────────────────────

static func week_at(now: int) -> int:
	return (now / DAY + 3) / 7


static func start_of(week: int) -> int:
	return (week * 7 - 3) * DAY


static func event_of(week: int) -> String:
	return str(_weeks()[posmod(_index(week), _weeks().size())])


## Mùa của tuần, từ 1 tới 13.
static func season_of(week: int) -> int:
	var each: int = _weeks().size()
	return posmod(floori(float(_index(week)) / each), _returning().size()) + 1


static func name_of(week: int) -> String:
	var festival: int = int(_returning()[season_of(week) - 1])
	if event_of(week) == FAIR and festival > 0:
		return I18n.t("ui.fest.name.festival.%d" % festival)
	return I18n.t("ui.fest.name." + event_of(week))


static func season_name(season: int) -> String:
	return I18n.t("ui.fest.season.%d" % season)


static func rule_of(week: int) -> String:
	if event_of(week) != FAMILY:
		return I18n.t("ui.fest.rule." + event_of(week))
	var all: Array[Catalog.Family] = Catalog.p1().families
	var first: int = (season_of(week) - 1) * 2
	return I18n.t("ui.fest.rule." + FAMILY, {"a": I18n.name_of(all[first % all.size()].name), "b": I18n.name_of(all[(first + 1) % all.size()].name)})


# ── Tuần này ────────────────────────────────────────────────────────────────

static func milestones() -> Array[int]:
	var out: Array[int] = []
	for days: float in Catalog.p1().festivals["milestones"]:
		out.append(int(days))
	return out


static func is_marked(book: Book, day: int) -> bool:
	return book.days >> day & 1 == 1


static func marked_count(book: Book) -> int:
	return range(7).filter(func(day: int) -> bool: return is_marked(book, day)).size()


## Thứ mấy trong tuần, thứ Hai là 0.
static func weekday(now: int) -> int:
	return (now / DAY + 3) % 7


static func is_claimed(book: Book, step: int) -> bool:
	return book.claimed >> step & 1 == 1


static func can_claim(book: Book, step: int) -> bool:
	return marked_count(book) >= milestones()[step] and not is_claimed(book, step)


static func waiting_count(state: IslandState) -> int:
	return range(milestones().size()).filter(func(step: int) -> bool: return can_claim(state.festival, step)).size() if is_open(state) else 0


# ── Bộ trưng bày ────────────────────────────────────────────────────────────

static func slot_of(id: String) -> String:
	return id.get_slice(".", 0)


## Mùa mà món đồ thuộc về, 0 khi món không theo mùa.
static func season_in(id: String) -> int:
	return id.get_slice(".", 2).to_int() if id.get_slice_count(".") == 3 and id.get_slice(".", 1) not in ["festival", "family"] else 0


static func family_in(id: String) -> Catalog.Family:
	for family: Catalog.Family in Catalog.p1().families:
		if id == "badge.family." + family.id:
			return family
	return null


static func cosmetic_name(id: String) -> String:
	var kind: String = id.get_slice(".", 1)
	var family: Catalog.Family = family_in(id)
	if family != null:
		return I18n.t("ui.cos.family", {"name": I18n.name_of(family.name)})
	if kind == "festival":
		return I18n.t("ui.cos." + id.trim_prefix("badge."))
	var season: Dictionary[String, String] = {"season": season_name(season_in(id)) if season_in(id) > 0 else ""}
	return I18n.t("ui.cos." + (slot_of(id) if kind == "season" else kind), season)


static func owned(state: IslandState, slot: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for id: String in state.festival.owned:
		if slot_of(id) == slot:
			out.append(id)
	return out


static func _index(week: int) -> int:
	return week - int(Catalog.p1().festivals["first_week"])


static func _weeks() -> Array:
	return Catalog.p1().festivals["weeks"]


static func _returning() -> Array:
	return Catalog.p1().festivals["returning"]

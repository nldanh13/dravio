class_name FestivalRules
extends RefCounted
## Sự kiện tuần (LIVEOPS_28D_V1): bốn sự kiện nối nhau, mỗi cái từ thứ Hai tới Chủ nhật giờ UTC. Có làm việc hợp lệ trong ngày thì ngày đó được tính.
## Quà chỉ là đồ trưng bày. Lịch khớp Festivals.cs; máy chủ chốt ngày và quà thật.

const CLAIM: String = "event.claim"
const WEAR: String = "cosmetic.wear"
const SLOTS: Array[String] = ["badge", "frame", "card", "outfit"]
const DAY: int = 86400
const FAMILY: String = "EVT_FAMILY_TRIAL"
const FAIR: String = "EVT_SEASON_FAIR"
const WEEK: String = "week"
const HOLIDAY: String = "holiday"
const RETURN: String = "return"
const RETURN_DAYS: int = 7
const RETURN_STEPS: Array[int] = [1, 3, 5]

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
	## Ngày lễ đang tính, ví dụ christmas.2026; rỗng khi không có.
	var holiday: String = ""
	var holiday_days: int = 0
	var holiday_claimed: bool = false
	var holiday_rewards: PackedStringArray = []
	## Ngày bắt đầu tuần chào mừng trở lại gần nhất, 0 khi chưa từng có.
	var return_day: int = 0
	var return_days: int = 0
	var return_claimed: int = 0
	var return_rewards: PackedStringArray = []

## Một mốc: đủ ngày thì nhận cùng lúc mọi món của mốc.
class Step extends RefCounted:
	var goal: int
	var target: String
	var rewards: PackedStringArray

## Một sự kiện đang tính ngày. Ngày thứ i của nó là bit i trong [member days].
class Track extends RefCounted:
	var id: String = ""
	var first: int = 0
	var length: int = 0
	var days: int = 0
	var claimed: int = 0
	var payload: String = ""
	var steps: Array[Step] = []

	func add(goal: int, target: String, rewards: PackedStringArray) -> void:
		var step: Step = Step.new()
		step.goal = goal
		step.target = target
		step.rewards = rewards
		steps.append(step)

	func is_marked(day: int) -> bool:
		return days >> day & 1 == 1

	func marked() -> int:
		return range(length).filter(is_marked).size()

	func is_claimed(step: int) -> bool:
		return claimed >> step & 1 == 1

	func can_claim(step: int) -> bool:
		return marked() >= steps[step].goal and not is_claimed(step)

	func waiting() -> int:
		return range(steps.size()).filter(can_claim).size()

## Một dịp lễ của một năm. Mở sớm và đóng muộn một ngày để múi giờ nào cũng trọn lễ.
class Holiday extends RefCounted:
	var id: String = ""
	var first: int = 0
	var length: int = 0
	var need: int = 0

	## null khi GameData chưa ghi ngày âm lịch của năm đó.
	static func read(row: Dictionary, year: int) -> Holiday:
		var date: String = "%d-%s" % [year, row["date"]] if row["date"] != "" else ""
		for known: String in row["lunar"]:
			if known.begins_with(str(year)):
				date = known
		if date.is_empty():
			return null
		var before: int = int(row["before"])
		var after: int = int(row["after"])
		var out: Holiday = Holiday.new()
		out.id = "%s.%d" % [row["id"], year]
		out.first = Time.get_unix_time_from_datetime_string(date) / DAY - before - 1
		out.length = before + after + 3
		out.need = (before + after + 2) / 2
		return out


static func is_open(state: IslandState) -> bool:
	return state.festival.enabled and state.account.tutorial_done and state.festival.week > 0


# ── Lịch ────────────────────────────────────────────────────────────────────

static func week_at(now: int) -> int:
	return (now / DAY + 3) / 7


static func start_of(week: int) -> int:
	return (week * 7 - 3) * DAY


## Thứ mấy trong tuần, thứ Hai là 0.
static func weekday(now: int) -> int:
	return (now / DAY + 3) % 7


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


## Các dịp lễ có khung giờ chạm vào [from, to), tính theo ngày từ 1970.
static func holidays_between(from: int, to: int) -> Array[Holiday]:
	var out: Array[Holiday] = []
	for year: int in range(year_of(from), year_of(to) + 2):
		for row: Dictionary in Catalog.p1().festivals["holidays"]:
			var holiday: Holiday = Holiday.read(row, year)
			if holiday != null and holiday.first < to and holiday.first + holiday.length > from:
				out.append(holiday)
	out.sort_custom(func(a: Holiday, b: Holiday) -> bool: return a.first < b.first)
	return out


static func holiday_name(id: String) -> String:
	return I18n.t("ui.fest.holiday." + id.get_slice(".", 0))


static func year_of(day: int) -> int:
	return Time.get_date_dict_from_unix_time(day * DAY)["year"]


# ── Đang chạy ───────────────────────────────────────────────────────────────

static func milestones() -> Array[int]:
	var out: Array[int] = []
	for days: float in Catalog.p1().festivals["milestones"]:
		out.append(int(days))
	return out


## Sự kiện tuần đứng đầu, rồi ngày lễ và tuần chào mừng trở lại nếu đang có.
static func tracks(state: IslandState, now: int) -> Array[Track]:
	var out: Array[Track] = []
	if not is_open(state):
		return out
	var book: Book = state.festival
	var week: Track = Track.new()
	week.id = WEEK
	week.first = start_of(book.week) / DAY
	week.length = 7
	week.days = book.days
	week.claimed = book.claimed
	week.payload = "week=%d" % book.week
	for step: int in mini(book.rewards.size(), milestones().size()):
		week.add(milestones()[step], str(milestones()[step]), [book.rewards[step]])
	out.append(week)
	for holiday: Holiday in holidays_between(now / DAY, now / DAY + 1):
		if holiday.id == book.holiday:
			var track: Track = Track.new()
			track.id = HOLIDAY
			track.first = holiday.first
			track.length = holiday.length
			track.days = book.holiday_days
			track.claimed = 1 if book.holiday_claimed else 0
			track.payload = "holiday=" + book.holiday
			track.add(holiday.need, HOLIDAY, book.holiday_rewards)
			out.append(track)
	if book.return_day > 0 and now / DAY < book.return_day + RETURN_DAYS and book.return_rewards.size() == RETURN_STEPS.size():
		var back: Track = Track.new()
		back.id = RETURN
		back.first = book.return_day
		back.length = RETURN_DAYS
		back.days = book.return_days
		back.claimed = book.return_claimed
		back.payload = "return=%d" % book.return_day
		for step: int in RETURN_STEPS.size():
			back.add(RETURN_STEPS[step], str(RETURN_STEPS[step]), [book.return_rewards[step]])
		out.append(back)
	return out


static func waiting_count(state: IslandState, now: int) -> int:
	var count: int = 0
	for track: Track in tracks(state, now):
		count += track.waiting()
	return count


# ── Bộ trưng bày ────────────────────────────────────────────────────────────

static func slot_of(id: String) -> String:
	return id.get_slice(".", 0)


## Ngày lễ mà món đồ thuộc về, rỗng khi không phải đồ ngày lễ.
static func holiday_in(id: String) -> String:
	return id.get_slice(".", 2) if id.get_slice(".", 1) == "holiday" else ""


## Mùa mà món đồ thuộc về, 0 khi món không theo mùa.
static func season_in(id: String) -> int:
	return id.get_slice(".", 2).to_int() if id.get_slice_count(".") == 3 and id.get_slice(".", 1) not in ["festival", "family", "holiday"] else 0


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
	if kind == "holiday":
		var feast: String = id.get_slice(".", 2)
		var which: String = id.get_slice(".", 3) if id.get_slice_count(".") > 3 else ""
		return I18n.t(("ui.cos.holiday." if slot_of(id) == "badge" else "ui.cos.holiday_%s." % slot_of(id)) + feast,
			{"n": I18n.t("ui.fest.zodiac." + which) if feast == "tet" else which})
	if kind == "festival":
		return I18n.t("ui.cos." + id.trim_prefix("badge."))
	if slot_of(id) == "outfit":
		return I18n.t("ui.cos." + id)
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

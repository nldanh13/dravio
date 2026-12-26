class_name QuestRules
extends RefCounted
## Trạng thái nhiệm vụ để hiển thị. Máy chủ kiểm lại khi nhận thưởng.

enum Status { CLAIMABLE, ACTIVE, LOCKED, CLAIMED }

const CLAIM: String = "UI_quest_claim"


static func claim_key(quest: Catalog.Quest, progress: QuestProgress) -> String:
	match quest.tab:
		"daily": return "%s@%d" % [quest.id, progress.day_id]
		"weekly": return "%s@%d" % [quest.id, progress.week_id]
		_: return quest.id


static func payload(quest: Catalog.Quest, progress: QuestProgress) -> String:
	match quest.tab:
		"daily": return "period_id=d%d" % progress.day_id
		"weekly": return "period_id=w%d" % progress.week_id
		_: return "period_id="


static func progress_of(quest: Catalog.Quest, state: IslandState) -> int:
	if quest.event == "daily_claimed":
		var count: int = 0
		for other: Catalog.Quest in Catalog.p1().quests:
			if other.tab == "daily" and other.event != "daily_claimed" and state.quests.claimed.has(claim_key(other, state.quests)):
				count += 1
		return count
	match quest.tab:
		"daily": return state.quests.daily.get(quest.event, 0)
		"weekly": return state.quests.weekly.get(quest.event, 0)
		_: return state.account.hq_level if quest.event == "hq_level" else state.quests.lifetime.get(quest.event, 0)


static func status(quest: Catalog.Quest, state: IslandState) -> Status:
	var claimed: Dictionary[String, int] = state.quests.claimed
	if claimed.has(claim_key(quest, state.quests)):
		return Status.CLAIMED
	if not state.account.tutorial_done or (quest.extra and not state.more_weekly) or (not quest.previous.is_empty() and not claimed.has(quest.previous)):
		return Status.LOCKED
	return Status.CLAIMABLE if progress_of(quest, state) >= quest.threshold else Status.ACTIVE


## Nhiệm vụ đang hiện của một tab: nhận được trước, đang làm sau.
static func visible(tab: String, state: IslandState) -> Array[Catalog.Quest]:
	var ready: Array[Catalog.Quest] = []
	var active: Array[Catalog.Quest] = []
	for quest: Catalog.Quest in Catalog.p1().quests:
		if quest.tab != tab:
			continue
		match status(quest, state):
			Status.CLAIMABLE: ready.append(quest)
			Status.ACTIVE: active.append(quest)
	# Việc gần xong đứng trước để người chơi thấy cái sắp có thưởng.
	active.sort_custom(func(a: Catalog.Quest, b: Catalog.Quest) -> bool:
		var left: float = _ratio(a, state)
		var right: float = _ratio(b, state)
		return left > right if not is_equal_approx(left, right) else a.id < b.id)
	ready.append_array(active)
	return ready


## Đã nhận trong kỳ này, để tab Ngày và Tuần cho thấy đã làm được bao nhiêu (S50 §3).
static func claimed(tab: String, state: IslandState) -> Array[Catalog.Quest]:
	return Catalog.p1().quests.filter(func(quest: Catalog.Quest) -> bool: return quest.tab == tab and status(quest, state) == Status.CLAIMED)


static func claimable(tab: String, state: IslandState) -> Array[Catalog.Quest]:
	return visible(tab, state).filter(func(quest: Catalog.Quest) -> bool: return status(quest, state) == Status.CLAIMABLE)


## Lúc kỳ hiện tại kết thúc: nửa đêm UTC, hoặc nửa đêm UTC đầu thứ Hai.
static func resets_at(tab: String, now: int) -> int:
	var day: int = now / 86400
	# Ngày 0 của giờ unix là thứ Năm.
	return ((day + 3) / 7 * 7 + 4 if tab == "weekly" else day + 1) * 86400


## Công trình đầu tiên làm ra [param resource]; "any" là công trình sản xuất bất kỳ.
static func producer(resource: String, state: IslandState) -> BuildingState:
	for building: BuildingState in state.buildings:
		var def: Catalog.Building = Catalog.p1().building(building.type_id)
		if def != null and building.is_producer() and (resource == "any" or def.produces == resource):
			return building
	return null


static func _ratio(quest: Catalog.Quest, state: IslandState) -> float:
	return float(progress_of(quest, state)) / quest.threshold


static func claimable_count(state: IslandState) -> int:
	var count: int = 0
	for quest: Catalog.Quest in Catalog.p1().quests:
		if status(quest, state) == Status.CLAIMABLE:
			count += 1
	return count

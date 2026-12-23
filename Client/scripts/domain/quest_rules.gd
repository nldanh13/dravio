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
	if not state.account.tutorial_done or (not quest.previous.is_empty() and not claimed.has(quest.previous)):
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
	ready.append_array(active)
	return ready


static func claimable_count(state: IslandState) -> int:
	var count: int = 0
	for quest: Catalog.Quest in Catalog.p1().quests:
		if status(quest, state) == Status.CLAIMABLE:
			count += 1
	return count

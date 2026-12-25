class_name StoryRules
extends RefCounted
## Tiến độ cốt truyện để hiển thị. Việc làm trước khi mở nhiệm vụ cũng được tính; máy chủ kiểm lại khi nhận.

const CLAIM: String = "UI_story_claim"
## Lời thoại dài được cắt theo câu, mỗi bong bóng tối đa chừng này ký tự (S27 §5).
const BUBBLE_MAX: int = 60


static func payload(quest: StoryCatalog.Quest) -> String:
	return "story_quest_id=" + quest.id


static func progress_of(quest: StoryCatalog.Quest, state: IslandState) -> int:
	match quest.event:
		"hq_level": return state.account.hq_level
		"pve_first_wins": return maxi(state.pve.first_wins.size(), state.quests.lifetime.get(quest.event, 0))
	return state.quests.lifetime.get(quest.event, 0)


static func status(quest: StoryCatalog.Quest, state: IslandState) -> QuestRules.Status:
	var claimed: Dictionary[String, int] = state.quests.claimed
	if claimed.has(quest.id):
		return QuestRules.Status.CLAIMED
	if not state.account.tutorial_done or (not quest.previous.is_empty() and not claimed.has(quest.previous)):
		return QuestRules.Status.LOCKED
	return QuestRules.Status.CLAIMABLE if progress_of(quest, state) >= quest.threshold else QuestRules.Status.ACTIVE


## Nhiệm vụ đang mở. Cả truyện là một chuỗi nên nhiều nhất có một; null khi đã đi hết hoặc chưa xong hướng dẫn.
static func current(state: IslandState) -> StoryCatalog.Quest:
	for chapter: StoryCatalog.Chapter in StoryCatalog.load_once().chapters:
		for quest: StoryCatalog.Quest in chapter.quests:
			if status(quest, state) in [QuestRules.Status.CLAIMABLE, QuestRules.Status.ACTIVE]:
				return quest
	return null


## Chương đang theo: chương đầu tiên chưa nhận hết, hoặc chương cuối.
static func current_chapter(state: IslandState) -> StoryCatalog.Chapter:
	var chapters: Array[StoryCatalog.Chapter] = StoryCatalog.load_once().chapters
	for chapter: StoryCatalog.Chapter in chapters:
		if not is_done(chapter, state):
			return chapter
	return chapters.back()


static func is_done(chapter: StoryCatalog.Chapter, state: IslandState) -> bool:
	return state.quests.claimed.has(chapter.quests.back().id)


## 1 khi có thưởng chờ nhận, 0 nếu không hoặc máy chủ chưa mở cốt truyện.
static func claimable_count(state: IslandState) -> int:
	if not state.story_enabled:
		return 0
	var quest: StoryCatalog.Quest = current(state)
	return 1 if quest != null and status(quest, state) == QuestRules.Status.CLAIMABLE else 0


## Cắt lời thoại theo câu; câu dài hơn một bong bóng được giữ nguyên.
static func bubbles(text: String) -> PackedStringArray:
	var out: PackedStringArray = []
	var held: String = ""
	var start: int = 0
	for i: int in text.length():
		var last: bool = i + 1 == text.length()
		if not last and not (text[i] in ".!?" and text[i + 1] == " "):
			continue
		var sentence: String = text.substr(start, i + 1 - start).strip_edges()
		start = i + 1
		if not held.is_empty() and held.length() + 1 + sentence.length() > BUBBLE_MAX:
			out.append(held)
			held = ""
		held = sentence if held.is_empty() else held + " " + sentence
	if not held.is_empty():
		out.append(held)
	return out

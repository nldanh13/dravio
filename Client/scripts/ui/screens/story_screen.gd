class_name StoryScreen
extends GameWindow
## Hành trình đảo: chương bên trái; bên phải là lời nhân vật rồi năm nhiệm vụ của chương.

## Mở thẻ của một công trình trên đảo.
signal building_wanted(id: String)

const PORTRAIT: float = 116.0
## Đủ hai dòng thoại, để khung không nhảy khi lật bong bóng.
const SPEECH_HEIGHT: float = 72.0

## Một bong bóng thoại và người nói.
class Line extends RefCounted:
	var by_dragon: bool = false
	var text: String = ""

	func _init(p_text: String, p_by_dragon: bool = false) -> void:
		text = p_text
		by_dragon = p_by_dragon

## Rỗng thì theo chương và nhiệm vụ đang làm.
var _chapter: String = ""
var _quest: String = ""
var _lines: Array[Line] = []
var _at: int = 0
## Nhiệm vụ, trạng thái và ngôn ngữ của [member _lines], để màn dựng lại giữa chừng không đọc lại từ đầu.
var _script: String = ""


func _init() -> void:
	super("ui.story.title")


func _chip_text() -> String:
	return I18n.t("ui.story.chapter", {"n": str(_shown_chapter(Session.state).number), "max": str(StoryCatalog.load_once().chapters.size())})


func _shown_chapter(state: IslandState) -> StoryCatalog.Chapter:
	var picked: StoryCatalog.Chapter = StoryCatalog.load_once().chapter(_chapter)
	return picked if picked != null else StoryRules.current_chapter(state)


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var chapter: StoryCatalog.Chapter = _shown_chapter(state)
	var quest: StoryCatalog.Quest = _shown_quest(chapter, state)
	_follow(chapter, quest, state)
	var columns: HBoxContainer = UiKit.row(16)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column(8)
	for item: StoryCatalog.Chapter in StoryCatalog.load_once().chapters:
		list.add_child(_chapter_cell(item, item == chapter, state))
	columns.add_child(UiKit.share(keep_scroll("chapters", list), 29))
	var side: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(side, 71))
	side.add_child(_speech(chapter, quest, state))
	var rows: VBoxContainer = UiKit.column(8)
	for item: StoryCatalog.Quest in chapter.quests:
		rows.add_child(_quest_row(item, item == quest, state))
	side.add_child(keep_scroll("quests_" + chapter.id, rows))


## Nhiệm vụ được chọn, không thì nhiệm vụ đang mở của chương; chương đã xong thì nhiệm vụ cuối, chưa tới thì null.
func _shown_quest(chapter: StoryCatalog.Chapter, state: IslandState) -> StoryCatalog.Quest:
	var picked: StoryCatalog.Quest = StoryCatalog.load_once().quest(_quest)
	if picked != null and chapter.quests.has(picked):
		return picked
	var open: StoryCatalog.Quest = StoryRules.current(state)
	if chapter.quests.has(open):
		return open
	return chapter.quests.back() if StoryRules.is_done(chapter, state) else null


# ── Chương ──────────────────────────────────────────────────────────────────

func _chapter_cell(chapter: StoryCatalog.Chapter, chosen: bool, state: IslandState) -> Control:
	var info: VBoxContainer = UiKit.column(0)
	info.add_child(UiKit.trimmed(UiKit.label(I18n.name_of(chapter.name), "NumberLabel")))
	var note: String = I18n.t("ui.story.chapter_n", {"n": str(chapter.number)})
	if StoryRules.is_done(chapter, state):
		note = I18n.t("ui.story.chapter_done", {"n": str(chapter.number)})
	elif state.account.hq_level < chapter.hq:
		note = I18n.t("ui.story.suggest_hq", {"n": str(chapter.hq)})
	info.add_child(UiKit.paragraph(note, "SoftLabel"))
	var cell: Button = UiKit.cell(info, _pick_chapter.bind(chapter.id), chosen)
	cell.accessibility_name = I18n.name_of(chapter.name)
	# Chương chưa tới chỉ mờ đi: vẫn mở ra xem được.
	if state.account.hq_level < chapter.hq and not chosen:
		info.modulate.a = 0.7
	return cell


func _pick_chapter(id: String) -> void:
	_chapter = id
	_quest = ""
	render()


# ── Lời thoại ───────────────────────────────────────────────────────────────

func _follow(chapter: StoryCatalog.Chapter, quest: StoryCatalog.Quest, state: IslandState) -> void:
	var status: QuestRules.Status = StoryRules.status(quest, state) if quest != null else QuestRules.Status.LOCKED
	var told: bool = status == QuestRules.Status.CLAIMED
	var script: String = "%s:%s:%s:%s" % [chapter.id, quest.id if quest != null else "", told, I18n.locale]
	if script == _script:
		return
	_script = script
	_at = 0
	_lines.clear()
	if quest == null:
		_lines.append(Line.new(I18n.name_of(chapter.summary)))
		return
	for text: String in StoryRules.bubbles(I18n.name_of(quest.complete if told else quest.start)):
		_lines.append(Line.new(text))
	if told:
		for text: String in StoryRules.bubbles(I18n.name_of(quest.companion)):
			_lines.append(Line.new(text, true))


func _speech(chapter: StoryCatalog.Chapter, quest: StoryCatalog.Quest, state: IslandState) -> Control:
	var line: Line = _lines[_at]
	var content: HBoxContainer = UiKit.row(16)
	content.add_child(UiKit.portrait(TutorialFlow.FIRST_SPECIES, "Common", PORTRAIT) if line.by_dragon else UiKit.image(Art.npc(chapter.id), PORTRAIT) as Control)
	var words: VBoxContainer = UiKit.column(2)
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	var speaker: Text2 = Catalog.p1().species(TutorialFlow.FIRST_SPECIES).name if line.by_dragon else chapter.npc
	words.add_child(UiKit.label(I18n.name_of(speaker), "HeadingLabel"))
	var said: Label = UiKit.paragraph(line.text)
	said.custom_minimum_size.y = SPEECH_HEIGHT
	words.add_child(said)
	content.add_child(words)
	if _has_more(quest, state):
		var next: Button = UiKit.button(I18n.t("ui.story.next"), _next)
		next.size_flags_vertical = Control.SIZE_SHRINK_END
		content.add_child(next)
	return UiKit.panel("CardPanel", content)


## Hết lời kết thì lật tiếp sang nhiệm vụ đang mở, kể cả khi nó ở chương sau.
func _has_more(quest: StoryCatalog.Quest, state: IslandState) -> bool:
	if _at + 1 < _lines.size():
		return true
	return quest != null and StoryRules.status(quest, state) == QuestRules.Status.CLAIMED and StoryRules.current(state) != null


func _next() -> void:
	if _at + 1 < _lines.size():
		_at += 1
	else:
		_chapter = ""
		_quest = ""
	render()


# ── Nhiệm vụ ────────────────────────────────────────────────────────────────

func _quest_row(quest: StoryCatalog.Quest, chosen: bool, state: IslandState) -> Control:
	var status: QuestRules.Status = StoryRules.status(quest, state)
	var content: HBoxContainer = UiKit.row(14)
	var info: VBoxContainer = UiKit.column(2)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.trimmed(UiKit.label(I18n.name_of(quest.name), "HeadingLabel")))
	content.add_child(info)
	match status:
		QuestRules.Status.LOCKED:
			var before: String = I18n.t("ui.quest.locked_tutorial")
			if state.account.tutorial_done:
				before = I18n.t("ui.story.after", {"name": I18n.name_of(StoryCatalog.load_once().quest(quest.previous).name)})
			info.add_child(UiKit.trimmed(UiKit.label(before, "SoftLabel")))
			content.add_child(Glyph.new("lock", Palette.PLANK, 40))
			content.modulate.a = 0.75
			return UiKit.panel("CardPanel", content)
		QuestRules.Status.CLAIMED:
			content.add_child(UiKit.label(I18n.t("ui.quest.claimed"), "SoftLabel"))
			var cell: Button = UiKit.cell(content, _pick_quest.bind(quest.id), chosen)
			cell.accessibility_name = I18n.name_of(quest.name)
			return cell
	info.add_child(UiKit.trimmed(UiKit.label(I18n.name_of(quest.task), "SoftLabel")))
	info.add_child(UiKit.rewards(quest.rewards))
	if status == QuestRules.Status.CLAIMABLE:
		var claim: Button = WriteLock.guard(UiKit.button(I18n.t("ui.quest.claim"), _claim.bind(quest), "PrimaryButton"))
		claim.custom_minimum_size.x = 170
		claim.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(claim)
		return UiKit.panel("ReadyPanel", content)
	var have: int = mini(StoryRules.progress_of(quest, state), quest.threshold)
	var bar: ProgressBar = UiKit.bar(float(have) / quest.threshold, "%s / %s" % [I18n.number(have), I18n.number(quest.threshold)])
	bar.size_flags_horizontal = Control.SIZE_SHRINK_END
	bar.custom_minimum_size.x = 200
	content.add_child(bar)
	var go: Button = UiKit.flexible(UiKit.button(I18n.t("ui.quest.go"), QuestScreen.lead_to.bind(quest.event, building_wanted)), 130)
	go.size_flags_horizontal = Control.SIZE_FILL
	go.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	content.add_child(go)
	return UiKit.panel("CardPanel", content)


func _pick_quest(id: String) -> void:
	_quest = id
	_script = ""
	render()


## Giữ nguyên nhiệm vụ vừa nhận để người chơi nghe hết lời kết rồi mới sang nhiệm vụ sau.
func _claim(quest: StoryCatalog.Quest) -> void:
	if Session.send(StoryRules.CLAIM, quest.id, StoryRules.payload(quest)):
		_chapter = _shown_chapter(Session.state).id
		_quest = quest.id

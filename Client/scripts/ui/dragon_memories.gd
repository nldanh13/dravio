class_name DragonMemories
extends RefCounted
## Hộp Kỷ niệm trong hồ sơ rồng: các mốc theo thời gian, mới nhất ở trên.

const GLYPH: float = 34.0
const LIST: int = 330


static func draw(column: VBoxContainer, window: GameWindow, dragon_id: String) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.any_dragon(dragon_id)
	if dragon == null or not MemoryRules.is_open(state):
		window.close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(I18n.t("ui.memory.title", {"name": dragon.display_name(I18n.locale)}), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var record: String = MemoryRules.record(dragon, state)
	if not record.is_empty():
		column.add_child(UiKit.centred(record, "NumberLabel"))
	var moments: Array[DragonMoment] = MemoryRules.of(dragon, state)
	var list: VBoxContainer = UiKit.column(8)
	for moment: DragonMoment in moments:
		var line: HBoxContainer = UiKit.row(14)
		var mark: Glyph = Glyph.new(MemoryRules.KINDS[moment.kind], Palette.PLANK, GLYPH)
		mark.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		line.add_child(mark)
		var words: Label = UiKit.paragraph(MemoryRules.text(moment), "", 300)
		words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(words)
		line.add_child(UiKit.label(I18n.day(moment.at), "SoftLabel"))
		list.add_child(UiKit.panel("CardPanel", line))
	var scroll: ScrollContainer = window.keep_scroll("memories", list)
	scroll.custom_minimum_size.y = mini(LIST, moments.size() * 78)
	column.add_child(scroll)
	if moments.size() <= 1:
		column.add_child(UiKit.centred(I18n.t("ui.memory.hint"), "SoftLabel"))
	var close: Button = UiKit.button(I18n.t("ui.btn.close"), window.close_dialog)
	close.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(close)

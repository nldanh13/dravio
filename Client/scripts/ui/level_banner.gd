class_name LevelBanner
extends CenterContainer
## Bảng mừng khi Nhà chính hoặc thủ lĩnh lên cấp (UX06 §4): cấp mới và những gì vừa mở ra.
## Chỉ hiện khi đang đứng ngoài đảo, tự ẩn, không nhận chạm nên không chặn thao tác nào.

const TOP: float = 156.0
const HOLD: float = 2.5
## Mỗi dòng "vừa mở" cho thêm chừng này giây để kịp đọc.
const HOLD_PER_LINE: float = 0.7
const MOST_LINES: int = 4
const PICTURE: float = 128.0
const LINE_WIDTH: float = 300.0
const RING_TIME: float = 0.8

## Cấp chưa báo, 0 khi không có. Lên nhiều cấp trong lúc bận thì chỉ mừng một lần với cấp cao nhất.
var _hall_from: int = 0
var _hall_to: int = 0
var _leader_to: int = 0
var _timer: Timer = Timer.new()


## Vòng XP chạy đầy quanh ảnh thủ lĩnh.
class Ring extends Control:
	var share: float = 1.0:
		set(value):
			share = value
			queue_redraw()

	func _draw() -> void:
		var middle: Vector2 = size / 2
		var radius: float = minf(size.x, size.y) / 2 - 5
		draw_arc(middle, radius, 0, TAU, 64, Palette.SHUT, 10, true)
		draw_arc(middle, radius, -PI / 2, -PI / 2 + TAU * share, 64, Contrast.ink(Palette.XP), 10, true)


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_timer.one_shot = true
	_timer.timeout.connect(_close)
	add_child(_timer)
	hide()


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	offset_top = TOP
	Router.opened.connect(func(_screen: Control) -> void: _close())
	Router.emptied.connect(_next)


## So hai bản đảo liền nhau; có cấp mới thì mừng ngay, hoặc khi người chơi về lại đảo.
func follow(before: IslandState, after: IslandState) -> void:
	if after.account.hq_level > before.account.hq_level:
		if _hall_to == 0:
			_hall_from = before.account.hq_level
		_hall_to = after.account.hq_level
	if after.account.leader_level > before.account.leader_level:
		_leader_to = after.account.leader_level
	_next.call_deferred()


## Mọi thứ vừa mở khi Nhà chính đi từ cấp [param from] tới [param to]. Trần cấp chỉ kể cho cấp cuối.
static func opened(from: int, to: int, state: IslandState) -> Array[ProgressRules.Unlock]:
	var out: Array[ProgressRules.Unlock] = []
	for level: int in range(from + 1, to + 1):
		var list: Array[ProgressRules.Unlock] = ProgressRules.unlocks(level, state)
		if level < to:
			list.pop_back()
		out.append_array(list)
	return out


func _next() -> void:
	if visible or not is_inside_tree() or Router.depth() > 0 or Session.state == null:
		return
	if _hall_to > 0:
		_show_hall(Session.state)
	elif _leader_to > 0:
		_show_leader(Session.state)


func _show_hall(state: IslandState) -> void:
	var gains: Array[ProgressRules.Unlock] = opened(_hall_from, _hall_to, state)
	var title: String = I18n.t("ui.progress.current", {"n": str(_hall_to)})
	_hall_to = 0
	var side: VBoxContainer = UiKit.column(10)
	side.add_child(UiKit.label(title, "TitleLabel"))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2 if gains.size() > 1 else 1
	grid.add_theme_constant_override("h_separation", 20)
	grid.add_theme_constant_override("v_separation", 8)
	# Chữ lớn thì mỗi dòng gập đôi, nên kể ít hơn để bảng không trùm xuống các nút dưới.
	var told: int = mini(gains.size(), MOST_LINES / 2 if Settings.is_large_text() else MOST_LINES)
	for gain: ProgressRules.Unlock in gains.slice(0, told):
		grid.add_child(_line(gain))
	side.add_child(grid)
	if gains.size() > told:
		side.add_child(UiKit.label(I18n.t("ui.level.more", {"n": str(gains.size() - told)}), "SoftLabel"))
	_present(UiKit.image(Art.building(IslandState.HQ), PICTURE), side, HOLD + HOLD_PER_LINE * told)


func _show_leader(state: IslandState) -> void:
	var level: int = _leader_to
	_leader_to = 0
	var side: VBoxContainer = UiKit.column(6)
	side.add_child(UiKit.label(I18n.t("ui.level.leader", {"n": str(level)}), "TitleLabel"))
	var left: int = state.account.leader_next_xp - state.account.leader_exp
	side.add_child(UiKit.label(I18n.t("ui.level.next_xp", {"n": I18n.number(left)}) if state.account.leader_next_xp > 0 else I18n.t("ui.leader.max"), "SoftLabel"))
	var ring: Ring = Ring.new()
	ring.custom_minimum_size = Vector2.ONE * PICTURE
	var face: TextureRect = Showcase.portrait(state, PICTURE - 36)
	ring.add_child(face)
	face.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	_present(ring, side, HOLD)
	if not Settings.reduced_motion:
		ring.share = 0.0
		ring.create_tween().tween_property(ring, "share", 1.0, RING_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)


static func _line(gain: ProgressRules.Unlock) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.image(Art.hud(gain.icon) if gain.target.is_empty() else Art.building(gain.target), 44))
	var text: Label = UiKit.paragraph(gain.text, "NumberLabel", LINE_WIDTH)
	text.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(text)
	return line


func _present(picture: Control, side: VBoxContainer, seconds: float) -> void:
	_drop()
	var line: HBoxContainer = UiKit.row(22)
	picture.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(picture)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(side)
	var panel: PanelContainer = UiKit.panel("WindowPanel", line)
	add_child(panel)
	_let_through(panel)
	show()
	Juice.pop_in(panel, 0.8)
	AudioManager.play(AudioManager.Cue.LEVEL_UP)
	_timer.start(seconds)


static func _let_through(node: Node) -> void:
	if node is Control:
		(node as Control).mouse_filter = Control.MOUSE_FILTER_IGNORE
	for child: Node in node.get_children():
		_let_through(child)


func _close() -> void:
	if not visible:
		return
	hide()
	_timer.stop()
	_drop()
	_next()


func _drop() -> void:
	for part: Node in get_children():
		if part != _timer:
			remove_child(part)
			part.queue_free()

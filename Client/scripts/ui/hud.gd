class_name Hud
extends Control
## HUD gọn của đảo: trạng thái ở trên, mục tiêu dưới trái, điều hướng dưới phải.
## Dựng khung một lần; mỗi lần đảo đổi chỉ gán lại chữ, không chạy theo khung hình.

## Các dải nút đã có vị trí thật, kể cả khi hiện lại hoặc đổi ngôn ngữ.
signal controls_arranged

const RESOURCES: Array[String] = ["gold", "food", "wood", "stone", "crystal", "diamond"]
const BAG_HQ: int = 2
const CODEX_HQ: int = 3
const CRYSTAL_HQ: int = 10
const FLIGHT_TIME: float = 0.5
const FLIGHT_STEP: float = 0.06
const FLIGHT_SIZE: float = 40.0
const ROLL_TIME: float = 0.3

var _name: Label
var _level: Label
var _portrait: TextureRect
var _leader: Button
var _title_mark: Control
var _bag_mark: Control
var _build_mark: Control
var _counts: Dictionary[String, Label] = {}
var _balances: Dictionary[String, int] = {}
## Số vừa tăng đang chạy từ số dư cũ lên số dư mới.
var _roll: Tween
## Cách rút gọn số mà thanh trên đang dùng.
var _short_from: int = 10000
var _short_decimal: bool = true
var _cells: Dictionary[String, Control] = {}
## Vòng kinh nghiệm quanh ảnh thủ lĩnh.
var _xp: Control
var _xp_share: float = 0.0
var _builders: Label
var _top: HBoxContainer
var _label_blockers: Array[Control] = []
var _resources: HBoxContainer
var _builder_strip: Control
var _tick: Timer
var _goal: Button
var _goal_icon: TextureRect
var _goal_text: Label
var _badge: PanelContainer
var _badge_text: Label
var _nav: HBoxContainer
var _pve: Control
var _world: Control
var _settings: Button
var _settings_slot: CenterContainer
var _side: VBoxContainer
var _codex: Control
var _event: Control
var _event_badge: PanelContainer
var _event_count: Label
var _mail_badge: PanelContainer
var _mail_count: Label


func _ready() -> void:
	UiKit.fill(self)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	rebuild()


func rebuild() -> void:
	_balances.clear()
	_tick = Timer.new()
	_tick.timeout.connect(_refresh_builders)
	add_child(_tick)
	_build_top()
	_build_goal()
	_nav = UiKit.row(18)
	# Nút PvE ẩn lúc đầu; canh phải để không hở một khoảng ở mép.
	_nav.alignment = BoxContainer.ALIGNMENT_END
	_pve = _nav_button("pve", "ui.hud.main.pve", "pve")
	_world = _nav_button("world", "ui.hud.main.world", "world")
	_nav_button("dragons", "ui.hud.main.dragons", "dragons")
	_build_mark = _dot(_nav_button("build", "ui.hud.main.build", "build").get_child(0) as Control, 14)
	_nav.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
	_nav.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	_nav.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_nav.position -= Vector2(20, 20)
	add_child(_nav)
	_build_side()
	# Giữ các vùng riêng để khoảng trống giữa mục tiêu và dãy nút vẫn hiện tên nhà.
	_label_blockers = [_goal, _nav, _side, _event]
	for part: Control in _top.get_children():
		if not part is CenterContainer:
			_label_blockers.append(part)
	for strip: Container in [_top, _nav, _side, _event]:
		strip.sort_children.connect(controls_arranged.emit)


func refresh(state: IslandState) -> void:
	var account: AccountState = state.account
	var learning: bool = not account.tutorial_done
	_name.text = account.leader_name
	_leader.visible = not learning
	_name.visible = not account.leader_name.is_empty()
	_level.text = I18n.t("ui.hud.level", {"n": str(account.leader_level)})
	Showcase.dress(_portrait, state)
	_mark_new(state)
	_fill_xp(account.leader_xp_ratio())
	var before: Dictionary[String, int] = _balances.duplicate()
	for id: String in RESOURCES:
		_count(id, state.balance(id))
		_cells[id].visible = id == "gold" or id == "food" if learning else id != "crystal" or account.hq_level >= CRYSTAL_HQ
	_builder_strip.visible = not learning
	_builder_strip.mouse_filter = Control.MOUSE_FILTER_STOP if BuildRules.has_queue(state) else Control.MOUSE_FILTER_IGNORE
	_nav.visible = not learning
	_goal.visible = not learning
	_pve.visible = account.hq_level >= TodoRules.PVE_HQ
	_world.visible = ExpeditionRules.is_open(state)
	_side.visible = not learning and account.hq_level >= BAG_HQ
	_codex.visible = account.hq_level >= CODEX_HQ
	_settings_slot.custom_minimum_size.x = _side.get_combined_minimum_size().x if _side.visible else 0.0
	_refresh_builders() # đo chỗ của thanh trên, nên cần bề rộng cột phải trước
	_event.visible = not learning and (FestivalRules.is_open(state) or EventRules.is_running(state, Session.server_now()))
	var gifts: int = FestivalRules.waiting_count(state, Session.server_now())
	_event_badge.visible = gifts > 0
	_event_count.text = str(gifts)
	_event_badge.reset_size()
	var letters: int = MailRules.unclaimed_count(state, Session.server_now())
	_mail_badge.visible = letters > 0
	_mail_count.text = str(letters)
	_mail_badge.reset_size()
	refresh_goal(state)
	_roll_up(before)


## Chấm ở ảnh thủ lĩnh, Túi và Xây khi có danh hiệu, món đồ hay công trình chưa xem (H03).
func _mark_new(state: IslandState) -> void:
	var done: bool = state.account.tutorial_done
	_mark(_title_mark, _leader, "ui.leader.title", done and not AchievementRules.new_titles(state).is_empty())
	_mark(_bag_mark, _bag_mark.get_parent() as Button, "ui.hud.side.bag", done and SeenItems.has_new_items(state))
	_mark(_build_mark, _build_mark.get_parent() as Button, "ui.hud.main.build",
			done and not SeenItems.unseen(BuildScreen.BUILDINGS, state, BuildRules.unlocked(state)).is_empty())


static func _mark(dot: Control, button: Button, caption: String, on: bool) -> void:
	dot.visible = on
	button.accessibility_name = I18n.t(caption) + (", " + I18n.t("ui.bag.new") if on else "")


## Chấm đỏ ở góc trên phải của [param host], nằm trên viền để không che hình.
static func _dot(host: Control, inset: float) -> Control:
	var dot: Control = Control.new()
	dot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	dot.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	dot.draw.connect(func() -> void:
		var at: Vector2 = Vector2(dot.size.x - inset, inset)
		dot.draw_circle(at, 11, Color.WHITE)
		dot.draw_circle(at, 8, Palette.DANGER))
	dot.hide()
	host.add_child(dot)
	return dot


## Thợ rảnh; có việc đang xây thì kèm giờ của việc xong sớm nhất.
func _refresh_builders() -> void:
	var state: IslandState = Session.state
	if state == null:
		return
	var now: int = Session.server_now()
	var left: int = 0
	for job: JobState in state.jobs:
		if job.is_construction() and job.end_at > now and not job.is_paused():
			left = job.seconds_left(now) if left == 0 else mini(left, job.seconds_left(now))
	if state.land_ends_at > now:
		left = state.land_ends_at - now if left == 0 else mini(left, state.land_ends_at - now)
	_builders.text = "%d/%d" % [state.free_builders(), state.account.builders_owned]
	if left == 0:
		_tick.stop()
	else:
		_builders.text += " · " + I18n.countdown(left)
		if not state.build_orders.is_empty():
			_builders.text += " · " + I18n.t("ui.queue.hud", {"n": str(state.build_orders.size())})
		if _tick.is_stopped():
			_tick.start(1.0)
	_fit_top()


## Màn hẹp hoặc chữ lớn: các tài nguyên đứng sát lại, còn thiếu chỗ nữa thì bớt số việc đang chờ,
## sau cùng rút gọn số tài nguyên, để nút Cài đặt không ra ngoài màn.
func _fit_top() -> void:
	_write_counts()
	_resources.add_theme_constant_override("separation", 20)
	_top.add_theme_constant_override("separation", 14)
	if _top_fits():
		return
	_resources.add_theme_constant_override("separation", 8)
	# Số việc đang chờ vẫn xem được khi chạm vào dải này.
	var parts: PackedStringArray = _builders.text.split(" · ")
	if parts.size() > 2 and not _top_fits():
		_builders.text = " · ".join(parts.slice(0, 2))
	if not _top_fits():
		_top.add_theme_constant_override("separation", 4)
	if not _top_fits():
		_write_counts(1000)
	if not _top_fits():
		_write_counts(1000, false)


func _write_counts(from: int = 10000, decimal: bool = true) -> void:
	_short_from = from
	_short_decimal = decimal
	for id: String in _balances:
		_write_count(id, _balances[id])


func _write_count(id: String, amount: int) -> void:
	_counts[id].text = I18n.compact(amount, _short_from, _short_decimal)


## Số tăng chạy từ số dư cũ lên số dư máy chủ vừa báo; số giảm thì đổi ngay.
func _roll_up(before: Dictionary[String, int]) -> void:
	if _roll != null:
		_roll.kill()
		_roll = null
	if Settings.reduced_motion:
		return
	for id: String in before:
		if _balances[id] <= before[id]:
			continue
		if _roll == null:
			_roll = create_tween().set_parallel()
		_write_count(id, before[id])
		_roll.tween_method(func(at: float) -> void: _write_count(id, roundi(lerpf(before[id], _balances[id], at))), 0.0, 1.0, ROLL_TIME)


## Đo thẳng từng phần vì hai dải nằm trong nút, nút chỉ biết bề rộng mới sau một lượt xếp.
func _top_fits() -> bool:
	var width: float = 0.0
	for part: Control in _top.get_children():
		var inner: Control = part.get_child(0) if part.get_child_count() > 0 and part.get_child(0) is PanelContainer else part
		width += inner.get_combined_minimum_size().x
	width += _top.get_theme_constant("separation") * (_top.get_child_count() - 1)
	# Thanh đã tràn thì tự rộng ra theo nội dung, nên phải so với chỗ của khung chứa.
	var room: float = size.x - _top.offset_left + _top.offset_right
	return width <= room or size.x <= 0.0


## Tên công trình phải nằm trọn trong vùng an toàn và không đè lên các dải nút.
func covers(point: Vector2, half_size: Vector2 = Vector2.ZERO) -> bool:
	# HUD lấp đầy SafeArea. Cảnh 3D vẫn tràn ra mép màn hình.
	if not get_global_rect().encloses(Rect2(point - half_size, half_size * 2.0)):
		return true
	if not is_visible_in_tree():
		return false
	var margin := half_size.max(Vector2(30, 12))
	for part: Control in _label_blockers:
		if part.visible and part.get_global_rect().grow_individual(margin.x, margin.y, margin.x, margin.y).has_point(point):
			return true
	return false


## Việc đáng làm nhất ngay lúc này; hết việc thì nhiệm vụ gần xong nhất. Gọi lại khi có công trình vừa đầy.
func refresh_goal(state: IslandState) -> void:
	var todo: Array[TodoRules.Item] = TodoRules.items(state, Session.server_now())
	var urgent: int = TodoRules.urgent_count(todo)
	# Một việc thì dòng chữ đã nói đủ; huy hiệu chỉ báo còn việc khác nữa.
	_badge.visible = urgent > 1
	_badge_text.text = str(urgent)
	_goal_icon.texture = QuestScreen.todo_icon(todo[0].kind) if urgent > 0 else Art.hud("quest")
	_goal_text.text = goal_text(todo[0], state) if urgent > 0 else _goal_line(state)


## Nút hẹp nên bước của Hành trình chỉ nêu việc phải làm; bước thứ mấy đã có trong màn Nhiệm vụ.
static func goal_text(item: TodoRules.Item, state: IslandState) -> String:
	return JourneyRules.goal(JourneyRules.current(state)) if item.kind == TodoRules.Kind.JOURNEY else TodoRules.title(item, state)


## Số tăng thì nảy một nhịp; lần đầu và khi giảm chỉ gán chữ.
func _count(id: String, amount: int) -> void:
	_counts[id].text = I18n.compact(amount)
	if amount > _balances.get(id, amount):
		Juice.bump(_cells[id])
	_balances[id] = amount


## Hàng vừa thu bay từ công trình về ô tài nguyên của nó (S20 §8).
func fly(id: String, from: Vector2, order: int) -> void:
	if Settings.reduced_motion or not is_visible_in_tree() or not _cells[id].visible:
		return
	var icon: TextureRect = UiKit.image(Art.resource_icon(id), FLIGHT_SIZE)
	icon.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(icon)
	icon.size = Vector2.ONE * FLIGHT_SIZE
	icon.global_position = from - icon.size / 2
	var goal: Vector2 = _cells[id].global_position + Vector2(FLIGHT_SIZE, _cells[id].size.y) / 2 - icon.size / 2
	var start: Vector2 = icon.global_position
	var bend: Vector2 = Vector2(start.x, goal.y).lerp(start, 0.25)
	var tween: Tween = icon.create_tween()
	tween.tween_interval(order * FLIGHT_STEP)
	tween.tween_method(func(at: float) -> void: icon.global_position = start.lerp(bend, at).lerp(bend.lerp(goal, at), at), 0.0, 1.0, FLIGHT_TIME).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	tween.tween_callback(Juice.bump.bind(_cells[id]))
	tween.tween_callback(icon.queue_free)


## Ẩn mục tiêu và điều hướng khi thẻ dưới đang mở.
func set_bottom_visible(on: bool) -> void:
	var done: bool = Session.state != null and Session.state.account.tutorial_done
	_nav.visible = on and done
	_goal.visible = on and done
	controls_arranged.emit()


func _goal_line(state: IslandState) -> String:
	var step: Catalog.JourneyStep = JourneyRules.current(state)
	if step != null:
		return JourneyRules.goal(step)
	for tab: String in ["main", "daily"]:
		var list: Array[Catalog.Quest] = QuestRules.visible(tab, state)
		if not list.is_empty():
			return quest_name(list[0])
	return I18n.t("ui.quest.title")


static func quest_name(quest: Catalog.Quest) -> String:
	var name: String = I18n.name_of(quest.name)
	return name if not name.is_empty() else I18n.t("ui.quest.trig." + quest.event, {"n": I18n.number(quest.threshold)})


func _build_top() -> void:
	var line: HBoxContainer = UiKit.row(14)
	line.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	line.offset_left = 16
	line.offset_right = -20
	line.offset_top = 12
	_top = line
	var leader: HBoxContainer = UiKit.row(10)
	_portrait = UiKit.image(null, 60)
	var ring: Control = _ringed(_portrait)
	_xp = Control.new()
	_xp.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_xp.draw.connect(_draw_xp)
	ring.add_child(_xp)
	leader.add_child(ring)
	var names: VBoxContainer = UiKit.column(-6)
	_name = UiKit.label("", "SceneLabel")
	_level = UiKit.label("", "SceneLabel")
	UiKit.sized(_level, 19)
	names.add_child(_name)
	names.add_child(_level)
	names.alignment = BoxContainer.ALIGNMENT_CENTER
	leader.add_child(names)
	# Cả cụm ảnh và tên là một vùng chạm mở hồ sơ thủ lĩnh.
	var corner: MarginContainer = MarginContainer.new()
	corner.add_child(leader)
	_leader = UiKit.button("", Router.open.bind("leader"), "GhostButton")
	_leader.custom_minimum_size = Vector2(68, 68)
	_leader.accessibility_name = I18n.t("ui.leader.title")
	corner.add_child(_leader)
	_title_mark = _dot(ring, 5)
	# Đóng màn con thì thanh trên hiện lại, lúc đó đồ mới có thể đã xem.
	visibility_changed.connect(func() -> void:
		if visible and Session.state != null:
			_mark_new(Session.state))
	line.add_child(corner)
	line.add_child(UiKit.spacer())
	var cells: HBoxContainer = UiKit.row(20)
	for id: String in RESOURCES:
		var cell: HBoxContainer = UiKit.row(6)
		cell.add_child(UiKit.image(Art.resource_icon(id), 34))
		_counts[id] = UiKit.label("", "NumberLabel")
		cell.add_child(_counts[id])
		cell.tooltip_text = I18n.t("res." + id)
		_cells[id] = cell
		cells.add_child(cell)
	_resources = cells
	var strip: PanelContainer = _strip(cells)
	var ledger: Button = UiKit.button("", Router.open.bind("ledger"), "GhostButton")
	ledger.accessibility_name = I18n.t("ui.ledger.title")
	_wrap(ledger, strip)
	line.add_child(ledger)
	_builders = UiKit.label("", "NumberLabel")
	_builder_strip = UiKit.button("", _open_queue, "GhostButton")
	_builder_strip.accessibility_name = I18n.t("ui.queue.title")
	var crew: HBoxContainer = UiKit.row(6)
	crew.add_child(UiKit.image(Art.hud("build"), 34))
	crew.add_child(_builders)
	_wrap(_builder_strip, _strip(crew))
	line.add_child(_builder_strip)
	line.add_child(UiKit.spacer())
	_settings = UiKit.round_button(Art.hud("settings"), I18n.t("ui.hud.side.settings"), Router.open.bind("settings"), 80)
	# Ô chứa rộng bằng cột bên dưới để mọi nút tròn thẳng một trục.
	_settings_slot = CenterContainer.new()
	_settings_slot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_settings_slot.add_child(_settings)
	line.add_child(_settings_slot)
	add_child(line)


func _build_goal() -> void:
	_goal = UiKit.button("", Router.open.bind("quests"), "TabButton")
	_goal.custom_minimum_size = Vector2(460, 70) * Settings.text_scale
	_goal.accessibility_name = I18n.t("ui.hud.side.quest")
	var line: HBoxContainer = UiKit.row(12)
	UiKit.fill(line)
	line.offset_left = 16
	line.offset_right = -16
	line.offset_bottom = -5
	_goal_icon = UiKit.image(Art.hud("quest"), 50)
	line.add_child(_goal_icon)
	_goal_text = UiKit.label("", "NumberLabel")
	_goal_text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_goal_text.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	_goal_text.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_goal_text.max_lines_visible = 2
	_goal_text.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_goal_text.add_theme_constant_override("line_spacing", -4)
	UiKit.sized(_goal_text, 22)
	line.add_child(_goal_text)
	_badge_text = _badge_label()
	_badge = _badge_panel(_badge_text)
	line.add_child(_badge)
	_goal.add_child(line)
	_goal.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_LEFT)
	_goal.position += Vector2(16, -24)
	add_child(_goal)


## Túi, thư và Sách rồng dọc cạnh phải, dưới nút cài đặt.
func _build_side() -> void:
	_side = UiKit.column(12)
	_bag_mark = _dot(_side_button("bag").get_child(0) as Control, 11)
	var mail: Control = _side_button("mail")
	_mail_count = _badge_label()
	_mail_badge = _badge_panel(_mail_count)
	_mail_badge.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	_mail_badge.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	mail.get_child(0).add_child(_mail_badge)
	_codex = _side_button("codex")
	# Dưới ảnh thủ lĩnh, vì cột phải đã đầy tới nút Xây.
	_event = _round("event", Art.event("weekend"))
	_event.position = Vector2(16, 104)
	_event_count = _badge_label()
	_event_badge = _badge_panel(_event_count)
	_event_badge.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	_event_badge.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	_event.get_child(0).add_child(_event_badge)
	add_child(_event)
	_side.set_anchors_and_offsets_preset(Control.PRESET_TOP_RIGHT)
	_side.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	# Cùng trục với nút Xây ở góc dưới.
	_side.custom_minimum_size.x = 100
	_side.offset_left = -20
	_side.offset_right = -20
	_side.offset_top = 104
	add_child(_side)


func _side_button(id: String) -> Control:
	var stack: Control = _round(id, Art.hud(id))
	_side.add_child(stack)
	return stack


static func _round(id: String, icon: Texture2D) -> Control:
	var caption: String = I18n.t("ui.hud.side." + id)
	var stack: VBoxContainer = UiKit.column(-1)
	stack.add_child(UiKit.round_button(icon, caption, Router.open.bind(id), 80))
	var text: Label = UiKit.label(caption, "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	UiKit.sized(text, 19)
	stack.add_child(text)
	return stack


## Vòng chạy từ đỉnh theo chiều kim đồng hồ. Lên cấp thì vòng về đầu nên gán thẳng.
func _fill_xp(share: float) -> void:
	if is_equal_approx(share, _xp_share):
		return
	var from: float = _xp_share
	_xp_share = share
	if Settings.reduced_motion or share < from:
		_xp.queue_redraw()
		return
	_xp.create_tween().tween_method(func(at: float) -> void:
		_xp_share = at
		_xp.queue_redraw(), from, share, ROLL_TIME)


func _draw_xp() -> void:
	if _xp_share > 0.0:
		_xp.draw_arc(_xp.size / 2, _xp.size.x / 2 + 2, -PI / 2, -PI / 2 + TAU * _xp_share, 48, Palette.HONEY, 5.0, true)


## Vòng gỗ quanh ảnh thủ lĩnh.
static func _ringed(portrait: TextureRect) -> Control:
	var ring: PanelContainer = PanelContainer.new()
	var frame: StyleBoxFlat = StyleBoxFlat.new()
	frame.bg_color = Palette.PANEL
	frame.border_color = Palette.WOOD
	frame.set_border_width_all(4)
	frame.border_width_bottom = 6
	frame.set_corner_radius_all(36)
	frame.set_content_margin_all(4)
	frame.content_margin_bottom = 6
	ring.add_theme_stylebox_override("panel", frame)
	ring.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	ring.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ring.add_child(portrait)
	return ring


static func _badge_label() -> Label:
	var text: Label = UiKit.label("", "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	text.add_theme_constant_override("outline_size", 0)
	return text


static func _badge_panel(text: Label) -> PanelContainer:
	var badge: PanelContainer = UiKit.panel("BadgePanel", text)
	badge.custom_minimum_size.x = 30
	badge.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	badge.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return badge


func _nav_button(icon: String, caption_key: String, screen: String) -> Control:
	var stack: VBoxContainer = UiKit.column(2)
	stack.add_child(UiKit.round_button(Art.hud(icon), I18n.t(caption_key), Router.open.bind(screen), 100))
	stack.add_child(UiKit.label(I18n.t(caption_key), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER))
	_nav.add_child(stack)
	return stack


## Biến một dải thành vùng chạm cao 68 px mà dải vẫn giữ cỡ.
static func _wrap(area: Button, strip: PanelContainer) -> void:
	area.custom_minimum_size = Vector2(0, 68)
	area.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	strip.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	strip.grow_horizontal = Control.GROW_DIRECTION_BOTH
	strip.grow_vertical = Control.GROW_DIRECTION_BOTH
	strip.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var fit: Callable = func() -> void: area.custom_minimum_size.x = strip.get_combined_minimum_size().x
	strip.minimum_size_changed.connect(fit)
	area.ready.connect(fit)
	area.add_child(strip)


static func _open_queue() -> void:
	if BuildRules.has_queue(Session.state):
		Router.open("queue")


static func _strip(content: Control) -> PanelContainer:
	var strip: PanelContainer = UiKit.panel("StripPanel", content)
	strip.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	strip.custom_minimum_size.y = 52
	return strip

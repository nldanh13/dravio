class_name PveScreen
extends GameWindow
## Bản đồ ải (S40): bức tranh quần đảo chiếm trọn cửa sổ. Thẻ của ải đang chọn nổi ở phía đối diện để không che ải đó:
## đánh ai, được gì, và nút vào trận. Chạm ra biển thì thẻ ẩn đi để xem cả bản đồ.

const CARD_WIDTH: float = 420.0
const CARD_EDGE: float = 14.0
## Năm ô quà vừa một hàng của thẻ.
const GIFT: float = 64.0

var _stage: PveCatalog.Stage
var _open: bool = true
var _field: Control
var _scroll: ScrollContainer
var _map: StageMap
var _panel: PanelContainer
var _info: VBoxContainer
## Chỗ đang xem trên bản đồ; âm nghĩa là chưa xem, sẽ đưa ải đang chọn vào giữa phần trống.
var _seen: Vector2 = -Vector2.ONE


func _init() -> void:
	super("ui.pve.title")
	broad = true


func _render(state: IslandState) -> void:
	if _scroll != null:
		_seen = Vector2(_scroll.scroll_horizontal, _scroll.scroll_vertical)
	UiKit.clear(body)
	if _stage == null:
		_stage = PveRules.next_stage(state)
		for stage: PveCatalog.Stage in PveCatalog.p1().stages:
			if stage.number == args.get("stage", 0):
				_stage = stage
	_field = Control.new()
	_field.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_field.clip_contents = true
	_scroll = ScrollContainer.new()
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	_scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	_scroll.scroll_deadzone = 12
	UiKit.fill(_scroll)
	_map = StageMap.new(state, _stage if _open else null)
	_map.chosen.connect(_choose)
	_map.missed.connect(_hide_card)
	UiKit.pass_drags(_map)
	_scroll.add_child(_map)
	_field.add_child(_scroll)
	_panel = _card(state)
	_panel.visible = _open
	_field.add_child(_panel)
	_field.resized.connect(_arrange)
	_panel.minimum_size_changed.connect(_place_card)
	_info.minimum_size_changed.connect(_place_card)
	body.add_child(_field)


func _choose(stage: PveCatalog.Stage) -> void:
	_stage = stage
	_open = true
	render()


func _hide_card() -> void:
	if _open:
		_open = false
		render()


func _arrange() -> void:
	_map.fit(_field.size)
	_place_card()
	_look.call_deferred(_scroll)


## Thẻ đứng ở phía đối diện ải đang chọn, cao vừa nội dung.
func _place_card() -> void:
	var least: Vector2 = _panel.get_combined_minimum_size()
	var room: Vector2 = _field.size - Vector2.ONE * CARD_EDGE * 2.0
	_panel.size = Vector2(maxf(CARD_WIDTH, least.x), clampf(least.y + _info.get_combined_minimum_size().y, least.y, maxf(least.y, room.y)))
	_panel.position = Vector2(CARD_EDGE if _is_right() else _field.size.x - CARD_EDGE - _panel.size.x, CARD_EDGE)


func _is_right() -> bool:
	return StageMap.SPOTS[_stage.number - 1].x > 800.0


## Bản đồ rộng hơn khung: lần đầu đưa ải vào giữa phần trống, các lần sau chỉ dịch vừa đủ để thấy ải.
func _look(scroll: ScrollContainer) -> void:
	if not is_instance_valid(scroll) or scroll != _scroll:
		return
	var free: Rect2 = Rect2(Vector2.ZERO, _field.size)
	if _open:
		free.size.x -= _panel.size.x + CARD_EDGE
		if _is_right():
			free.position.x = _panel.size.x + CARD_EDGE
	var spot: Vector2 = _map.spot(_stage.number - 1)
	var offset: Vector2 = spot - free.get_center()
	if _seen.x >= 0.0:
		var near: Rect2 = free.grow_individual(-StageNode.AREA.x, -StageNode.AREA.y, -StageNode.AREA.x, -StageNode.AREA.y)
		offset = _seen if not _open else spot - (spot - _seen).clamp(near.position, near.end)
	_scroll.scroll_horizontal = roundi(offset.x)
	_scroll.scroll_vertical = roundi(offset.y)


func _card(state: IslandState) -> PanelContainer:
	var now: int = Session.server_now()
	var card: VBoxContainer = UiKit.column(8)
	var claimed: bool = state.pve.first_wins.has(_stage.id)
	var lock: String = PveRules.lock_text(_stage, state)
	var info: VBoxContainer = UiKit.column(8)
	_info = info
	var head: HBoxContainer = UiKit.row(8)
	var names: VBoxContainer = UiKit.column(2)
	names.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	names.add_child(UiKit.paragraph(_stage.title(), "HeadingLabel", 230))
	names.add_child(UiKit.paragraph(I18n.t("ui.pve.suggest", {"lv": str(_stage.level), "n": str(_stage.team)}), "SoftLabel", 230))
	head.add_child(names)
	# Mũi tên chỉ về mép mà thẻ sẽ rút vào, để không lẫn với nút đóng cửa sổ.
	var aside: Button = UiKit.glyph_button("back" if _is_right() else "next", "ui.pve.whole_map", _hide_card)
	aside.size_flags_vertical = Control.SIZE_SHRINK_BEGIN
	head.add_child(aside)
	info.add_child(head)
	# Lời dạy chỉ có ích trước lần thắng đầu của một ải đánh được ngay, và nhường chỗ khi đã có đội cũ để đánh nhanh.
	var young: String = PveRules.age_text(state)
	if lock.is_empty() and young.is_empty() and not claimed and not PveRules.can_quick(_stage, state):
		info.add_child(UiKit.paragraph(I18n.t("ui.arena.desc." + _stage.id), "SoftLabel", 280))
	var foes: HFlowContainer = HFlowContainer.new()
	foes.add_theme_constant_override("h_separation", 6 if _stage.foes.size() < 5 else 2)
	for foe: PveCatalog.Foe in _stage.foes:
		foes.add_child(_foe(foe, 64 if _stage.foes.size() > 3 else 76))
	info.add_child(foes)
	var gains: VBoxContainer = UiKit.column(6)
	gains.add_child(UiKit.label(I18n.t("ui.pve.repeat_left", {"n": str(state.pve.repeat_left(now))}) if claimed else I18n.t("ui.pve.first_win"), "NumberLabel"))
	gains.add_child(UiKit.reward_flow(_stage.repeat_win if claimed else _stage.first_win, GIFT))
	info.add_child(gains)
	card.add_child(UiKit.scroll(info))
	if not lock.is_empty():
		card.add_child(UiKit.label(lock, "ErrorLabel"))
	elif not young.is_empty():
		card.add_child(UiKit.paragraph(young, "ErrorLabel", 280))
	elif PveRules.can_quick(_stage, state):
		var missing: int = PveRules.quick_missing(state, now)
		var quick: Button = UiKit.button(I18n.t("ui.pve.quick") if missing == 0 else I18n.t("ui.pve.quick_missing", {"n": str(missing)}),
			_fight_again if missing == 0 else _prepare)
		quick.disabled = Session.is_busy()
		card.add_child(WriteLock.guard(quick) if missing == 0 else quick)
	var actions: HBoxContainer = UiKit.row()
	var history: Button = UiKit.glyph_button("clock", "ui.pve.history", Router.open.bind("pve_history"))
	history.custom_minimum_size.x = 72
	actions.add_child(history)
	var prepare: Button = UiKit.button(I18n.t("ui.pve.prepare"), _prepare, "PrimaryButton")
	prepare.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	prepare.disabled = not lock.is_empty()
	actions.add_child(prepare)
	card.add_child(actions)
	return UiKit.panel("CardPanel", card)


func _prepare() -> void:
	PvePrepScreen.open_for(_stage.id)


func _fight_again() -> void:
	if Session.send(PveRules.RESOLVE, _stage.id, PveRules.payload(_stage, Session.state.pve.last_lineup, Session.state.pve.tactics)):
		render()


## Chân dung kẻ địch với dấu nguyên tố ở góc; chạm thì hiện tên và cấp.
static func _foe(foe: PveCatalog.Foe, side: float) -> Button:
	var node: Button = UiKit.button("", func() -> void: pass, "GhostButton")
	node.custom_minimum_size = Vector2(side, maxf(side, 64))
	node.add_child(EnemyPortrait.new(foe.enemy, side))
	var sign: TextureRect = UiKit.image(Art.element(foe.enemy.element), 26)
	node.add_child(sign)
	sign.position = Vector2(side - 26, side - 24)
	node.accessibility_name = "%s · %s" % [foe.enemy.title(), I18n.t("ui.hud.level", {"n": str(foe.level)})]
	node.pressed.connect(func() -> void: Hint.above(node, node.accessibility_name))
	return node


static func foe_chip(foe: PveCatalog.Foe, side: float = 84.0, variation: String = "NumberLabel") -> Control:
	var chip: VBoxContainer = UiKit.column(-2)
	chip.add_child(EnemyPortrait.new(foe.enemy, side))
	var line: HBoxContainer = UiKit.row(4)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(UiKit.image(Art.element(foe.enemy.element), 26))
	line.add_child(UiKit.label(I18n.t("ui.arena.level", {"n": str(foe.level)}), variation))
	chip.add_child(line)
	chip.tooltip_text = foe.enemy.title()
	return chip

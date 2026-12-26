class_name BattleScreen
extends Control
## Phát lại trận (S42) rồi mở kết quả. Toàn bộ diễn biến lấy từ nhật ký máy chủ; Bỏ qua luôn dùng được ngay.

const SPEEDS: Array[int] = [1, 2, 4]
## Đòn bắt đầu trước lúc trúng chừng này nhịp.
const LEAD: int = 5
## Camera hạ vào khung trước nhịp đầu tiên.
const OPENING_SECONDS: float = 0.7
## Khoảng chờ sau cú cuối trước khi hiện kết quả.
const WIN_SECONDS: float = 1.2
const LOSS_SECONDS: float = 0.7
const TAG_SECONDS: float = 0.9
const NAME_SECONDS: float = 2.0
## Phần trên và dưới màn hình dành cho HUD, camera không đặt đơn vị vào đó.
const HUD_TOP: float = 92.0
const HUD_BOTTOM: float = 96.0
const SIDE_MARGIN: float = 24.0
const SIGN_SIZE: int = 28
const SIGN_OFFSET := Vector2(-16, -7)
const BAR_GAP: float = 4.0
const FACE_MARGIN: float = 28.0
## Các chỗ thử lần lượt cho một số nổi, tính từ giữa thân, tới khi không đè số khác.
const NOTE_SPOTS: Array[Vector2] = [
	Vector2(0, 8), Vector2(64, -4), Vector2(-64, -4), Vector2(0, -44), Vector2(0, 54), Vector2(76, -50), Vector2(-76, -50), Vector2(76, 44), Vector2(-76, 44),
]

static var _requested: BattleState
static var _requested_archive: bool
static var _requested_title: String = ""

var _battle: BattleState
var _archived: bool
var _title: String = ""
var _replay: BattleReplay
var _arena: BattleArena
var _time: float = 0.0
var _tick: int = 0
var _delay: float = 0.0
## Vị trí đọc danh sách lượt ra đòn: đã chuẩn bị, đã báo trước, đã trúng.
var _ahead: int = 0
var _warned: int = 0
var _landed: int = 0
var _ending: Tween
var _overlay: Control
var _bars: Array[HealthBar] = []
var _bar_offsets: PackedVector2Array = []
var _cards: Array[HealthBar] = []
var _tags: Dictionary[int, Label] = {}
var _notes: Array[BattleNote] = []
var _timer: Label
var _foes: HealthBar
var _warning: PanelContainer
var _speed: Button
var _controls: Control
var _result: BattleResult


## [param archived] là trận xem lại từ lịch sử. [param title] thay tên ải khi trận không phải một ải, như bão đảo.
static func play(battle: BattleState, archived: bool = false, title: String = "") -> void:
	_requested = battle
	_requested_title = title
	_requested_archive = archived
	Router.open("battle")


static func clock(seconds: int) -> String:
	return "%d:%02d" % [seconds / 60, seconds % 60]


func _init() -> void:
	_battle = _requested
	_archived = _requested_archive
	_title = _requested_title


func _ready() -> void:
	UiKit.fill(self)
	mouse_filter = Control.MOUSE_FILTER_STOP
	# Tween của camera và đơn vị chạy sau _process. Đặt thanh máu và tên chiêu sát lúc vẽ.
	RenderingServer.frame_pre_draw.connect(_follow)
	I18n.language_changed.connect(_on_language)
	_start()


## Nút Back của máy: đang đánh thì là Bỏ qua, có kết quả thì đóng màn.
func on_back() -> bool:
	if _result != null:
		return false
	_finish()
	return true


func _stage_title() -> String:
	if not _title.is_empty():
		return _title
	return _replay.stage.title() if _replay.stage != null else ""


func _start() -> void:
	if _result != null:
		_result.queue_free()
		_result = null
	if _arena != null:
		_arena.queue_free()
	_replay = BattleReplay.new(_battle)
	_arena = BattleArena.new(_replay)
	add_child(_arena)
	_arena.camera.make_current()
	_time = 0.0
	_tick = 0
	_ahead = 0
	_warned = 0
	_landed = 0
	if _ending != null:
		_ending.kill()
		_ending = null
	_build()
	_frame()
	_delay = 0.0
	if not Settings.reduced_motion:
		_delay = OPENING_SECONDS
		_arena.open(OPENING_SECONDS)
	AudioManager.play_battle()
	AudioManager.play(AudioManager.Cue.BATTLE_START)
	set_process(true)


func _process(delta: float) -> void:
	if _delay > 0.0:
		_delay -= delta
		return
	if _ending != null:
		return
	_time += delta * BattleReplay.TICKS_PER_SECOND * Settings.battle_speed
	var next: int = mini(int(_time), _replay.end_tick())
	if next == _tick:
		return
	_tick = next
	_warn()
	_anticipate()
	_land(_replay.advance(_tick))
	_refresh()
	if _tick >= _replay.end_tick():
		_end()


## Trùm sắp ra chiêu: báo trước đúng khoảng thời gian trong dữ liệu ải.
func _warn() -> void:
	while _warned < _replay.moves.size():
		var move: BattleReplay.Move = _replay.moves[_warned]
		if move.phase != null:
			if move.tick - ceili(move.phase.telegraph * BattleReplay.TICKS_PER_SECOND) > _tick:
				return
			var seconds: float = maxf(0.0, (move.tick - _tick) * _tick_seconds())
			_arena.warn(move, maxf(seconds, 0.1))
			_announce(I18n.t("ui.battle.phase." + move.phase.action, {"name": _foe_name(move.actor)}), maxf(seconds, 1.0))
			AudioManager.play(AudioManager.Cue.SKILL)
		_warned += 1


func _anticipate() -> void:
	while _ahead < _replay.moves.size() and _replay.moves[_ahead].tick <= _tick + LEAD:
		var move: BattleReplay.Move = _replay.moves[_ahead]
		_ahead += 1
		if _replay.hp[move.actor] == 0:
			continue
		_arena.prepare(move, maxf(0.05, (move.tick - _tick) * _tick_seconds()), _is_crit(move), _crowd(_ahead - 1))
		var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
		if skill != null:
			_tag(move.actor, I18n.name_of(skill.name), TAG_SECONDS)


func _is_crit(move: BattleReplay.Move) -> bool:
	for event: BattleState.Event in _battle.events:
		if event.tick == move.tick and event.crit and _replay.actor_of(event) == move.actor:
			return true
	return false


## Bao nhiêu kỹ năng ra cùng nhịp với lượt thứ [param index].
func _crowd(index: int) -> int:
	var tick: int = _replay.moves[index].tick
	var count: int = 0
	for step: int in [-1, 1] as Array[int]:
		var i: int = index if step < 0 else index + 1
		while i >= 0 and i < _replay.moves.size() and _replay.moves[i].tick == tick:
			count += 0 if _replay.moves[i].skill_id.is_empty() else 1
			i += step
	return count


func _land(events: Array[BattleState.Event]) -> void:
	var seconds: float = 4 * _tick_seconds()
	while _landed < _replay.moves.size() and _replay.moves[_landed].tick <= _tick:
		var move: BattleReplay.Move = _replay.moves[_landed]
		_landed += 1
		_arena.land(move, maxf(0.18, seconds), _crowd(_landed - 1))
	for event: BattleState.Event in events:
		_arena.react(_replay.actor_of(event), _replay.target_of(event), event, seconds)
		var cue: int = AudioManager.battle_cue(event)
		if cue >= 0:
			AudioManager.play(cue as AudioManager.Cue)
	for note: BattleReplay.Note in _replay.notes(events):
		_float(note)


static func _tick_seconds() -> float:
	return 1.0 / (BattleReplay.TICKS_PER_SECOND * Settings.battle_speed)


## Bên thắng nhảy mừng rồi mới hiện kết quả. Bỏ qua vẫn dùng được trong lúc này.
func _end() -> void:
	if not _battle.timeout:
		for unit: int in _replay.hp.size():
			if _replay.hp[unit] > 0 and (unit < _replay.team_size) == _battle.win:
				_arena.actors[unit].cheer()
	_ending = create_tween()
	_ending.tween_interval(WIN_SECONDS if _battle.win else LOSS_SECONDS)
	_ending.tween_callback(_finish)


func _finish() -> void:
	if _result != null:
		return
	set_process(false)
	if _ending != null:
		_ending.kill()
	AudioManager.play_island()
	_controls.hide()
	_overlay.hide()
	_result = BattleResult.new(_battle, _archived)
	_result.replay_requested.connect(_start)
	add_child(_result)
	if not _archived:
		AudioManager.play(AudioManager.Cue.WIN if _battle.win else AudioManager.Cue.LOSS)


# ── Lớp chữ trên sân ────────────────────────────────────────────────────────

func _build() -> void:
	if _controls != null:
		_controls.queue_free()
		_overlay.queue_free()
	_overlay = Control.new()
	_overlay.mouse_filter = Control.MOUSE_FILTER_IGNORE
	UiKit.fill(_overlay)
	add_child(_overlay)
	_bars.clear()
	_bar_offsets.clear()
	_tags.clear()
	_notes.clear()
	for unit: int in _replay.hp.size():
		var bar: HealthBar = HealthBar.new(Vector2(104, 15), unit >= _replay.team_size)
		# Dấu nguyên tố ở đầu thanh, để biết ai khắc ai mà không phải nhớ hình.
		var sign: TextureRect = UiKit.image(Art.element(_arena.actors[unit].element), SIGN_SIZE)
		bar.add_child(sign)
		sign.position = SIGN_OFFSET
		_overlay.add_child(bar)
		_bars.append(bar)
		_bar_offsets.append(Vector2.ZERO)
	_controls = SafeArea.new()
	UiKit.fill(_controls)
	_controls.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_controls)
	# Đổi bên tai thỏ có thể chỉ dời vùng an toàn mà không đổi kích thước.
	_controls.item_rect_changed.connect(_frame)
	_build_top()
	_build_team()
	_refresh()


func _build_top() -> void:
	var line: HBoxContainer = UiKit.row(14)
	line.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	line.offset_left = 20
	line.offset_right = -20
	line.offset_top = 14
	var title: Label = UiKit.trimmed(UiKit.label(_stage_title(), "NumberLabel"), 0)
	line.add_child(UiKit.panel("StripPanel", title))
	line.add_child(UiKit.spacer())
	var state: HBoxContainer = UiKit.row(14)
	_timer = UiKit.label("", "NumberLabel")
	_timer.custom_minimum_size.x = 56
	_foes = HealthBar.new(Vector2(250, 32), true, " ")
	state.add_child(_timer)
	state.add_child(_foes)
	line.add_child(UiKit.panel("StripPanel", state))
	line.add_child(UiKit.spacer())
	# Một nút đổi vòng 1×, 2×, 4× thay cho ba nút.
	_speed = UiKit.button("", func() -> void: _set_speed(SPEEDS[(SPEEDS.find(Settings.battle_speed) + 1) % SPEEDS.size()]), "TabButton")
	_speed.custom_minimum_size.x = 84
	line.add_child(_speed)
	line.add_child(UiKit.button(I18n.t("ui.replay.skip"), _finish))
	_controls.add_child(line)
	_controls.resized.connect(_fit_title.bind(title, line))
	_fit_title.call_deferred(title, line)
	_warning = UiKit.panel("StripPanel", UiKit.label("", "ErrorLabel", HORIZONTAL_ALIGNMENT_CENTER))
	_warning.set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	_warning.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_warning.offset_top = HUD_TOP
	_warning.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_warning.hide()
	_controls.add_child(_warning)


## Tên màn dài thì cắt bớt đúng phần không còn chỗ, để nút Bỏ qua không bị đẩy ra mép.
func _fit_title(title: Label, line: Control) -> void:
	var whole: float = title.get_theme_font("font").get_string_size(title.text, HORIZONTAL_ALIGNMENT_LEFT, -1, title.get_theme_font_size("font_size")).x
	title.custom_minimum_size.x = 0.0
	var room: float = _controls.size.x - line.offset_left + line.offset_right - line.get_combined_minimum_size().x
	title.custom_minimum_size.x = clampf(room, 0.0, ceilf(whole) + 1.0)


func _build_team() -> void:
	var line: HBoxContainer = UiKit.row(12)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	line.grow_vertical = Control.GROW_DIRECTION_BEGIN
	line.offset_bottom = -14
	_cards.clear()
	for unit: int in _battle.team.size():
		var id: String = _battle.team[unit]
		var portrait: BattleState.Portrait = _battle.portraits.get(id, BattleState.Portrait.new())
		var card: HBoxContainer = UiKit.row(8)
		card.add_child(UiKit.sticker(UiKit.image(Art.species(portrait.species_id), 56)))
		var info: VBoxContainer = UiKit.column(2)
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var name: Label = UiKit.label(I18n.name_of(portrait.name), "NumberLabel")
		name.add_theme_font_size_override("font_size", 20)
		name.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
		info.add_child(name)
		var bar: HealthBar = HealthBar.new(Vector2(0, 18))
		info.add_child(bar)
		_cards.append(bar)
		card.add_child(info)
		var panel: PanelContainer = UiKit.panel("StripPanel", card)
		# Chia đều bề ngang an toàn. Giữ chân dung 56, thu phần tên và HP khi đủ năm rồng.
		panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		panel.custom_maximum_size.x = 246.0  # Chân dung 56, cách 8, HP 150 và hai lề 16.
		panel.propagate_maximum_size = false
		panel.mouse_filter = Control.MOUSE_FILTER_STOP
		panel.gui_input.connect(_on_card.bind(unit, I18n.name_of(portrait.name)))
		line.add_child(panel)
	_controls.add_child(line)


func _refresh() -> void:
	_timer.text = clock(_tick / BattleReplay.TICKS_PER_SECOND)
	var left: int = 0
	var most: int = 0
	for unit: int in range(_replay.team_size, _replay.hp.size()):
		left += _replay.hp[unit]
		most += _replay.hp_max[unit]
	_foes.set_ratio(float(left) / maxi(1, most))
	_foes.set_text("%s %d/%d" % [I18n.t("ui.prep.enemies"), _replay.foes_standing(), _replay.foe_count()])
	_speed.text = "%d×" % Settings.battle_speed
	_speed.accessibility_name = _speed.text
	for unit: int in _bars.size():
		var ratio: float = float(_replay.hp[unit]) / maxi(1, _replay.hp_max[unit])
		_bars[unit].set_ratio(ratio)
		_bars[unit].visible = ratio > 0.0
		if unit < _cards.size():
			_cards[unit].set_ratio(ratio)
			_mark_down(unit, ratio <= 0.0)


## Rồng gục: thẻ xám và dấu ✕ trên chân dung.
func _mark_down(unit: int, down: bool) -> void:
	var card: Control = _cards[unit].get_parent().get_parent()
	card.modulate.a = 0.5 if down else 1.0
	var portrait: Control = card.get_child(0)
	if down and portrait.get_child_count() == 0:
		var cross: Label = UiKit.label("✕", "ErrorLabel", HORIZONTAL_ALIGNMENT_CENTER)
		cross.add_theme_font_size_override("font_size", 44)
		cross.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		UiKit.fill(cross)
		portrait.add_child(cross)


## Chừa HUD trong vùng an toàn. Camera vẫn chiếu lên toàn bộ màn hình.
func _frame() -> void:
	if _result != null or size.x <= 0.0 or size.y <= 0.0:
		return
	# Chừa chỗ cho cả biểu tượng nhô lên trên và chiều cao thật của thanh theo theme.
	var band := float(SIGN_SIZE)
	for bar: HealthBar in _bars:
		band = maxf(band, bar.size.y - SIGN_OFFSET.y)
	var free := _controls.get_rect().grow_individual(-SIDE_MARGIN, -HUD_TOP - band - BAR_GAP, -SIDE_MARGIN, -HUD_BOTTOM)
	if not free.has_area():
		return
	_arena.frame(size.x / size.y, Rect2(free.position / size, free.size / size))
	_place_bars()
	_follow()


## Dời thanh che mặt đồng đội hoặc đè thanh khác. Giữ độ lệch giữa các lần
## đổi khung, để thanh không nhảy qua lại khi rồng lao tới hay hít thở.
func _place_bars() -> void:
	var safe := _controls.get_rect()
	_bar_offsets.fill(Vector2.ZERO)
	for unit: int in _replay.team_size:
		var at := _above(unit)
		var origin := at.x
		var half := _bars[unit].size.x * 0.5
		var left := half - SIGN_OFFSET.x
		var bottom := maxf(_bars[unit].size.y, SIGN_SIZE + SIGN_OFFSET.y)
		for other: int in _replay.team_size:
			var ally := _arena.actors[other]
			if ally.position.z >= _arena.actors[unit].position.z:
				continue
			var face := _on_screen(ally.mouth())
			if face.y < at.y + SIGN_OFFSET.y - FACE_MARGIN or face.y > at.y + bottom + FACE_MARGIN:
				continue
			if face.x < origin:
				at.x = maxf(at.x, face.x + FACE_MARGIN + left)
			else:
				# Mắt nằm phía sau đầu mõm, nhất là Vũ long có mào dài.
				var cheek := _on_screen(ally.center().lerp(ally.mouth(), 0.5))
				at.x = minf(at.x, cheek.x - FACE_MARGIN - half)
		at.x = clampf(at.x, origin - half, origin + left)
		_bar_offsets[unit].x = clampf(at.x, safe.position.x + left, safe.end.x - half) - origin
	_space_bars(safe.grow_individual(0, -HUD_TOP, 0, -HUD_BOTTOM))


## Biểu tượng nhô ra ngoài thanh. Tách theo hướng ngắn nhất, không hạ thanh xuống đầu rồng.
func _space_bars(safe: Rect2) -> void:
	var occupied: Array[Rect2] = []
	for unit: int in _bars.size():
		var bar_size := _bars[unit].size
		var corner := _above(unit) - Vector2(bar_size.x * 0.5, 0)
		var area := Rect2(corner, bar_size).merge(Rect2(corner + SIGN_OFFSET, Vector2.ONE * SIGN_SIZE))
		for previous: Rect2 in occupied:
			if not area.intersects(previous):
				continue
			var side := area
			side.position.x = previous.end.x if area.position.x >= previous.position.x else previous.position.x - area.size.x
			var above := area
			above.position.y = previous.position.y - area.size.y
			var nearer := area.position.y - above.position.y < absf(area.position.x - side.position.x)
			if safe.encloses(above) and (nearer or not safe.encloses(side)):
				side = above
			if safe.encloses(side):
				_bar_offsets[unit] += side.position - area.position
				area = side
		occupied.append(area.grow(BAR_GAP))


func _above(unit: int) -> Vector2:
	var actor: BattleActor = _arena.actors[unit]
	# Camera nhìn xuống dọc -Z. Đỉnh phía xa của hộp bao có thể cao hơn đầu trên ảnh.
	var bounds := Transform3D(actor.basis, Vector3.ZERO) * actor.body_bounds
	var at := _on_screen(actor.ground() + Vector3(0, bounds.end.y, bounds.position.z))
	at += _bar_offsets[unit]
	var bottom := maxf(_bars[unit].size.y, SIGN_SIZE + SIGN_OFFSET.y)
	at.y = maxf(_controls.position.y + HUD_TOP - SIGN_OFFSET.y, at.y - BAR_GAP - bottom)
	return at


func _on_screen(at: Vector3) -> Vector2:
	return _arena.camera.unproject_position(_arena.to_global(at))


## Thanh máu và tên chiêu đi theo đơn vị, kể cả khi nó lao tới.
func _follow() -> void:
	if _result != null or _arena == null or not _arena.is_inside_tree():
		return
	for unit: int in _bars.size():
		var top: Vector2 = _above(unit)
		_bars[unit].position = top - Vector2(_bars[unit].size.x / 2, 0)
		if _tags.has(unit):
			_tags[unit].position = Vector2(clampf(top.x - _tags[unit].size.x / 2, 4, size.x - _tags[unit].size.x - 4), maxf(HUD_TOP - 10, top.y - 38))


## Chữ ngắn trên đầu một đơn vị: tên chiêu đang ra hoặc tên rồng.
func _tag(unit: int, text: String, seconds: float) -> void:
	if _tags.has(unit):
		_tags[unit].queue_free()
	var label: Label = UiKit.label(text, "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	label.add_theme_font_size_override("font_size", 20)
	label.add_theme_color_override("font_color", Palette.SELECTED)
	_overlay.add_child(label)
	label.reset_size()
	_tags[unit] = label
	_follow()
	var fade: Tween = label.create_tween()
	fade.tween_property(label, "modulate:a", 0.0, 0.2).set_delay(seconds)
	fade.tween_callback(func() -> void:
		_tags.erase(unit)
		label.queue_free())


func _on_card(event: InputEvent, unit: int, title: String) -> void:
	var touch: InputEventMouseButton = event as InputEventMouseButton
	if touch != null and touch.pressed and _replay.hp[unit] > 0:
		_tag(unit, title, NAME_SECONDS)


func _foe_name(unit: int) -> String:
	var enemy: PveCatalog.Enemy = PveCatalog.p1().enemy(_battle.enemy_id)
	if unit - _replay.team_size < _replay.stage.foes.size():
		enemy = _replay.stage.foes[unit - _replay.team_size].enemy
	return enemy.title() if enemy != null else ""


func _announce(text: String, seconds: float) -> void:
	(_warning.get_child(0) as Label).text = text
	_warning.show()
	_warning.modulate.a = 1.0
	var fade: Tween = _warning.create_tween()
	fade.tween_property(_warning, "modulate:a", 0.0, 0.2).set_delay(seconds)
	fade.tween_callback(_warning.hide)


## Số bật ra từ chỗ đứng của đơn vị (không theo cú lao), né những số đang hiện.
func _float(note: BattleReplay.Note) -> void:
	var label: BattleNote = BattleNote.new(note)
	label.tree_exiting.connect(func() -> void: _notes.erase(label))
	_overlay.add_child(label)
	label.reset_size()
	var actor: BattleActor = _arena.actors[note.unit]
	var middle: Vector2 = _on_screen(actor.position + Vector3(0, actor.height * 0.5, 0)) - label.size / 2.0
	for spot: Vector2 in NOTE_SPOTS:
		label.home = Rect2((middle + spot).clamp(Vector2(4, HUD_TOP), size - label.size - Vector2(4, HUD_BOTTOM)), label.size)
		if not _notes.any(func(other: BattleNote) -> bool: return other.home.intersects(label.home)):
			break
	label.position = label.home.position
	_notes.append(label)
	label.fly(maxf(0.45, 1.0 / Settings.battle_speed), note.tone == BattleReplay.Tone.CRIT)


func _set_speed(speed: int) -> void:
	Settings.battle_speed = speed
	Settings.save()
	_refresh()


func _on_language(_locale: String) -> void:
	if _result != null:
		_result.rebuild()

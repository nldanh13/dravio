class_name BattleScreen
extends Control
## Phát lại trận (S42) rồi mở kết quả. Toàn bộ diễn biến lấy từ nhật ký máy chủ; Bỏ qua luôn dùng được ngay.

const SPEEDS: Array[int] = [1, 2, 4]
## Đòn bắt đầu trước lúc trúng chừng này nhịp.
const LEAD: int = 5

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
var _ahead: int = 0
var _ending: bool = false
var _overlay: Control = Control.new()
var _bars: Array[ProgressBar] = []
var _cards: Array[ProgressBar] = []
var _stagger: PackedInt32Array = []
var _timer: Label
var _foes: Label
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
	resized.connect(_place_bars)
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
	_ending = false
	_build()
	AudioManager.play_battle()
	AudioManager.play(AudioManager.Cue.BATTLE_START)
	set_process(true)


func _process(delta: float) -> void:
	_time += delta * BattleReplay.TICKS_PER_SECOND * Settings.battle_speed
	var next: int = mini(int(_time), _replay.end_tick())
	if next == _tick:
		return
	_tick = next
	_anticipate()
	for event: BattleState.Event in _replay.advance(_tick):
		_show(event)
	_refresh()
	if _tick >= _replay.end_tick() and not _ending:
		_ending = true
		set_process(false)
		get_tree().create_timer(0.7).timeout.connect(_finish)


func _anticipate() -> void:
	var seconds: float = LEAD * _tick_seconds()
	while _ahead < _battle.events.size() and _battle.events[_ahead].tick <= _tick + LEAD:
		var event: BattleState.Event = _battle.events[_ahead]
		_ahead += 1
		var actor: int = _replay.actor_of(event)
		if event.cast or StatusRules.is_mark(event) or actor < 0 or _replay.hp[actor] == 0 or event.skill_id == BattleReplay.REFLECT or event.skill_id == BattleReplay.DODGE:
			continue
		_arena.wind_up(actor, _replay.target_of(event), event.heal, seconds)


func _show(event: BattleState.Event) -> void:
	var target: int = _replay.target_of(event)
	_arena.impact(_replay.actor_of(event), target, event, 4 * _tick_seconds())
	_float(target, event)
	var cue: int = AudioManager.battle_cue(event)
	if cue >= 0:
		AudioManager.play(cue as AudioManager.Cue)


static func _tick_seconds() -> float:
	return 1.0 / (BattleReplay.TICKS_PER_SECOND * Settings.battle_speed)


func _finish() -> void:
	if _result != null:
		return
	set_process(false)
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
	_stagger.resize(_replay.hp.size())
	_stagger.fill(0)
	for unit: int in _replay.hp.size():
		var bar: ProgressBar = UiKit.bar(1.0)
		bar.custom_minimum_size = Vector2(110, 16)
		bar.size = bar.custom_minimum_size
		if unit >= _replay.team_size:
			var red: StyleBoxTexture = bar.get_theme_stylebox("fill", "ProgressBar").duplicate()
			red.modulate_color = Palette.DANGER.lightened(0.15)
			bar.add_theme_stylebox_override("fill", red)
		_overlay.add_child(bar)
		_bars.append(bar)
	_controls = SafeArea.new()
	UiKit.fill(_controls)
	_controls.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_controls)
	_build_top()
	_build_team()
	_refresh()
	_place_bars.call_deferred()


func _build_top() -> void:
	var line: HBoxContainer = UiKit.row(14)
	line.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	line.offset_left = 20
	line.offset_right = -20
	line.offset_top = 14
	line.add_child(UiKit.panel("StripPanel", UiKit.label(_stage_title(), "NumberLabel")))
	line.add_child(UiKit.spacer())
	var state: HBoxContainer = UiKit.row(16)
	_timer = UiKit.label("", "NumberLabel")
	_timer.custom_minimum_size.x = 56
	_foes = UiKit.label("", "NumberLabel")
	state.add_child(_timer)
	state.add_child(_foes)
	line.add_child(UiKit.panel("StripPanel", state))
	line.add_child(UiKit.spacer())
	_speed = UiKit.button("", _cycle_speed)
	_speed.custom_minimum_size.x = 90
	line.add_child(_speed)
	line.add_child(UiKit.button(I18n.t("ui.replay.skip"), _finish))
	_controls.add_child(line)


func _build_team() -> void:
	var line: HBoxContainer = UiKit.row(12)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	line.grow_vertical = Control.GROW_DIRECTION_BEGIN
	line.offset_bottom = -14
	_cards.clear()
	for id: String in _battle.team:
		var portrait: BattleState.Portrait = _battle.portraits.get(id, BattleState.Portrait.new())
		var card: HBoxContainer = UiKit.row(8)
		card.add_child(UiKit.image(Art.species(portrait.species_id), 56))
		var info: VBoxContainer = UiKit.column(2)
		var name: Label = UiKit.label(I18n.name_of(portrait.name), "NumberLabel")
		name.add_theme_font_size_override("font_size", 20)
		name.custom_minimum_size.x = 150
		name.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
		info.add_child(name)
		var bar: ProgressBar = UiKit.bar(1.0)
		bar.custom_minimum_size = Vector2(150, 18)
		info.add_child(bar)
		_cards.append(bar)
		card.add_child(info)
		line.add_child(UiKit.panel("StripPanel", card))
	_controls.add_child(line)


func _refresh() -> void:
	_timer.text = clock(_tick / BattleReplay.TICKS_PER_SECOND)
	_foes.text = "%s %d/%d" % [I18n.t("ui.prep.enemies"), _replay.foes_standing(), _replay.foe_count()]
	_speed.text = "%d×" % Settings.battle_speed
	_speed.accessibility_name = _speed.text
	for unit: int in _bars.size():
		var ratio: float = float(_replay.hp[unit]) / maxi(1, _replay.hp_max[unit])
		_bars[unit].value = ratio
		_bars[unit].visible = ratio > 0.0
		if unit < _cards.size():
			_cards[unit].value = ratio
			(_cards[unit].get_parent().get_parent() as Control).modulate.a = 1.0 if ratio > 0.0 else 0.5


func _above(unit: int) -> Vector2:
	var actor: BattleActor = _arena.actors[unit]
	return _arena.camera.unproject_position(actor.global_position + Vector3(0, actor.height + 0.25, 0))


func _place_bars() -> void:
	if _arena == null or not _arena.is_inside_tree():
		return
	for unit: int in _bars.size():
		_bars[unit].position = _above(unit) - Vector2(_bars[unit].size.x / 2, 8)


func _float(unit: int, event: BattleState.Event) -> void:
	var label: Label = UiKit.label(BattleReplay.caption(event), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	label.add_theme_font_size_override("font_size", 34 if event.crit or event.counter else 27)
	label.add_theme_color_override("font_color", Palette.SELECTED if event.crit else Color("c9f0b0") if event.heal else Palette.TEXT_SCENE)
	_overlay.add_child(label)
	label.reset_size()
	var lift: float = 26.0 * (_stagger[unit] % 3)
	_stagger[unit] += 1
	label.position = _above(unit) - Vector2(label.size.x / 2, 52 + lift)
	var seconds: float = maxf(0.45, 1.1 / Settings.battle_speed)
	var fade: Tween = label.create_tween().set_parallel()
	if not Settings.reduced_motion:
		fade.tween_property(label, "position:y", label.position.y - 34, seconds)
	fade.tween_property(label, "modulate:a", 0.0, seconds * 0.4).set_delay(seconds * 0.6)
	fade.chain().tween_callback(label.queue_free)


func _cycle_speed() -> void:
	Settings.battle_speed = SPEEDS[(SPEEDS.find(Settings.battle_speed) + 1) % SPEEDS.size()]
	Settings.save()
	_refresh()


func _on_language(_locale: String) -> void:
	if _result != null:
		_result.rebuild()

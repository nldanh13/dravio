extends Node3D
## Phòng thử hiệu ứng: chọn rồng và chiêu, xem lặp lại, kéo thanh chỉnh, bấm Lưu là ghi vào data/battle_fx.json.
## Sửa tay tệp json hoặc shader khi phòng đang mở thì phòng tự nạp lại. Mở bằng EFFECTS.bat hoặc:
## godot --path Client res://tools/fx_lab.tscn
## Thêm "-- <ảnh.png> DRG_006:SKL_001 ..." thì chụp từng chiêu thành dải ảnh rồi thoát (cần GPU hoặc xvfb).

const WIND_UP: float = 0.5
const BEAT: float = 0.4
const LOOP: float = 2.4
const PANEL: float = 430.0
## Chủ đề của game làm cho ngón tay; bảng chỉnh dùng chuột nên thu nhỏ lại.
const SHRINK: float = 0.62
const SPEEDS: Array[float] = [1.0, 0.5, 0.25, 0.1]
const FOLDER: String = "res://shaders/fx"
## Khung được chụp, tính ở 30 hình/giây.
const FRAMES: Array[int] = [6, 10, 14, 18, 24, 32]
const SHOT: Vector2i = Vector2i(480, 270)
## Giải thích của thanh kéo. Núm chưa có tên ở đây thì hiện tên trong mã.
const NAMES: Dictionary[String, String] = {
	"scale": "Cỡ mọi hình", "bits": "Cỡ hạt", "mouth": "Bề hẹp ở miệng", "spread": "Độ bung ở đích", "flow": "Tốc độ luồng",
	"outline": "Viền sẫm", "shine": "Phần sáng", "heat": "Ánh hắt xuống đất", "rough": "Độ gai", "pull": "Hạt bay lên (+) hay rơi (−)",
	"size": "Cỡ", "seconds": "Lâu", "delay": "Trễ",
}
## Những số có sẵn trong mọi phong cách: [nhỏ nhất, lớn nhất].
const PLAIN: Dictionary[String, Array] = {"heat": [0.0, 1.0], "rough": [0.0, 1.0], "pull": [-12.0, 6.0]}

var root: Dictionary
var arena: BattleArena
var _species: String = "DRG_006"
var _skill: String = "SKL_001"
var _targets: int = 2
var _clock: float = LOOP
var _landed: bool = true
var _seen: Dictionary[String, int] = {}
var _next_look: float = 0.0
var _side: VBoxContainer
var _note: Label
var _box: PanelContainer
## Lớp đang tạm tắt để xem riêng các lớp khác, không ghi vào tệp.
var _muted: Dictionary[String, bool] = {}
var _shooting: bool = false


func _ready() -> void:
	Settings.reduced_motion = false
	add_child((load("res://tests/dragon_arena.gd") as GDScript).call("_sun"))
	root = _read()
	_changed_files()
	var arguments: PackedStringArray = OS.get_cmdline_user_args()
	if arguments.size() >= 2:
		_shooting = true
		_shoot(arguments[0], arguments.slice(1))
		return
	get_window().size = Vector2i(1440, 810)
	_build_panel()
	get_viewport().size_changed.connect(_frame)
	_open_arena()


func _process(delta: float) -> void:
	if _shooting:
		return
	_next_look -= delta / maxf(Engine.time_scale, 0.01)
	if _next_look <= 0.0:
		_next_look = 0.5
		if _changed_files():
			_reload()
	_clock += delta
	if not _landed and _clock >= WIND_UP:
		_landed = true
		_land()
	if _clock >= LOOP:
		_clock = 0.0
		_landed = false
		arena.prepare(_move(), WIND_UP, false, 1)


func _unhandled_key_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_accept"):
		_clock = LOOP


# ── Trận mẫu ────────────────────────────────────────────────────────────────

func _open_arena() -> void:
	if arena != null:
		arena.queue_free()
	Session.state = IslandState.new()
	var dragon: DragonState = DragonState.new()
	dragon.id = "lab"
	dragon.species_id = _species
	dragon.element = Catalog.p1().species(_species).element
	dragon.age = DragonState.Age.ADULT
	Session.state.dragons.append(dragon)
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.team = ["lab"]
	battle.enemy_maxima = [100, 100]
	var portrait: BattleState.Portrait = BattleState.Portrait.new()
	portrait.species_id = _species
	portrait.element = dragon.element
	portrait.age = dragon.age
	battle.portraits["lab"] = portrait
	arena = BattleArena.new(BattleReplay.new(battle))
	add_child(arena)
	arena.director.always_full = true
	arena.camera.make_current()
	_frame()
	_clock = LOOP


func _frame() -> void:
	var window: Vector2 = get_viewport().get_visible_rect().size
	if _box != null:
		_box.position = Vector2(window.x - PANEL, 0)
		_box.scale = Vector2.ONE * SHRINK
		_box.size = Vector2(PANEL, window.y) / SHRINK
	var free: float = 1.0 if _shooting else 1.0 - PANEL / window.x
	arena.frame(window.aspect(), Rect2(0.03, 0.12, free - 0.06, 0.78))


func _move() -> BattleReplay.Move:
	var move: BattleReplay.Move = BattleReplay.Move.new()
	move.skill_id = _skill
	move.actor = 0
	move.targets = PackedInt32Array([0]) if _helps() and PveCatalog.p1().skill(_skill).shape != "beam" else PackedInt32Array(range(1, _targets + 1))
	return move


func _helps() -> bool:
	var effect: String = PveCatalog.p1().skill(_skill).effect
	return ["heal", "shield", "buff"].any(func(word: String) -> bool: return effect.contains(word))


func _land() -> void:
	var move: BattleReplay.Move = _move()
	arena.land(move, BEAT, 1)
	if _helps():
		return
	for target: int in move.targets:
		var event: BattleState.Event = BattleState.Event.new()
		event.amount = 10
		event.skill_id = _skill
		arena.react(0, target, event, BEAT)


# ── Bảng chỉnh ──────────────────────────────────────────────────────────────

func _build_panel() -> void:
	var layer: CanvasLayer = CanvasLayer.new()
	add_child(layer)
	var box: PanelContainer = PanelContainer.new()
	layer.add_child(box)
	_box = box
	_frame.call_deferred()
	var scroll: ScrollContainer = ScrollContainer.new()
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	box.add_child(scroll)
	var column: VBoxContainer = VBoxContainer.new()
	column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(column)
	var species: PackedStringArray = []
	for kind: Catalog.Species in Catalog.p1().species_list:
		species.append(kind.id)
	column.add_child(_picker("Rồng", species, _species, func(id: String) -> String: return "%s · %s" % [Catalog.p1().species(id).name.vi, Catalog.p1().species(id).element], func(id: String) -> void:
		_species = id
		_open_arena()
		_fill()))
	column.add_child(_picker("Chiêu", _skills(), _skill, func(id: String) -> String: return "%s · %s" % [PveCatalog.p1().skill(id).name.vi, id], func(id: String) -> void:
		_skill = id
		_muted.clear()
		_clock = LOOP
		_fill()))
	column.add_child(_picker("Số địch", ["1", "2"], str(_targets), func(id: String) -> String: return id, func(id: String) -> void: _targets = int(id)))
	column.add_child(_picker("Tốc độ xem", ["0", "1", "2", "3"], "0", func(id: String) -> String: return "%s×" % SPEEDS[int(id)], func(id: String) -> void: Engine.time_scale = SPEEDS[int(id)]))
	var buttons: HBoxContainer = HBoxContainer.new()
	buttons.add_child(_button("Lưu", _save))
	buttons.add_child(_button("Bỏ thay đổi", func() -> void: _reload()))
	column.add_child(buttons)
	_note = Label.new()
	_note.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	column.add_child(_note)
	_side = VBoxContainer.new()
	column.add_child(_side)
	_fill()


## Dựng lại phần thanh kéo cho nguyên tố và công thức đang xem.
func _fill() -> void:
	for old: Node in _side.get_children():
		old.queue_free()
	var id: String = _style_id()
	var style: Dictionary = root["styles"][id]
	_side.add_child(_title("Vẻ của “%s” (mọi chiêu cùng nguyên tố)" % id))
	for key: String in ["color", "core"]:
		var pick: ColorPickerButton = ColorPickerButton.new()
		pick.color = Color(str(style[key]))
		pick.edit_alpha = false
		pick.custom_minimum_size.y = 36
		pick.color_changed.connect(func(value: Color) -> void: _change(style, key, value.to_html(false)))
		_side.add_child(_row("Màu chính" if key == "color" else "Màu lõi sáng", pick))
	for key: String in PLAIN:
		_side.add_child(_slider(style, key, PLAIN[key][0], PLAIN[key][1], style[key]))
	for key: String in FxLibrary.KNOBS:
		_side.add_child(_slider(style, key, FxLibrary.KNOBS[key][0], FxLibrary.KNOBS[key][1], FxLibrary.KNOBS[key][2]))
	var plan: String = FxLibrary.main().recipe_id(_skill)
	_side.add_child(_title("Các lớp của công thức “%s”" % plan))
	var others: PackedStringArray = _users(plan)
	if others.size() > 1:
		_side.add_child(_button("Đang dùng chung %d chiêu. Tách riêng cho chiêu này" % others.size(), _split))
	for part: String in ["charge", "hit"]:
		var layers: Array = root["recipes"][plan][part]
		for i: int in layers.size():
			var layer: Dictionary = layers[i]
			var tag: String = "%s/%d" % [part, i]
			var shown: CheckBox = CheckBox.new()
			shown.text = "%s · %s" % ["Lấy đà" if part == "charge" else "Trúng", layer["draw"]]
			shown.button_pressed = not _muted.has(tag)
			shown.toggled.connect(func(on: bool) -> void:
				if on:
					_muted.erase(tag)
				else:
					_muted[tag] = true
				_apply())
			_side.add_child(shown)
			_side.add_child(_slider(layer, "size", 0.0, 5.0, 1.0))
			_side.add_child(_slider(layer, "seconds", 0.1, 4.0, 1.0))
			_side.add_child(_slider(layer, "delay", 0.0, 2.0, 0.0))


func _style_id() -> String:
	var library: FxLibrary = FxLibrary.main()
	var kind: FxLibrary.Style = library.style_for(_move(), Catalog.p1().species(_species).element)
	return library.styles.find_key(kind)


## Những chiêu cùng dùng một công thức.
func _users(plan: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for id: String in _skills():
		if FxLibrary.main().recipe_id(id) == plan:
			out.append(id)
	return out


static func _skills() -> PackedStringArray:
	var out: PackedStringArray = []
	for id: String in (load(PveCatalog.PATH) as JSON).data["skills"]:
		if PveCatalog.p1().skill(id).shape != "proc":
			out.append(id)
	return out


func _split() -> void:
	root["recipes"][_skill] = (root["recipes"][FxLibrary.main().recipe_id(_skill)] as Dictionary).duplicate(true)
	root["skills"][_skill] = _skill
	_apply()
	_fill()


func _change(row: Dictionary, key: String, value: Variant) -> void:
	row[key] = value
	_apply()


## Đưa số đang chỉnh vào trận mẫu, chưa ghi ra tệp.
func _apply() -> void:
	var shown: Dictionary = root.duplicate(true)
	var plan: Dictionary = shown["recipes"][shown["skills"].get(_skill, PveCatalog.p1().skill(_skill).shape)]
	for part: String in ["charge", "hit"]:
		var left: Array = []
		for i: int in (plan[part] as Array).size():
			if not _muted.has("%s/%d" % [part, i]):
				left.append(plan[part][i])
		plan[part] = left
	FxLibrary.use(shown)
	if _note != null:
		_note.text = "Có thay đổi chưa lưu."


func _save() -> void:
	# Dựng xong nội dung rồi mới mở tệp, để lỗi giữa chừng không làm trống tệp.
	var text: String = written(root)
	var file: FileAccess = FileAccess.open(FxLibrary.PATH, FileAccess.WRITE)
	if file == null:
		_note.text = "Không ghi được: " + error_string(FileAccess.get_open_error())
		return
	file.store_string(text)
	file.close()
	_changed_files()
	_note.text = "Đã lưu vào " + FxLibrary.PATH


# ── Nạp lại khi tệp đổi ─────────────────────────────────────────────────────

func _changed_files() -> bool:
	var paths: PackedStringArray = [FxLibrary.PATH]
	for file: String in DirAccess.get_files_at(FOLDER):
		if file.get_extension() in ["gdshader", "gdshaderinc"]:
			paths.append(FOLDER.path_join(file))
	var changed: bool = false
	for path: String in paths:
		var at: int = FileAccess.get_modified_time(path)
		changed = changed or _seen.get(path, 0) != at
		_seen[path] = at
	return changed


func _reload() -> void:
	var fresh: Dictionary = _read()
	if fresh.is_empty():
		_note.text = "battle_fx.json đang gõ sai, giữ bản cũ."
		return
	root = fresh
	_muted.clear()
	_apply()
	for figure: String in FxLibrary.main().figures:
		var shader: Shader = Shader.new()
		shader.code = _joined(FxLibrary.SHADERS + figure + ".gdshader")
		FxPool._shaders[figure] = shader
	_note.text = "Đã nạp bản trong tệp."
	_clock = LOOP
	_fill()


static func _read() -> Dictionary:
	var data: Variant = JSON.parse_string(FileAccess.get_file_as_string(FxLibrary.PATH))
	return data if data is Dictionary else {}


## Shader với các tệp dùng chung chép thẳng vào, vì Godot giữ bản cũ của tệp dùng chung.
static func _joined(path: String) -> String:
	var out: PackedStringArray = []
	for line: String in FileAccess.get_file_as_string(path).split("\n"):
		out.append(_joined(FOLDER.path_join(line.get_slice("\"", 1))) if line.begins_with("#include") else line)
	return "\n".join(out)


# ── Ghi tệp ─────────────────────────────────────────────────────────────────

## Cùng cách trình bày với tệp sửa tay, nên lưu lại chỉ đổi đúng dòng đã chỉnh.
static func written(data: Dictionary) -> String:
	var figures: PackedStringArray = []
	var groups: Dictionary[String, PackedStringArray] = {}
	for figure: String in data["figures"]:
		var place: String = data["figures"][figure]
		var group: PackedStringArray = groups.get(place, PackedStringArray())
		group.append("%s: %s" % [JSON.stringify(figure), JSON.stringify(place)])
		groups[place] = group
	for place: String in groups:
		figures.append("  " + ", ".join(groups[place]))
	var recipes: PackedStringArray = []
	for id: String in data["recipes"]:
		var parts: PackedStringArray = []
		for part: String in ["charge", "hit"]:
			var layers: PackedStringArray = []
			for layer: Dictionary in data["recipes"][id][part]:
				layers.append(_line(layer))
			parts.append("   \"%s\": %s" % [part, "[" + "".join(layers) + "]" if layers.size() < 2 else "[\n    " + ",\n    ".join(layers) + "\n   ]"])
		recipes.append("  \"%s\": {\n%s\n  }" % [id, ",\n".join(parts)])
	return "{\n \"_comment\": %s,\n \"figures\": {\n%s\n },\n \"styles\": {\n%s\n },\n \"recipes\": {\n%s\n },\n \"skills\": {\n%s\n }\n}\n" % [
		JSON.stringify(data["_comment"]), ",\n".join(figures), _rows(data["styles"]), ",\n".join(recipes), _rows(data["skills"])]


static func _rows(rows: Dictionary) -> String:
	var out: PackedStringArray = []
	for id: String in rows:
		out.append("  \"%s\": %s" % [id, _line(rows[id]) if rows[id] is Dictionary else JSON.stringify(rows[id])])
	return ",\n".join(out)


static func _line(row: Dictionary) -> String:
	var out: PackedStringArray = []
	for key: String in row:
		out.append("\"%s\": %s" % [key, JSON.stringify(row[key])])
	return "{" + ", ".join(out) + "}"


# ── Mảnh giao diện ──────────────────────────────────────────────────────────

func _slider(row: Dictionary, key: String, least: float, most: float, usual: float) -> Control:
	var number: SpinBox = SpinBox.new()
	var bar: HSlider = HSlider.new()
	for range_: Range in [number, bar] as Array[Range]:
		range_.min_value = least
		range_.max_value = most
		range_.step = 0.005 if most - least < 0.7 else 0.05
	number.share(bar)
	number.value = row.get(key, usual)
	bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bar.focus_mode = Control.FOCUS_NONE
	number.value_changed.connect(func(value: float) -> void: _change(row, key, snappedf(value, 0.001)))
	var pair: HBoxContainer = HBoxContainer.new()
	pair.add_child(bar)
	pair.add_child(number)
	return _row(NAMES.get(key, key), pair)


static func _row(text: String, field: Control) -> Control:
	var out: HBoxContainer = HBoxContainer.new()
	var label: Label = Label.new()
	label.text = text
	label.custom_minimum_size.x = 150
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.add_theme_font_size_override("font_size", 15)
	out.add_child(label)
	field.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	out.add_child(field)
	return out


static func _title(text: String) -> Label:
	var out: Label = Label.new()
	out.text = text
	out.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	out.add_theme_font_size_override("font_size", 18)
	return out


static func _button(text: String, action: Callable) -> Button:
	var out: Button = Button.new()
	out.text = text
	out.focus_mode = Control.FOCUS_NONE
	out.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	out.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	out.pressed.connect(action)
	return out


static func _picker(text: String, ids: PackedStringArray, chosen: String, title: Callable, action: Callable) -> Control:
	var out: OptionButton = OptionButton.new()
	out.focus_mode = Control.FOCUS_NONE
	out.clip_text = true
	for id: String in ids:
		out.add_item(title.call(id))
	out.select(ids.find(chosen))
	out.item_selected.connect(func(i: int) -> void: action.call(ids[i]))
	return _row(text, out)


# ── Chụp dải ảnh ────────────────────────────────────────────────────────────

func _shoot(path: String, specs: PackedStringArray) -> void:
	get_window().size = SHOT * 2
	var sheet: Image = Image.create_empty(FRAMES.size() * SHOT.x, specs.size() * SHOT.y, false, Image.FORMAT_RGB8)
	for row: int in specs.size():
		_species = specs[row].get_slice(":", 0)
		_skill = specs[row].get_slice(":", 1)
		_open_arena()
		for i: int in 20:
			await get_tree().process_frame
		arena.prepare(_move(), WIND_UP, false, 1)
		for frame: int in FRAMES[-1] + 1:
			if frame == 15:
				_land()
			await RenderingServer.frame_post_draw
			if frame in FRAMES:
				var view: Image = get_viewport().get_texture().get_image()
				view.convert(Image.FORMAT_RGB8)
				view.resize(SHOT.x, SHOT.y, Image.INTERPOLATE_LANCZOS)
				sheet.blit_rect(view, Rect2i(Vector2i.ZERO, SHOT), Vector2i(FRAMES.find(frame) * SHOT.x, row * SHOT.y))
	get_tree().quit(0 if sheet.save_png(path) == OK else 1)

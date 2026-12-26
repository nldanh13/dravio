class_name GameWindow
extends Control
## Cửa sổ nổi cho màn con: nền tối, khung gỗ, tiêu đề và một nút đóng.
## Lớp con ghi đè [method _render]; hàm này chỉ chạy lại khi đảo đổi, khi đổi ngôn ngữ hoặc khi hiện lại.

## Màn vừa dựng xong, gồm cả lúc đổi tab.
signal drawn

## Chiều cao tối thiểu của một danh sách khi chữ lớn, để phần quanh nó không ép nó về 0.
const LEAST_LIST: float = 220.0
const LEAST_TITLE: float = 160.0
## Nội dung rộng hơn màn thì cả cửa sổ thu lại, không quá mức này.
const LEAST_SCALE: float = 0.7
const STEP: float = 0.05

static var _grain: ImageTexture

var title_key: String = ""
## Cửa sổ gần kín màn, lề mỏng: cho màn lấy tranh làm nền. Đặt trước khi vào cây.
var broad: bool = false
## Tham số từ [method Router.open], có sẵn trước lần dựng đầu.
var args: Dictionary = {}
var body: VBoxContainer
var _fit: FitScroll
var _title: Label
var _crest: Crest
var _gap: Control
var _chip: Label
var _chip_strip: PanelContainer
var _purse: PanelContainer
var _close: Button
var _header: PanelContainer
var _window: PanelContainer
var _frame: Control
var _needed: Vector2 = Vector2.ZERO
var _revision: int = -1
var _dialog: Control
var _build_dialog: Callable
## Vị trí cuộn theo tên, giữ qua các lần dựng lại.
var _scrolls: Dictionary[String, ScrollContainer] = {}
var _clock: Timer
var _countdowns: Array[Countdown] = []

## Đồng hồ đếm ngược đang hiện: chỉ gán lại chữ, tới giờ thì dựng lại màn.
class Countdown extends RefCounted:
	var end_at: int = 0
	var update: Callable


func _init(p_title_key: String) -> void:
	title_key = p_title_key


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_scrim_input)
	add_child(scrim)
	var content: VBoxContainer = UiKit.column(0)
	_window = UiKit.panel("ScreenPanel", _paper())
	var edge: Vector2 = Vector2(0.03, 0.02) if broad else Vector2(0.06, 0.04)
	_window.anchor_left = edge.x
	_window.anchor_right = 1.0 - edge.x
	_window.anchor_top = edge.y
	_window.anchor_bottom = 1.0 - edge.y
	_window.add_child(content)
	_frame = Control.new()
	_frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_frame)
	_frame.add_child(_window)
	var header: HBoxContainer = UiKit.row()
	_crest = Crest.of(title_key)
	if _crest != null:
		header.add_child(_crest)
	_title = UiKit.label("", "WoodLabel")
	header.add_child(_title)
	_chip = UiKit.label("", "NumberLabel")
	_chip_strip = UiKit.panel("ChipPanel", _chip)
	_chip_strip.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	header.add_child(_chip_strip)
	_gap = UiKit.spacer()
	header.add_child(_gap)
	_purse = UiKit.panel("ChipPanel", UiKit.row(16))
	_purse.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	header.add_child(_purse)
	_close = UiKit.glyph_button("close" if Router.depth() <= 1 else "back", "ui.btn.close" if Router.depth() <= 1 else "ui.btn.back", Router.back)
	header.add_child(_close)
	_header = UiKit.panel("HeaderPanel", header)
	content.add_child(_header)
	body = UiKit.column()
	var inner: MarginContainer = MarginContainer.new()
	inner.size_flags_vertical = Control.SIZE_EXPAND_FILL
	for side: String in ["left", "top", "right", "bottom"]:
		inner.add_theme_constant_override("margin_" + side, 4 if broad else 16)
	_fit = FitScroll.new(body)
	inner.add_child(_fit)
	content.add_child(inner)
	_clock = Timer.new()
	_clock.timeout.connect(_on_clock)
	add_child(_clock)
	Session.state_changed.connect(_on_state)
	I18n.language_changed.connect(_on_language)
	Settings.text_scaled.connect(render)
	resized.connect(_measure)
	Settings.text_scaled.connect(_measure)
	_window.minimum_size_changed.connect(set_process.bind(true))
	_measure()
	render()
	Juice.pop_in(_window)


## Trải khung ra đúng cỡ màn rồi xem nội dung có vừa không.
func _measure() -> void:
	_frame.scale = Vector2.ONE
	_frame.size = size
	set_process(true)


## Thanh tiêu đề trên màn hình, chừa nút đóng: chỗ cho lời nhắn ngắn mà không che nội dung.
func title_room() -> Rect2:
	var bar: Rect2 = _header.get_global_rect()
	bar.end.x = _close.get_global_rect().position.x
	return bar


## Cửa sổ đang thu lại còn bao nhiêu phần.
func shrunk() -> float:
	return _frame.scale.x


## Chữ xuống dòng báo chiều cao sai trong một hai khung hình đầu, nên chờ con số đứng yên rồi mới đo.
func _process(_delta: float) -> void:
	var need: Vector2 = _window.get_combined_minimum_size()
	var still: bool = need == _needed
	_needed = need
	if still:
		set_process(false)
		_shrink()


## Nội dung không vừa thì vẽ trên khung lớn hơn rồi thu lại cho vừa màn, để nút đóng không bao giờ ra ngoài.
## Chỉ thu chứ không nới ra khi nội dung bớt đi, nếu không cửa sổ sẽ co giãn theo từng tab.
func _shrink() -> void:
	var room: Vector2 = size * Vector2(_window.anchor_right - _window.anchor_left, _window.anchor_bottom - _window.anchor_top)
	var need: Vector2 = _window.get_combined_minimum_size()
	if room.x <= 0.0 or room.y <= 0.0:
		return
	# Huy hiệu chỉ để đẹp nên nhường chỗ trước khi phải thu nhỏ cả cửa sổ.
	if need.x > room.x and _crest != null and _crest.visible:
		_crest.hide()
		need = _window.get_combined_minimum_size()
	var fit: float = maxf(LEAST_SCALE, minf(room.x / need.x, room.y / need.y))
	if fit < _frame.scale.x - 0.001:
		# Khung rộng ra thì chữ bớt xuống dòng và cần ít chỗ hơn, nên thu từng nấc rồi đo lại, đủ vừa là dừng.
		fit = maxf(fit, _frame.scale.x - STEP)
		_frame.scale = Vector2.ONE * fit
		_frame.size = size / fit
		_needed = Vector2.ZERO
		set_process(true)


func render() -> void:
	if Session.state == null:
		return
	_revision = Session.state.revision
	_countdowns.clear()
	_title.text = _title_text()
	_fit_title()
	_chip.text = _chip_text()
	_chip_strip.visible = not _chip.text.is_empty()
	_draw_purse(Session.state)
	_render(Session.state)
	_fit.refresh()
	if _dialog != null:
		_draw_dialog()
	if _countdowns.is_empty():
		_clock.stop()
	elif _clock.is_stopped():
		_clock.start(1.0)
	drawn.emit()


## Chữ lớn thì tên dài nhường chỗ cho số dư và nút đóng.
func _fit_title() -> void:
	var large: bool = Settings.is_large_text()
	_title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS if large else TextServer.OVERRUN_NO_TRIMMING
	_title.custom_minimum_size.x = LEAST_TITLE if large else 0.0
	_title.size_flags_horizontal = Control.SIZE_EXPAND_FILL if large else Control.SIZE_FILL
	_gap.visible = not large
	if _crest != null:
		_crest.visible = Settings.text_scale < 1.3


func _title_text() -> String:
	return I18n.t(title_key)


## Con số nhỏ cạnh tiêu đề; rỗng thì ẩn.
func _chip_text() -> String:
	return ""


## Tài nguyên mà màn này tiêu, hiện ở thanh tiêu đề vì cửa sổ che mất HUD. Rỗng thì ẩn.
func _spends() -> Array[String]:
	return []


func _draw_purse(state: IslandState) -> void:
	var line: HBoxContainer = _purse.get_child(0)
	UiKit.clear(line)
	for id: String in _spends():
		var pair: HBoxContainer = UiKit.row(5)
		pair.add_child(UiKit.image(Art.resource_icon(id), 30))
		pair.add_child(UiKit.label(I18n.compact(state.balance(id)), "NumberLabel"))
		line.add_child(pair)
	_purse.visible = line.get_child_count() > 0


func _render(_state: IslandState) -> void:
	pass


## Đếm ngược tới [param end_at]. [param update] nhận số giây còn lại, chạy ngay một lần rồi mỗi giây.
func count_down(end_at: int, update: Callable) -> void:
	if end_at <= Session.server_now():
		update.call(0)
		return
	var item: Countdown = Countdown.new()
	item.end_at = end_at
	item.update = update
	_countdowns.append(item)
	update.call(end_at - Session.server_now())


## Vùng cuộn giữ nguyên vị trí khi màn dựng lại.
func keep_scroll(id: String, content: Control) -> ScrollContainer:
	var offset: int = _scrolls[id].scroll_vertical if _scrolls.has(id) and is_instance_valid(_scrolls[id]) else 0
	var scroll: ScrollContainer = UiKit.scroll(content)
	_scrolls[id] = scroll
	if Settings.is_large_text():
		scroll.custom_minimum_size.y = LEAST_LIST
	if offset > 0:
		scroll.get_v_scroll_bar().changed.connect(scroll.set_v_scroll.bind(offset), CONNECT_ONE_SHOT)
	return scroll


# ── Hộp thoại ───────────────────────────────────────────────────────────────

## Mở hộp thoại trên màn này. [param build] nhận một cột trống và chạy lại mỗi khi màn dựng lại;
## nó tự gọi [method close_dialog] khi nội dung không còn hợp lệ.
func open_dialog(build: Callable) -> void:
	close_dialog()
	_build_dialog = build
	_dialog = Control.new()
	UiKit.fill(_dialog)
	add_child(_dialog)
	_draw_dialog()
	Juice.pop_in(_dialog)
	AudioManager.play(AudioManager.Cue.PANEL_OPEN)


func has_dialog() -> bool:
	return _dialog != null


## Trả true nếu có hộp thoại vừa được đóng.
func close_dialog() -> bool:
	if _dialog == null:
		return false
	remove_child(_dialog)
	_dialog.queue_free()
	_dialog = null
	return true


## Router hỏi trước khi đóng màn; trả true nghĩa là nút lùi đã được dùng để đóng hộp thoại.
func on_back() -> bool:
	return close_dialog()


## Hỏi lại trước một lệnh tốn tài nguyên. Các dòng do [param lines] dựng để luôn khớp trạng thái mới nhất.
func confirm(title: String, lines: Callable, ok: String, action: Callable) -> void:
	open_dialog(func(column: VBoxContainer) -> void:
		column.add_child(UiKit.label(title, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
		lines.call(column)
		column.add_child(dialog_actions(ok, action)))


## Chọn một rồng trong danh sách. [param block] trả lý do không chọn được (rỗng nếu được),
## [param action] nhận rồng và trả true khi xong việc để đóng hộp thoại.
func pick_dragon(title: String, dragons: Array[DragonState], block: Callable, action: Callable) -> void:
	open_dialog(func(column: VBoxContainer) -> void:
		column.add_child(UiKit.label(title, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
		var list: VBoxContainer = UiKit.column(10)
		for dragon: DragonState in dragons:
			var reason: String = block.call(dragon)
			var line: HBoxContainer = UiKit.row(14)
			line.add_child(UiKit.dragon(dragon, 72))
			var info: VBoxContainer = UiKit.column(0)
			info.alignment = BoxContainer.ALIGNMENT_CENTER
			info.add_child(UiKit.label(dragon.display_name(I18n.locale), "NumberLabel"))
			var level: String = "%s · %s" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.t(dragon.age_key())]
			info.add_child(UiKit.label(level if reason.is_empty() else reason, "SoftLabel"))
			line.add_child(info)
			var pick: Button = UiKit.cell(line, func() -> void:
				if action.call(dragon) == true:
					close_dialog(), false, 8)
			pick.disabled = not reason.is_empty()
			list.add_child(pick)
		var scroll: ScrollContainer = keep_scroll("pick_dragon", list)
		scroll.custom_minimum_size.y = mini(340, dragons.size() * 100)
		column.add_child(scroll)
		var cancel: Button = UiKit.button(I18n.t("ui.btn.cancel"), close_dialog)
		cancel.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		column.add_child(cancel))


## Hàng nút Hủy và nút chính. Lệnh gửi được thì hộp thoại đóng.
func dialog_actions(ok: String, action: Callable, disabled: bool = false) -> HBoxContainer:
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(UiKit.button(I18n.t("ui.btn.cancel"), close_dialog))
	var button: Button = UiKit.button(ok, func() -> void:
		if action.call() == true:
			close_dialog(), "PrimaryButton")
	button.disabled = disabled
	# Hộp xác nhận nào cũng để gửi lệnh, trừ khi nó chỉ mở một màn khác.
	line.add_child(button if action.get_object() == Router else WriteLock.guard(button))
	return line


func _draw_dialog() -> void:
	UiKit.clear(_dialog)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_scrim_input)
	_dialog.add_child(scrim)
	var column: VBoxContainer = UiKit.column(16)
	column.custom_minimum_size.x = 620
	var fit: FitScroll = FitScroll.new(column, FitScroll.DIALOG)
	var panel: PanelContainer = UiKit.panel("WindowPanel", fit)
	panel.set_anchors_preset(Control.PRESET_CENTER)
	panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	_dialog.add_child(panel)
	_build_dialog.call(column)
	fit.refresh()


## Vân giấy mờ lát kín nền cửa sổ, thêm hai cành lá chìm ở góc để màn ít nội dung không trống trơn.
static func _paper() -> TextureRect:
	if _grain == null:
		var noise: FastNoiseLite = FastNoiseLite.new()
		noise.frequency = 0.16
		noise.fractal_octaves = 4
		var ramp: Image = noise.get_seamless_image(256, 256)
		var picture: Image = Image.create_empty(256, 256, false, Image.FORMAT_RGBA8)
		for y: int in 256:
			for x: int in 256:
				picture.set_pixel(x, y, Color(Palette.WOOD, ramp.get_pixel(x, y).r * 0.09))
		_grain = ImageTexture.create_from_image(picture)
	var sheet: TextureRect = TextureRect.new()
	sheet.texture = _grain
	sheet.stretch_mode = TextureRect.STRETCH_TILE
	sheet.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	sheet.mouse_filter = Control.MOUSE_FILTER_IGNORE
	sheet.draw.connect(func() -> void:
		var ink: Color = Color(Palette.WOOD, 0.13)
		Leaves.sprig(sheet, sheet.size + Vector2(-34, 10), Vector2(-110, -270), -0.7, ink, 7)
		Leaves.sprig(sheet, sheet.size + Vector2(-10, -20), Vector2(-250, -70), 0.5, ink, 6)
		Leaves.sprig(sheet, Vector2(-6, sheet.size.y + 6), Vector2(120, -200), 0.6, ink, 6))
	return sheet


func _on_clock() -> void:
	if not is_visible_in_tree():
		return
	var now: int = Session.server_now()
	for item: Countdown in _countdowns:
		if item.end_at <= now:
			UiKit.when_released(self, render)
			return
		item.update.call(item.end_at - now)


func _on_state(_state: IslandState) -> void:
	UiKit.when_released(self, func() -> void:
		if Session.state.revision != _revision:
			render())


func _on_language(_locale: String) -> void:
	render()


func _on_scrim_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released():
		Router.back()

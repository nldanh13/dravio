class_name UiKit
extends RefCounted
## Khối dựng giao diện dùng chung. Hình dáng nằm ở theme, ở đây chỉ ghép nút, chữ và ảnh.

const TOUCH: float = 80.0
## Cỡ chữ nhỏ nhất trên nút khi phải co và ở chú thích nhỏ.
const SMALLEST: int = 18
## Chữ xuống dòng được thu nhỏ tới phần này để từ dài nhất vừa một dòng.
const SMALLEST_FIT: float = 0.7
## Không chữ nào nhỏ hơn mức này ở khung 1280 × 720, chừng 1,5 mm trên điện thoại 6 inch.
const LEAST_FONT: int = 16
const FULL_SIZE: StringName = &"full_size"
const CUSTOM_SIZE: StringName = &"custom_font_size"
const MANY_TABS: int = 4
## Tổng số chữ trên các tab mà quá thì phải chia bề ngang.
const LONG_TABS: int = 50
const LEAST_TAB: float = 100.0
## Bề ngang của một tab dọc hẹp.
const RAIL: float = 104.0
const KEEPS_DRAGS: StringName = &"keeps_drags"

static var _fills: Dictionary[Color, StyleBox] = {}


static func label(text: String, variation: String = "", align: HorizontalAlignment = HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var node: Label = Label.new()
	node.text = text
	node.theme_type_variation = variation
	node.horizontal_alignment = align
	node.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## Cỡ chữ riêng ngoài theme, vẫn theo cài đặt cỡ chữ.
static func sized(node: Label, font_size: int) -> Label:
	node.set_meta(CUSTOM_SIZE, font_size)
	node.add_theme_font_size_override("font_size", Settings.scaled(font_size))
	return node


## Chữ xuống dòng; cần bề rộng tối thiểu để container tính đúng chiều cao.
static func paragraph(text: String, variation: String = "", width: float = 0.0) -> Label:
	var node: Label = label(text, variation)
	node.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	node.custom_minimum_size.x = width
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.resized.connect(fit_words.bind(node))
	node.theme_changed.connect(fit_words.bind(node))
	return node


## Từ dài hơn cả dòng thì thu nhỏ chữ cho vừa, tới [constant SMALLEST_FIT], thay vì để nó bị bẻ đôi hoặc mất đuôi.
static func fit_words(node: Label) -> void:
	if node.size.x <= 0.0:
		return
	# Lần resized đầu có thể đến trước khi nhãn nhận kiểu chữ. Không lấy cỡ đã co làm cỡ gốc.
	var theme: Theme = ThemeDB.get_project_theme()
	var style: StringName = node.theme_type_variation
	var full: int = theme.get_font_size("font_size", style if theme.has_font_size("font_size", style) else &"Label")
	if node.has_meta(CUSTOM_SIZE):
		full = Settings.scaled(node.get_meta(CUSTOM_SIZE))
	node.set_meta(FULL_SIZE, full)
	var widest: float = 0.0
	for word: String in node.text.replace("\n", " ").split(" ", false):
		widest = maxf(widest, node.get_theme_font("font").get_string_size(word, HORIZONTAL_ALIGNMENT_LEFT, -1, full).x)
	var wanted: int = full if widest <= node.size.x else maxi(floori(full * node.size.x / widest), maxi(ceili(full * SMALLEST_FIT), mini(full, LEAST_FONT)))
	if wanted != node.get_theme_font_size("font_size"):
		node.add_theme_font_size_override("font_size", wanted)


## Như [method paragraph], canh giữa.
static func centred(text: String, variation: String = "") -> Label:
	var node: Label = paragraph(text, variation)
	node.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	return node


## Hai dòng chữ của một ô: tên cắt gọn khi hết chỗ, dưới là ghi chú.
static func caption(title: String, note: Control) -> VBoxContainer:
	var info: VBoxContainer = column(0)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var name: Label = label(title, "NumberLabel")
	name.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	name.custom_minimum_size.x = 120
	info.add_child(name)
	info.add_child(note)
	return info


## Tab dọc hẹp: ký hiệu ở trên, tên nhỏ ở dưới, để nội dung có thêm bề ngang.
static func rail_tab(kind: String, text: String, chosen: bool, action: Callable) -> Button:
	var node: Button = tab("", chosen, action, RAIL * minf(Settings.text_scale, 1.3))
	node.accessibility_name = text
	node.custom_minimum_size.y = 76
	var stack: VBoxContainer = column(0)
	stack.alignment = BoxContainer.ALIGNMENT_CENTER
	stack.mouse_filter = Control.MOUSE_FILTER_IGNORE
	stack.add_child(Glyph.new(kind, Palette.HONEY_EDGE if chosen else Palette.WOOD, 32))
	var name: Label = sized(label(text, "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER), LEAST_FONT + 1)
	name.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	name.add_theme_color_override("font_color", Palette.TEXT if chosen else Palette.TEXT_SOFT)
	stack.add_child(name)
	node.add_child(stack)
	fill(stack)
	stack.offset_left = 2
	stack.offset_right = -2
	stack.offset_bottom = -5
	return node


## Ký hiệu và con số; chạm thì hiện tên trong [param hint].
static func gauge(id: String, ratio: float, text: String, hint: String, marks: Array = []) -> Button:
	var node: Button = cell(stat_bar(id, ratio, text, marks), func() -> void: pass, false, 0)
	node.theme_type_variation = "GhostButton"
	node.toggle_mode = false
	node.pressed.connect(func() -> void: Hint.above(node, hint))
	node.accessibility_name = hint
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


## Chữ nhỏ tối đa hai dòng ở giữa ô lưới; chỉ xuống dòng giữa hai từ.
static func small_caption(text: String) -> Label:
	var node: Label = paragraph(text, "SoftLabel", 84)
	node.autowrap_mode = TextServer.AUTOWRAP_WORD
	sized(node, SMALLEST)
	node.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	node.custom_minimum_size.y = 50 * Settings.text_scale
	node.max_lines_visible = 2
	node.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	return node


static func button(text: String, action: Callable, variation: String = "") -> Button:
	var node: Button = Button.new()
	node.text = text
	node.theme_type_variation = variation
	node.custom_minimum_size = Vector2(170, TOUCH) if variation == "PrimaryButton" else Vector2(130, 64)
	node.focus_mode = Control.FOCUS_ALL
	node.pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.PRIMARY if variation == "PrimaryButton" else AudioManager.Cue.TAP)
		if action.is_valid():
			action.call())
	Juice.pressable(node, 0.98 if variation == "CellButton" else 0.94)
	Juice.explain_lock(node)
	return WriteLock.guard(node) if WriteLock.sends(action) else node


## Cho nút co theo chỗ còn lại: chữ nhỏ dần tới [constant SMALLEST], hết cỡ mới cắt bằng dấu ba chấm.
static func flexible(node: Button, least: float = 130.0) -> Button:
	var full: int = ThemeDB.get_project_theme().get_font_size("font_size", node.theme_type_variation if not node.theme_type_variation.is_empty() else &"Button")
	var fit: Callable = func() -> void:
		# Chừa vài px: cỡ chữ là số nguyên nên bề ngang thật không co đúng theo tỷ lệ, sát quá thì mất chữ cuối.
		var room: float = node.size.x - node.get_theme_stylebox("normal").get_minimum_size().x - 8.0
		var wide: float = node.get_theme_font("font").get_string_size(node.text, HORIZONTAL_ALIGNMENT_LEFT, -1, full).x
		node.add_theme_font_size_override("font_size", clampi(floori(full * room / maxf(1.0, wide)), SMALLEST, full))
	node.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	node.custom_minimum_size.x = least
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.resized.connect(fit)
	return node


## Chữ một dòng chịu cắt gọn khi hết chỗ, còn lại tối thiểu [param least] px.
static func trimmed(node: Label, least: float = 60.0) -> Label:
	node.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	node.custom_minimum_size.x = least
	return node


## Nút đóng hoặc lùi vẽ bằng nét, vì dấu × và ‹ của phông chữ quá nhỏ để nhận ra nhanh.
static func glyph_button(kind: String, spoken_key: String, action: Callable) -> Button:
	var node: Button = button("", action)
	node.custom_minimum_size = Vector2(76, 64)
	node.accessibility_name = I18n.t(spoken_key)
	var glyph: Glyph = Glyph.new(kind, Palette.WOOD_DARK, 34)
	node.add_child(glyph)
	glyph.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	glyph.position.y -= 2
	return node


## Nút ký hiệu − và +. Tên đọc cho trình đọc màn hình đi kèm vì chữ chỉ là ký hiệu.
static func symbol_button(symbol: String, spoken_key: String, action: Callable) -> Button:
	var node: Button = button(symbol, action)
	node.custom_minimum_size = Vector2(80, 64)
	node.add_theme_font_size_override("font_size", 40)
	node.accessibility_name = I18n.t(spoken_key)
	return node


## Nút tròn có ảnh, vùng chạm ít nhất 80 px.
static func round_button(icon: Texture2D, caption: String, action: Callable, size: float = 92.0) -> Button:
	var node: Button = button("", action, "RoundButton")
	node.custom_minimum_size = Vector2(size, size)
	node.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.tooltip_text = caption
	node.accessibility_name = caption
	var art: TextureRect = image(icon, size * 0.56)
	art.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	art.position -= Vector2(0, size * 0.03)
	node.add_child(art)
	return node


static func image(texture: Texture2D, size: float) -> TextureRect:
	var node: TextureRect = TextureRect.new()
	node.texture = texture
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.custom_minimum_size = Vector2(size, size)
	node.size = Vector2(size, size)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func row(separation: int = 12) -> HBoxContainer:
	var node: HBoxContainer = HBoxContainer.new()
	node.add_theme_constant_override("separation", separation)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func column(separation: int = 12) -> VBoxContainer:
	var node: VBoxContainer = VBoxContainer.new()
	node.add_theme_constant_override("separation", separation)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func spacer() -> Control:
	var node: Control = Control.new()
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_EXPAND_FILL
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func panel(variation: String, content: Control) -> PanelContainer:
	var node: PanelContainer = PanelContainer.new()
	node.theme_type_variation = variation
	node.add_child(content)
	return node


static func scroll(content: Control) -> ScrollContainer:
	var node: ScrollContainer = ScrollContainer.new()
	node.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_EXPAND_FILL
	node.scroll_deadzone = 12
	node.scroll_hint_mode = ScrollContainer.SCROLL_HINT_MODE_ALL
	content.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	pass_drags(content)
	node.add_child(content)
	return node


## Ô chạm được chứa nội dung tùy ý. [param chosen] tô vàng nhạt; nội dung không nhận chạm riêng trừ nút con.
static func cell(content: Control, action: Callable, chosen: bool = false, margin: int = 12) -> Button:
	var node: Button = button("", action, "CellButton")
	node.toggle_mode = true
	node.set_pressed_no_signal(chosen)
	# Màn dựng lại sau lệnh; nếu không, ô phải giữ đúng trạng thái đã vẽ.
	node.toggled.connect(func(_on: bool) -> void: node.set_pressed_no_signal(chosen))
	var box: MarginContainer = MarginContainer.new()
	box.mouse_filter = Control.MOUSE_FILTER_IGNORE
	for side: String in ["left", "top", "right", "bottom"]:
		box.add_theme_constant_override("margin_" + side, margin)
	box.add_child(content)
	node.add_child(box)
	fill(box)
	var fit: Callable = func() -> void: node.custom_minimum_size = box.get_combined_minimum_size().max(Vector2(TOUCH, 64))
	box.minimum_size_changed.connect(fit)
	node.ready.connect(fit)
	return node


## Nhãn "Mới" ở góc trên phải của một ô.
static func new_mark() -> PanelContainer:
	var text: Label = sized(label(I18n.t("ui.bag.new"), "SceneLabel"), 16)
	text.add_theme_constant_override("outline_size", 0)
	var mark: PanelContainer = panel("BadgePanel", text)
	mark.mouse_filter = Control.MOUSE_FILTER_IGNORE
	mark.anchor_left = 1.0
	mark.anchor_right = 1.0
	mark.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	return mark


## Màn hoặc tab chưa có gì: hình lớn, một câu và nhiều nhất một nút dẫn đi tiếp, ở chính giữa phần còn trống.
static func empty(art: Control, text: String, action: Button = null) -> VBoxContainer:
	var node: VBoxContainer = column(14)
	node.alignment = BoxContainer.ALIGNMENT_CENTER
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_EXPAND_FILL
	art.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	node.add_child(art)
	var words: Label = paragraph(text, "SoftLabel", 260)
	words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	node.add_child(words)
	if action != null:
		action.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		node.add_child(action)
	return node


## Hàng tab hoặc bộ lọc; [param pick] nhận mã được chọn.
static func tabs(ids: Array[String], captions: PackedStringArray, current: String, pick: Callable, width: float = 150.0) -> HBoxContainer:
	var line: HBoxContainer = row()
	var crowded: bool = ids.size() >= MANY_TABS and (Settings.text_scale > 1.2 or "".join(captions).length() > LONG_TABS)
	for i: int in ids.size():
		var node: Button = tab(captions[i], ids[i] == current, pick.bind(ids[i]), width)
		line.add_child(node)
		# Nhiều tab mà chữ to hoặc dài thì chia nhau bề ngang theo độ dài chữ, không đẩy cửa sổ rộng quá màn hình.
		if crowded:
			flexible(node, minf(width, LEAST_TAB))
			node.size_flags_stretch_ratio = maxf(6.0, captions[i].length())
	if crowded:
		line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return line


static func tab(caption: String, chosen: bool, action: Callable, width: float = 150.0) -> Button:
	var node: Button = button(caption, action, "TabButton")
	node.toggle_mode = true
	node.set_pressed_no_signal(chosen)
	node.toggled.connect(func(_on: bool) -> void: node.set_pressed_no_signal(chosen))
	node.custom_minimum_size.x = width
	return node


## Chân dung trong khung độ hiếm.
static func portrait(species_id: String, rarity: String, size: float) -> Control:
	return framed(image(Art.species(species_id), size * 0.84), rarity, size)


## Chân dung của một con rồng cụ thể: đúng tuổi, hình tiến hóa và gen đã biết.
static func dragon(state: DragonState, size: float) -> Control:
	return framed(Portraits.image(state, size * 0.84), state.rarity, size)


## Số giây giữa hai lần ánh sáng lướt qua khung (EMOTIONAL_REWARD_V1 §5).
const SHEEN: Dictionary[String, float] = {"Epic": 8.0, "Legendary": 6.0, "Mythic": 4.0}

static var _sheens: Dictionary[String, ShaderMaterial] = {}


static func framed(content: Control, rarity: String, size: float) -> Control:
	var frame: TextureRect = image(Art.rarity_frame(rarity), size)
	frame.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	frame.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	content.custom_minimum_size = Vector2.ONE * size * 0.84
	content.size = content.custom_minimum_size
	content.position = Vector2.ONE * size * 0.08
	frame.add_child(content)
	if SHEEN.has(rarity) and not Settings.reduced_motion:
		frame.material = _sheen(rarity)
	return frame


## Một vật liệu chung cho mỗi bậc, để cả danh sách lướt sáng cùng nhịp.
static func _sheen(rarity: String) -> ShaderMaterial:
	if not _sheens.has(rarity):
		var made: ShaderMaterial = ShaderMaterial.new()
		made.shader = preload("res://shaders/rarity_frame.gdshader")
		made.set_shader_parameter(&"every", SHEEN[rarity])
		made.set_shader_parameter(&"light", RarityGlow.LIGHT[rarity].lightened(0.55))
		_sheens[rarity] = made
	return _sheens[rarity]


## Ảnh nguyên tố kèm tên.
static func element(id: String, size: float = 30.0) -> HBoxContainer:
	var line: HBoxContainer = row(6)
	line.add_child(image(Art.element(id), size))
	line.add_child(label(I18n.t("element." + id), "NumberLabel"))
	return line


static func rarity(id: String) -> Label:
	var node: Label = label(I18n.t("rarity." + id), "NumberLabel")
	node.add_theme_color_override("font_color", Contrast.ink(Palette.RARITY[id]))
	return node


## Nguyên tố và độ hiếm trên một dòng ở giữa thẻ. Trứng lai chưa nở thì máy chủ giấu cả hai.
static func traits(element_id: String, rarity_id: String) -> HBoxContainer:
	var line: HBoxContainer = row(16)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	if not element_id.is_empty():
		line.add_child(element(element_id))
	if not rarity_id.is_empty():
		line.add_child(rarity(rarity_id))
	return line


## Tiêu đề một khu: tên, con số đi kèm và chỗ cho một nút ở mép phải.
static func section(title: String, count: String = "", action: Button = null) -> HBoxContainer:
	var line: HBoxContainer = row(10)
	line.add_child(label(title, "HeadingLabel"))
	if not count.is_empty():
		line.add_child(label(count, "SoftLabel"))
	line.add_child(spacer())
	if action != null:
		line.add_child(action)
	return line


## Dòng "nhãn … giá trị" trải hết bề ngang.
static func fact(caption: String, value: String, variation: String = "NumberLabel") -> HBoxContainer:
	var line: HBoxContainer = row()
	var name: Label = label(caption, "SoftLabel")
	name.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(name)
	line.add_child(label(value, variation, HORIZONTAL_ALIGNMENT_RIGHT))
	return line


## Chọn số lượng: −, số, +, Tối đa. [param change] nhận số mới.
static func stepper(value: int, most: int, change: Callable) -> HBoxContainer:
	var line: HBoxContainer = row(10)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	var less: Button = symbol_button("−", "ui.reason.quantity_min", change.bind(value - 1))
	less.disabled = value <= 1
	line.add_child(less)
	var count: Label = label(I18n.number(value), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER)
	count.custom_minimum_size.x = 90
	line.add_child(count)
	var more: Button = symbol_button("+", "ui.reason.quantity_max", change.bind(value + 1))
	more.disabled = value >= most
	line.add_child(more)
	var all: Button = button(I18n.t("ui.bag.max"), change.bind(most))
	all.disabled = value >= most
	line.add_child(all)
	return line


## Cột có bề rộng theo tỷ lệ trong một hàng.
static func share(node: Control, ratio: float) -> Control:
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_EXPAND_FILL
	node.size_flags_stretch_ratio = ratio
	return node


## Dòng tài nguyên: ảnh và số. Khi có [param state], số thiếu hiện đỏ.
static func amounts(values: Dictionary[String, int], state: IslandState = null) -> HBoxContainer:
	var line: HBoxContainer = row(14)
	_add_amounts(line, values, state)
	return line


## Giá nhiều loại tài nguyên: cho xuống dòng giữa các cặp hình và số.
static func amount_flow(values: Dictionary[String, int], state: IslandState = null) -> HFlowContainer:
	var flow := HFlowContainer.new()
	flow.mouse_filter = Control.MOUSE_FILTER_IGNORE
	flow.add_theme_constant_override("h_separation", 14)
	flow.add_theme_constant_override("v_separation", 4)
	_add_amounts(flow, values, state)
	return flow


static func _add_amounts(line: Container, values: Dictionary[String, int], state: IslandState) -> void:
	for id: String in values:
		var pair: HBoxContainer = row(5)
		pair.add_child(image(Art.resource_icon(id), 32))
		var missing: bool = state != null and state.balance(id) < values[id]
		pair.add_child(label(I18n.number(values[id]), "ErrorLabel" if missing else "NumberLabel"))
		line.add_child(pair)


## Phần thưởng nối tiếp, tự xuống dòng. Từ năm món trở lên thì vật phẩm chỉ còn hình và số.
static func rewards(list: Array[Reward]) -> HFlowContainer:
	var line: HFlowContainer = HFlowContainer.new()
	line.add_theme_constant_override("h_separation", 14)
	line.add_theme_constant_override("v_separation", 4)
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for reward: Reward in list:
		line.add_child(_reward(reward, list.size() < 5))
	return line


## Phần thưởng thành ô vuông có hình và số, tự xuống dòng. Chạm một ô để xem tên.
## Viền trắng bo góc quanh ảnh chân dung vuông, để góc ảnh không lộ ra trên ô bo tròn.
static func sticker(art: Control) -> Control:
	var ring: Panel = Panel.new()
	ring.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var box: StyleBoxFlat = StyleBoxFlat.new()
	box.draw_center = false
	box.border_color = Palette.PANEL
	box.set_border_width_all(5)
	box.set_corner_radius_all(15)
	box.set_expand_margin_all(2)
	ring.add_theme_stylebox_override("panel", box)
	art.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	art.add_child(ring)
	ring.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return art


static func reward_flow(list: Array[Reward], least: float = 76.0) -> HFlowContainer:
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 8 if least > 70.0 else 4)
	flow.add_theme_constant_override("v_separation", 8 if least > 70.0 else 4)
	flow.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for reward: Reward in list:
		flow.add_child(reward_tile(reward, least))
	return flow


static func reward_tile(reward: Reward, least: float = 76.0) -> Button:
	var node: Button = button("", func() -> void: pass, "CellButton")
	node.pressed.connect(func() -> void: Hint.above(node, node.accessibility_name))
	# Chữ lớn thì ô lớn theo, để số không đè hết hình.
	var side: float = least * clampf(Settings.text_scale, 1.0, 1.3)
	node.custom_minimum_size = Vector2(side, side)
	node.accessibility_name = "%s ×%s" % [reward_name(reward), I18n.number(reward.qty)]
	var icon: Control = reward_icon(reward, least - 30.0)
	node.add_child(icon)
	icon.set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	icon.position.y = 6
	var count: Label = label(I18n.compact(reward.qty), "BarLabel", HORIZONTAL_ALIGNMENT_RIGHT)
	node.add_child(count)
	count.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	count.offset_left = 4
	count.offset_right = -6
	count.grow_vertical = Control.GROW_DIRECTION_BEGIN
	count.offset_bottom = -4
	# Đợi nhãn nhận phông của giao diện rồi chừa chỗ cho số dưới hình.
	var fit := func() -> void:
		var text_size := count.get_combined_minimum_size()
		var height := icon.position.y + icon.get_combined_minimum_size().y + text_size.y + 4.0
		node.custom_minimum_size = Vector2.ONE * maxf(side, maxf(height, text_size.x + 10.0))
		count.offset_top = -text_size.y - 4.0
	count.ready.connect(fit)
	count.minimum_size_changed.connect(fit)
	return node


static func item(def: Catalog.Item, side: float) -> Control:
	return _picture(Art.item(def), "star", side)


static func gear(def: Catalog.Gear, side: float) -> Control:
	return _picture(Art.gear(def.id), "shield", side)


static func egg(species_id: String, side: float) -> Control:
	return _picture(Art.egg(species_id), "egg", side)


## Hình ở giữa ô; chưa có hình thì vẽ nét thay.
static func _picture(texture: Texture2D, spare: String, side: float) -> Control:
	if texture == null:
		return Glyph.new(spare, Palette.PLANK, side)
	var node: TextureRect = image(texture, side)
	node.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	return node


static func reward_icon(reward: Reward, side: float) -> Control:
	match reward.kind:
		Reward.Kind.ITEM:
			var def: Catalog.Item = Catalog.p1().item(reward.id)
			return item(def, side) if def != null else Glyph.new("star", Palette.WOOD, side)
		Reward.Kind.EGG:
			return egg(reward.id, side)
	var icon: Texture2D = Art.resource_icon(reward.id)
	return image(icon, side) if icon != null else Glyph.new("xp", Palette.XP, side) as Control


static func reward_name(reward: Reward) -> String:
	match reward.kind:
		Reward.Kind.ITEM:
			return I18n.name_of(Catalog.p1().item_name(reward.id))
		Reward.Kind.EGG:
			var species: Catalog.Species = Catalog.p1().species(reward.id)
			return I18n.t("ui.quest.egg", {"species": I18n.name_of(species.name) if species != null else ""})
	return I18n.t("res." + reward.id)


static func _reward(reward: Reward, named: bool) -> HBoxContainer:
	var pair: HBoxContainer = row(5)
	pair.add_child(reward_icon(reward, 32))
	var text: String = I18n.number(reward.qty)
	if reward.kind == Reward.Kind.EGG:
		text = reward_name(reward)
	elif reward.kind == Reward.Kind.ITEM and named:
		text = "%s ×%d" % [reward_name(reward), reward.qty]
	pair.add_child(label(text, "NumberLabel"))
	return pair


## Thanh chỉ số có ký hiệu và màu riêng, để phân biệt được mà không phải đọc chữ.
## [param marks] là các ngưỡng phần trăm cần vạch trên thanh.
static func stat_bar(id: String, ratio: float, text: String, marks: Array = []) -> HBoxContainer:
	var tints: Dictionary[String, Color] = {"satiety": Palette.HUNGER, "energy": Palette.ENERGY, "health": Palette.HEALTH}
	var line: HBoxContainer = row(8)
	line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(Glyph.of_stat(id, 30))
	var gauge: ProgressBar = bar(ratio, text, tints.get(id, Palette.XP) as Color)
	if not marks.is_empty():
		gauge.draw.connect(func() -> void:
			for mark: int in marks:
				var x: float = gauge.size.x * mark / 100.0
				gauge.draw_line(Vector2(x, 6), Vector2(x, gauge.size.y - 6), Color(Palette.TEXT, 0.45), 2))
	line.add_child(gauge)
	return line


static func bar(ratio: float, text: String = "", tint: Color = Palette.MOSS) -> ProgressBar:
	var node: ProgressBar = ProgressBar.new()
	node.max_value = 1.0
	node.step = 0.001
	node.value = clampf(ratio, 0.0, 1.0)
	node.show_percentage = false
	node.custom_minimum_size = Vector2(120, 34)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if tint != Palette.MOSS:
		node.add_theme_stylebox_override("fill", _fill(tint))
		if Settings.colorblind:
			node.draw.connect(_pattern.bind(node, tint))
	if not text.is_empty():
		var caption: Label = label(text, "BarLabel", HORIZONTAL_ALIGNMENT_CENTER)
		caption.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		node.add_child(caption)
	return node


## Hoa văn riêng của từng thanh ở chế độ mù màu: đói gạch chéo, năng lượng chấm tròn, sức khỏe kẻ dọc.
static func _pattern(node: ProgressBar, tint: Color) -> void:
	var wide: float = node.size.x * node.ratio - 14
	var tall: float = node.size.y - 14
	var dark: Color = Color(tint.darkened(0.55), 0.75)
	var x: float = 14
	while x < wide:
		match tint:
			Palette.HUNGER: node.draw_line(Vector2(x, 7 + tall), Vector2(minf(x + tall * 0.6, wide), 7), dark, 3, true)
			Palette.ENERGY: node.draw_circle(Vector2(x, node.size.y / 2 + (tall / 5 if int(x / 11) % 2 == 0 else -tall / 5)), 2.6, dark, true, -1, true)
			Palette.HEALTH: node.draw_line(Vector2(x, 7), Vector2(x, 7 + tall), dark, 3, true)
		x += 11


## Ruột thanh theo màu, mỗi màu dựng một lần.
static func _fill(tint: Color) -> StyleBox:
	if not _fills.has(tint):
		_fills[tint] = (ThemeDB.get_project_theme().get_stylebox("fill", "ProgressBar") as PaintedBox).dyed(tint)
	return _fills[tint]


## Nút nằm trong vùng cuộn phải chuyển tiếp cú kéo, nếu không vuốt trên nút sẽ không cuộn.
## Số cột của một lưới: [param most] ở cỡ chữ thường, ít hơn khi chữ lớn để tên còn đọc được.
static func columns(most: int) -> int:
	return maxi(1, floori(most * 1.3 / Settings.text_scale)) if Settings.is_large_text() else most


## Để cú kéo bắt đầu trên nút vẫn tới được vùng cuộn bên ngoài.
## Hình tự nhận cú kéo, như bản vẽ đảo, nằm trong nhóm [constant KEEPS_DRAGS] và được chừa ra.
static func pass_drags(node: Node) -> void:
	if node.is_in_group(KEEPS_DRAGS):
		return
	var control: Control = node as Control
	if control != null and control.mouse_filter == Control.MOUSE_FILTER_STOP:
		control.mouse_filter = Control.MOUSE_FILTER_PASS
	for child: Node in node.get_children():
		pass_drags(child)


## Chạy [param action] ngay, hoặc khi ngón tay nhấc lên nếu đang chạm. Đảo có thể đổi giữa lúc nhấn và lúc nhấc;
## dựng lại màn đúng lúc đó sẽ thay mất nút đang nhấn và cú chạm bị mất.
static func when_released(owner: Node, action: Callable) -> void:
	while Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT):
		if not is_instance_valid(owner) or not owner.is_inside_tree():
			return
		await owner.get_tree().process_frame
	if is_instance_valid(owner):
		action.call()


static func clear(node: Node) -> void:
	for child: Node in node.get_children():
		node.remove_child(child)
		child.queue_free()


static func fill(node: Control) -> void:
	node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

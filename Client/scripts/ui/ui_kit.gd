class_name UiKit
extends RefCounted
## Khối dựng giao diện dùng chung. Hình dáng nằm ở theme, ở đây chỉ ghép nút, chữ và ảnh.

const TOUCH: float = 80.0


static func label(text: String, variation: String = "", align: HorizontalAlignment = HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var node: Label = Label.new()
	node.text = text
	node.theme_type_variation = variation
	node.horizontal_alignment = align
	node.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## Chữ xuống dòng; cần bề rộng tối thiểu để container tính đúng chiều cao.
static func paragraph(text: String, variation: String = "", width: float = 0.0) -> Label:
	var node: Label = label(text, variation)
	node.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	node.custom_minimum_size.x = width
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


static func button(text: String, action: Callable, variation: String = "") -> Button:
	var node: Button = Button.new()
	node.text = text
	node.theme_type_variation = variation
	node.custom_minimum_size = Vector2(170, TOUCH) if variation == "PrimaryButton" else Vector2(130, 64)
	node.focus_mode = Control.FOCUS_ALL
	node.pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.PRIMARY if variation == "PrimaryButton" else AudioManager.Cue.TAP)
		action.call())
	return node


## Nút đóng (×) hoặc lùi (‹). Tên đọc cho trình đọc màn hình đi kèm vì chữ chỉ là ký hiệu.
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
	var art: TextureRect = image(icon, size * 0.62)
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
	content.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.add_child(content)
	return node


## Dòng tài nguyên: ảnh và số. Khi có [param state], số thiếu hiện đỏ.
static func amounts(values: Dictionary[String, int], state: IslandState = null) -> HBoxContainer:
	var line: HBoxContainer = row(14)
	for id: String in values:
		var pair: HBoxContainer = row(5)
		pair.add_child(image(Art.resource_icon(id), 32))
		var missing: bool = state != null and state.balance(id) < values[id]
		pair.add_child(label(I18n.number(values[id]), "ErrorLabel" if missing else "NumberLabel"))
		line.add_child(pair)
	return line


static func rewards(list: Array[Reward]) -> HBoxContainer:
	var line: HBoxContainer = row(14)
	for reward: Reward in list:
		line.add_child(_reward(reward))
	return line


## Phần thưởng tự xuống dòng khi khung hẹp.
static func reward_flow(list: Array[Reward]) -> HFlowContainer:
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 16)
	flow.add_theme_constant_override("v_separation", 2)
	flow.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for reward: Reward in list:
		flow.add_child(_reward(reward))
	return flow


static func _reward(reward: Reward) -> HBoxContainer:
	var pair: HBoxContainer = row(5)
	match reward.kind:
		Reward.Kind.RESOURCE:
			var icon: Texture2D = Art.resource_icon(reward.id)
			if icon != null:
				pair.add_child(image(icon, 32))
				pair.add_child(label(I18n.number(reward.qty), "NumberLabel"))
			else:
				pair.add_child(label("%s %s" % [I18n.number(reward.qty), I18n.t("res." + reward.id)], "NumberLabel"))
		Reward.Kind.ITEM:
			pair.add_child(label("%s ×%d" % [I18n.name_of(Catalog.p1().item_name(reward.id)), reward.qty], "NumberLabel"))
		Reward.Kind.EGG:
			var species: Catalog.Species = Catalog.p1().species(reward.id)
			pair.add_child(label(I18n.t("ui.quest.egg", {"species": I18n.name_of(species.name) if species != null else ""}), "NumberLabel"))
	return pair


static func bar(ratio: float, text: String = "") -> ProgressBar:
	var node: ProgressBar = ProgressBar.new()
	node.max_value = 1.0
	node.step = 0.001
	node.value = clampf(ratio, 0.0, 1.0)
	node.show_percentage = false
	node.custom_minimum_size = Vector2(120, 34)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if not text.is_empty():
		var caption: Label = label(text, "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
		caption.add_theme_font_size_override("font_size", 20)
		caption.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		node.add_child(caption)
	return node


static func clear(node: Node) -> void:
	for child: Node in node.get_children():
		node.remove_child(child)
		child.queue_free()


static func fill(node: Control) -> void:
	node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

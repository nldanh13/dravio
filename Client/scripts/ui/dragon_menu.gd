class_name DragonMenu
extends Control
## Vòng nút gợi ý trên đầu con rồng vừa chạm: vuốt ve, trổ tài, trêu bạn, ném bóng, tắm biển.
## Chỉ hiện trò con rồng đang nhận lời được. Mở cùng thẻ nhanh và đóng cùng thẻ.

const SIDE: float = 84.0
const STEP: float = 112.0
## Hai nút ngoài cùng thấp hơn nút giữa chừng này.
const BEND: float = 12.0
const EDGE: float = 16.0
## Chừa thanh tài nguyên ở trên.
const TOP: float = 110.0
## Khoảng cách từ chân rồng tới nút khi nút nằm bên dưới.
const UNDER: float = 36.0
const TICK: float = 0.3

const LOOKS: Dictionary[String, String] = {"stroke": "heart", "show_off": "star", "tease": "laugh", "fetch": "ball", "bathe": "wave"}
## Trò diễn xa thẻ thì đóng thẻ cho thoáng.
const ROAMING: PackedStringArray = ["tease", "fetch", "bathe"]

var _camera: IslandCamera
var _pranks: DragonPranks
var _card: BottomCard
var _view: DragonView
var _shown: PackedStringArray = []
var _next: float = 0.0


func _init(camera: IslandCamera, pranks: DragonPranks, card: BottomCard) -> void:
	_camera = camera
	_pranks = pranks
	_card = card
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	hide()
	set_process(false)


func open(view: DragonView) -> void:
	_view = view
	_shown = []
	_refresh()


func shut() -> void:
	_view = null
	_shown = []
	hide()
	set_process(false)


func _process(delta: float) -> void:
	if not is_instance_valid(_view) or _view.is_queued_for_deletion() or not _card.visible:
		shut()
		return
	_next -= delta
	if _next <= 0.0:
		_refresh()
	_follow()


func _refresh() -> void:
	_next = TICK
	# Đứng yên chờ, để nút không chạy theo ngón tay.
	_view.attend(2.0)
	var offers: PackedStringArray = _pranks.offers(_view)
	if offers == _shown:
		return
	var first: bool = _shown.is_empty()
	_shown = offers
	UiKit.clear(self)
	for trick: String in offers:
		add_child(_button(trick))
	visible = not offers.is_empty()
	set_process(true)
	_follow()
	if first:
		for node: Node in get_children():
			Juice.pop_in(node as Control, 0.6)


func _button(trick: String) -> Control:
	var words: String = I18n.t("ui.dplay." + trick)
	var node: Button = UiKit.button("", _ask.bind(trick), "RoundButton")
	node.name = trick
	node.custom_minimum_size = Vector2(SIDE, SIDE)
	node.size = node.custom_minimum_size
	node.accessibility_name = words
	var tint: Color = {"stroke": Palette.HEALTH, "fetch": Palette.HEALTH, "bathe": Palette.ENERGY}.get(trick, Palette.HONEY)
	var glyph: Glyph = Glyph.new(LOOKS[trick], tint, SIDE * 0.5)
	node.add_child(glyph)
	glyph.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	glyph.position.y -= 2
	var caption: Label = UiKit.label(words, "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER)
	UiKit.sized(caption, 18)
	caption.set_anchors_preset(Control.PRESET_CENTER_BOTTOM)
	caption.grow_horizontal = Control.GROW_DIRECTION_BOTH
	caption.grow_vertical = Control.GROW_DIRECTION_END
	for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM] as Array[Side]:
		caption.set_offset(side, 0.0)
	node.add_child(caption)
	return node


func _ask(trick: String) -> void:
	var view: DragonView = _view
	if not is_instance_valid(view):
		return
	if ROAMING.has(trick):
		_card.close()
	_pranks.ask(view, trick)


## Xếp nút thành vòng cung trên đầu rồng, hết chỗ thì xuống dưới chân. Không ra khỏi màn và không đè lên thẻ.
func _follow() -> void:
	if not visible:
		return
	var step: float = STEP * clampf(Settings.text_scale, 1.0, 1.25)
	var count: int = get_child_count()
	var wide: float = step * (count - 1) + SIDE
	var tall: float = SIDE + 30.0 * Settings.text_scale + BEND
	var room: Vector2 = get_parent_area_size()
	var head: Vector2 = _camera.unproject_position(_view.global_position + Vector3.UP * (_view.model().height + 0.5)) - global_position
	var feet: Vector2 = _camera.unproject_position(_view.global_position) - global_position
	var lowest: float = _card.position.y - tall - EDGE
	var middle: float = clampf(head.x, wide / 2 + EDGE, maxf(wide / 2 + EDGE, room.x - wide / 2 - EDGE))
	var top: float = clampf(head.y - tall, minf(TOP, lowest), maxf(TOP, lowest))
	if head.y - tall < TOP and feet.y + UNDER < lowest:
		top = feet.y + UNDER
	for i: int in count:
		var off: float = i - (count - 1) / 2.0
		var node: Control = get_child(i)
		node.position = Vector2(middle + off * step - SIDE / 2, top + absf(off) * BEND)

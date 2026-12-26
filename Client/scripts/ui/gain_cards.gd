class_name GainCards
extends BoxContainer
## Quà vừa nhận bật ra thành thẻ "+n tên" có hình ngay trên chỗ vừa chạm, đứng một lát rồi bay lên (S62).
## Không nhận chạm nên không chặn việc đang làm. Đang mở cửa sổ hay có bảng mừng thì thẻ xếp thành một hàng
## ở mép trên, vì đứng ngay chỗ chạm sẽ che chữ người chơi đang đọc.

## Hàng thẻ vừa chiếm chỗ của dòng báo ở mép trên.
signal lined_up

const MOST: int = 5
const STEP: float = 0.07
const STAY: float = 1.3
const RISE: float = 0.35
const ICON: float = 36.0
## Khoảng hở giữa ngón tay và thẻ dưới cùng, và lề màn.
const CLEAR: float = 44.0
const EDGE: float = 16.0
## Hàng thẻ ở mép trên: trong thanh tiêu đề cửa sổ, hoặc dưới dải tài nguyên của đảo.
const IN_TITLE: float = 34.0
const UNDER_HUD: float = 90.0

var _tween: Tween


func _init() -> void:
	vertical = true
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_theme_constant_override("separation", 6)
	hide()


func _ready() -> void:
	# Thanh tiêu đề và dải tài nguyên cao khác nhau: mở hay đóng cửa sổ thì hàng thẻ đổi chỗ theo.
	Router.opened.connect(func(_screen: Control) -> void: _settle())
	Router.emptied.connect(_settle)


func _settle() -> void:
	if in_lane():
		position.y = top()


## [param at] là chỗ ngón tay vừa chạm; [param aside] là né lên mép trên.
func pop(list: Array[Reward], at: Vector2, aside: bool = false) -> void:
	if _tween != null:
		_tween.kill()
	UiKit.clear(self)
	modulate.a = 1.0
	vertical = not aside
	for reward: Reward in list.slice(0, MOST if list.size() <= MOST else MOST - 1):
		var text: String = "+" + I18n.number(reward.qty)
		# Nhiều món trên một hàng thì hình đã đủ nói là gì.
		if not aside or list.size() == 1:
			text += " " + UiKit.reward_name(reward)
		add_child(_card(UiKit.reward_icon(reward, ICON), text))
	if list.size() > MOST:
		add_child(_card(null, I18n.t("ui.reward.more", {"n": str(list.size() - MOST + 1)})))
	reset_size()
	# Vị trí chạm tính theo màn hình, còn thẻ nằm trong vùng an toàn của đảo.
	var area := get_parent() as SafeArea
	var room := get_viewport_rect().size
	if area != null:
		room = area.size
		at = area.make_canvas_position_local(at)
	var corner: Vector2 = at - Vector2(size.x / 2, size.y + CLEAR)
	if aside:
		corner = Vector2((room.x - size.x) / 2, top())
	position = corner.clamp(Vector2(EDGE, EDGE), (room - size - Vector2(EDGE, EDGE)).max(Vector2(EDGE, EDGE)))
	show()
	if aside:
		lined_up.emit()
	_tween = create_tween()
	if Settings.reduced_motion:
		_tween.tween_callback(hide).set_delay(STAY)
		return
	for i: int in get_child_count():
		var card: Control = get_child(i)
		card.modulate.a = 0.0
		card.create_tween().tween_callback(Juice.pop_in.bind(card, 0.7)).set_delay(i * STEP)
	_tween.tween_interval(STAY + get_child_count() * STEP)
	_tween.tween_property(self, "position:y", -70.0 if vertical else -14.0, RISE).as_relative().set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	_tween.parallel().tween_property(self, "modulate:a", 0.0, RISE)
	_tween.tween_callback(hide)


## Bảng mừng vừa hiện đè lên thẻ thì thẻ dời lên trên.
func step_aside() -> void:
	if visible and vertical:
		vertical = false
		reset_size()
		position = Vector2(((get_parent() as Control).size.x - size.x) / 2, top())
		lined_up.emit()


## Đang nằm đúng chỗ của dòng báo.
func in_lane() -> bool:
	return visible and not vertical


static func top() -> float:
	return UNDER_HUD if Router.depth() == 0 else IN_TITLE


static func _card(icon: Control, text: String) -> PanelContainer:
	var line: HBoxContainer = UiKit.row(8)
	if icon != null:
		line.add_child(icon)
	line.add_child(UiKit.label(text, "ToastLabel"))
	var panel: PanelContainer = UiKit.panel("ToastPanel", line)
	panel.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	for part: Node in [panel, line]:
		(part as Control).mouse_filter = Control.MOUSE_FILTER_IGNORE
	return panel

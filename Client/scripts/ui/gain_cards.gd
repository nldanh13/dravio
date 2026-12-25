class_name GainCards
extends VBoxContainer
## Quà vừa nhận bật ra thành thẻ "+n tên" có hình ngay trên chỗ vừa chạm, đứng một lát rồi bay lên (S62).
## Không nhận chạm nên không chặn việc đang làm.

const MOST: int = 5
const STEP: float = 0.07
const STAY: float = 1.3
const RISE: float = 0.35
const ICON: float = 36.0
## Khoảng hở giữa ngón tay và thẻ dưới cùng, và lề màn.
const CLEAR: float = 44.0
const EDGE: float = 16.0

var _tween: Tween


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_theme_constant_override("separation", 6)
	hide()


## [param at] là chỗ ngón tay vừa chạm.
func pop(list: Array[Reward], at: Vector2) -> void:
	if _tween != null:
		_tween.kill()
	UiKit.clear(self)
	modulate.a = 1.0
	for reward: Reward in list.slice(0, MOST if list.size() <= MOST else MOST - 1):
		add_child(_card(UiKit.reward_icon(reward, ICON), "+%s %s" % [I18n.number(reward.qty), UiKit.reward_name(reward)]))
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
	position = corner.clamp(Vector2(EDGE, EDGE), (room - size - Vector2(EDGE, EDGE)).max(Vector2(EDGE, EDGE)))
	show()
	_tween = create_tween()
	if Settings.reduced_motion:
		_tween.tween_callback(hide).set_delay(STAY)
		return
	for i: int in get_child_count():
		var card: Control = get_child(i)
		card.modulate.a = 0.0
		card.create_tween().tween_callback(Juice.pop_in.bind(card, 0.7)).set_delay(i * STEP)
	_tween.tween_interval(STAY + get_child_count() * STEP)
	_tween.tween_property(self, "position:y", position.y - 70, RISE).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
	_tween.parallel().tween_property(self, "modulate:a", 0.0, RISE)
	_tween.tween_callback(hide)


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

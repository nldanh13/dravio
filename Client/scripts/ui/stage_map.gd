class_name StageMap
extends Control
## Bản đồ hai mươi ải trên bức tranh quần đảo của chủ dự án: mỗi ải nằm đúng trên một bệ đá trong tranh.
## Bản đồ to hơn khung chứa thì kéo để xem tiếp, nên các bệ không bao giờ sát nhau quá mức chạm được.

const PICTURE: String = "res://assets/skins/dravio_v2/map.pve.jpg"
const RATIO: float = 16.0 / 9.0
## Hẹp hơn mức này thì hai ải gần nhau nhất sẽ đè vùng chạm.
const LEAST_WIDTH: float = 1120.0
## Ngón tay xê dịch dưới mức này vẫn là chạm chứ không phải kéo.
const TAP: float = 14.0
## Tâm bệ của từng ải trong tranh, tính theo khung 1600 × 900.
const SPOTS: Array[Vector2] = [
	Vector2(127, 812), Vector2(267, 743), Vector2(436, 773), Vector2(562, 670), Vector2(841, 794),
	Vector2(969, 711), Vector2(1149, 738), Vector2(1310, 615), Vector2(906, 569), Vector2(755, 483),
	Vector2(537, 432), Vector2(277, 412), Vector2(400, 257), Vector2(521, 191), Vector2(645, 261),
	Vector2(810, 178), Vector2(893, 278), Vector2(1021, 369), Vector2(1196, 320), Vector2(1313, 233),
]

signal chosen(stage: PveCatalog.Stage)
## Chạm vào biển hay đất trống.
signal missed

var _picture: Texture2D = load(PICTURE)
var _down: Vector2 = Vector2.INF


func _init(state: IslandState, selected: PveCatalog.Stage) -> void:
	mouse_filter = Control.MOUSE_FILTER_PASS
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		add_child(StageNode.new(stage, state, stage == selected, chosen.emit))


## Phủ kín [param room], giữ đúng tỉ lệ của tranh.
func fit(room: Vector2) -> void:
	var width: float = ceilf(maxf(LEAST_WIDTH, maxf(room.x, room.y * RATIO)))
	custom_minimum_size = Vector2(width, ceilf(width / RATIO))
	size = custom_minimum_size
	for i: int in get_child_count():
		(get_child(i) as Control).position = (spot(i) - StageNode.AREA / 2).round()
	queue_redraw()


## Tâm của ải thứ [param index] trên bản đồ đang hiện.
func spot(index: int) -> Vector2:
	return SPOTS[index] / 1600.0 * size.x


func _draw() -> void:
	draw_texture_rect(_picture, Rect2(Vector2.ZERO, size), false)


func _gui_input(event: InputEvent) -> void:
	var press: InputEventMouseButton = event as InputEventMouseButton
	if press == null or press.button_index != MOUSE_BUTTON_LEFT:
		return
	if press.pressed:
		_down = press.global_position
	elif _down.distance_to(press.global_position) < TAP and not _on_stage(press.global_position):
		missed.emit()


## Nút ải để cú chạm đi tiếp lên bản đồ cho kéo được, nên bản đồ phải tự bỏ qua cú chạm vào ải.
func _on_stage(at: Vector2) -> bool:
	return get_children().any(func(stage: Control) -> bool: return stage.get_global_rect().has_point(at))

extends IslandCamera
## Ở mức mở đảo, giữ đường chéo ô 3×3 gần 1/5 chiều cao màn hình.
## Giữ góc gốc khi xem cận cảnh hoặc toàn đảo. Không thay độ phân giải 3D.

const PLOT_DIAGONAL: float = 3.0 * sqrt(2.0)
const WIDTH_SHARE: float = 0.1125
const MIN_SHARE: float = 0.20
const MAX_SHARE: float = 0.21

var _base_fov: float


func _ready() -> void:
	super._ready()
	_base_fov = fov
	moved.connect(_frame)
	get_viewport().size_changed.connect(_frame)
	_frame()


func _frame() -> void:
	var size: Vector2 = get_viewport().get_visible_rect().size
	if size.x <= 0 or size.y <= 0:
		return
	# Camera giữ chiều cao. Đường chéo ngang của ô đất tại tâm song song với mặt phẳng ảnh.
	var share: float = clampf(WIDTH_SHARE * size.aspect(), MIN_SHARE, MAX_SHARE)
	var start_fov: float = rad_to_deg(2.0 * atan(PLOT_DIAGONAL / (2.0 * START_DISTANCE * share)))
	var weight: float = smoothstep(NEAR_DISTANCE, START_DISTANCE, distance())
	weight *= 1.0 - smoothstep(START_DISTANCE, OVERVIEW_FROM, distance())
	fov = lerpf(_base_fov, start_fov, weight)

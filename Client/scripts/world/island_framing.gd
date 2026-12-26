extends IslandCamera
## Ở mức mở đảo, giữ đường chéo ô 3×3 gần 1/5 chiều cao màn hình.
## Giữ góc gốc khi xem cận cảnh hoặc toàn đảo. Không thay độ phân giải 3D.

const PLOT_DIAGONAL: float = 3.0 * sqrt(2.0)
const WIDTH_SHARE: float = 0.1125
const MIN_SHARE: float = 0.20
# Ở cự ly mở 58, camera gốc chiếm 20,74% chiều cao. Giới hạn 21% sẽ phóng to trên màn rộng.
const MAX_SHARE: float = 0.205

var _base_fov: float
var _start_fov: float


func _ready() -> void:
	super._ready()
	_base_fov = fov
	_start_fov = fov
	moved.connect(_frame)
	get_viewport().size_changed.connect(_resize_frame)
	_resize_frame()


func _resize_frame() -> void:
	var size: Vector2 = get_viewport().get_visible_rect().size
	if size.x <= 0 or size.y <= 0:
		return
	# Camera giữ chiều cao. Đường chéo ngang của ô đất tại tâm song song với mặt phẳng ảnh.
	var share: float = clampf(WIDTH_SHARE * size.aspect(), MIN_SHARE, MAX_SHARE)
	_start_fov = rad_to_deg(2.0 * atan(PLOT_DIAGONAL / (2.0 * START_DISTANCE * share)))
	_frame()


func _frame() -> void:
	fov = _angle_at(distance())


func _angle_at(depth: float) -> float:
	var weight: float = smoothstep(NEAR_DISTANCE, START_DISTANCE, depth)
	weight *= 1.0 - smoothstep(START_DISTANCE, OVERVIEW_FROM, depth)
	return lerpf(_base_fov, _start_fov, weight)


## Bề rộng nhìn thấy tỉ lệ với cự ly nhân tan(nửa góc nhìn).
## Đổi cự ly theo tỉ lệ hai ngón mà bỏ qua góc nhìn sẽ làm ảnh trượt khỏi tay.
func _zoom(factor: float, screen: Vector2) -> void:
	if factor == 1.0:
		super._zoom(factor, screen)
		return
	var target: float = distance() * tan(deg_to_rad(fov) * 0.5) * factor
	var goal: float = target / tan(deg_to_rad(_base_fov) * 0.5)
	if goal > NEAR_DISTANCE and goal < OVERVIEW_FROM:
		# Bề rộng tăng liên tục. Chia đôi 16 lần cho sai số cự ly dưới 0,001.
		var lower: float = NEAR_DISTANCE
		var upper: float = OVERVIEW_FROM
		for i: int in 16:
			var mid: float = (lower + upper) * 0.5
			if mid * tan(deg_to_rad(_angle_at(mid)) * 0.5) < target:
				lower = mid
			else:
				upper = mid
		goal = (lower + upper) * 0.5
	# Camera gốc xử lý giới hạn, điểm neo dưới tay và cử chỉ đang diễn ra.
	super._zoom(goal / distance(), screen)

class_name PaceKeeper
extends Node
## Giữ nhịp khung hình của cảnh 3D theo cài đặt: mức chất lượng, số khung mỗi giây, và tự hạ độ phân giải khi máy hụt hơi.
## Chỉ cảnh 3D đổi độ phân giải; chữ và nút luôn vẽ đủ nét.

const LOW: String = "low"
const MEDIUM: String = "medium"
const HIGH: String = "high"
## Mỗi lần chỉ hạ một bậc (S55, AN-D09).
const STEPS: Array[float] = [1.0, 0.9, 0.85, 0.75]
## Giây của mỗi lượt đo, cũng là khoảng cách ngắn nhất giữa hai lần đổi.
const WINDOW: float = 10.0
## Dưới mức này so với nhịp mong muốn là hụt; trên mức kia là dư sức.
const SLOW: float = 0.85
const EASY: float = 0.97
## Số lượt dư sức liên tiếp trước khi thử nét lại, nhân đôi sau mỗi lần thử hỏng để hình không nhấp nháy.
const PATIENCE: int = 6
const GIB: float = 1073741824.0
## Có bóng nắng thì Godot vẽ nắng thành một lượt cộng riêng, sáng hơn hẳn khi không có. Tắt bóng thì nắng phải mạnh
## lên chừng này để đảo sáng như nhau ở mọi mức; đo bằng ảnh chụp cùng một góc, ban ngày lẫn ban đêm.
const FLAT_SUN: float = 3.5

var _sun: DirectionalLight3D
var _energy: float
var _step: int = 0
var _calm: int = 0
var _patience: int = PATIENCE
var _tried: bool = false
var _since: int = 0
var _frames: int = 0
var _focused: bool = true
var _paused: bool = false
var _applied: Array = []
var _easing: Tween


func _init(sun: DirectionalLight3D) -> void:
	_sun = sun
	_energy = sun.light_energy


func _ready() -> void:
	var timer: Timer = Timer.new()
	timer.wait_time = WINDOW
	timer.timeout.connect(_measure)
	add_child(timer)
	timer.start()
	Settings.changed.connect(_apply)
	Router.changed.connect(_set_frame_rate)
	_apply()


func _exit_tree() -> void:
	Engine.max_fps = 60


func _notification(what: int) -> void:
	# Tiêu điểm và trạng thái tạm dừng có thể đổi độc lập.
	match what:
		NOTIFICATION_APPLICATION_FOCUS_OUT: _focused = false
		NOTIFICATION_APPLICATION_FOCUS_IN: _focused = true
		NOTIFICATION_APPLICATION_PAUSED: _paused = true
		NOTIFICATION_APPLICATION_RESUMED: _paused = false
		_: return
	_restart()


## Mức thật sự dùng. "Tự động" chọn theo bộ nhớ máy: dưới 4 GB thấp, 4–6 GB trung, từ 8 GB cao (D21-Detail §7).
static func level(quality: String, memory: int) -> String:
	if quality != "auto":
		return quality
	# Máy báo ít hơn số ghi trên hộp vì hệ thống giữ lại một phần.
	if memory <= 0:
		return MEDIUM
	return LOW if memory < 3.4 * GIB else MEDIUM if memory < 6.8 * GIB else HIGH


static func memory() -> int:
	return OS.get_memory_info()["physical"]


static func frames_per_second() -> int:
	return 30 if Settings.battery_saver else Settings.fps


## Bậc kế tiếp sau một lượt đo; [param calm] là số lượt dư sức liên tiếp tính cả lượt này.
static func next_step(step: int, ratio: float, calm: int, patience: int) -> int:
	if ratio < SLOW:
		return mini(step + 1, STEPS.size() - 1)
	return maxi(step - 1, 0) if calm >= patience else step


func _apply() -> void:
	var chosen: String = level(Settings.quality, memory())
	var wanted: Array = [chosen, frames_per_second(), Settings.auto_performance]
	if wanted == _applied:
		return
	# Không để lượt chỉnh tự động đang chạy ghi đè độ phân giải vừa chọn.
	if _easing != null:
		_easing.kill()
		_easing = null
	_applied = wanted
	var view: Viewport = get_viewport()
	_sun.shadow_enabled = chosen != LOW and not Gpu.is_software()
	_sun.light_energy = _energy * (1.0 if _sun.shadow_enabled else FLAT_SUN)
	view.msaa_3d = Viewport.MSAA_DISABLED if chosen == LOW or Gpu.is_software() else Viewport.MSAA_2X if chosen == MEDIUM else Viewport.MSAA_4X
	# Nhìn từ xa thì bóng chỉ còn vài điểm ảnh, nên máy tầm trung thôi vẽ để bớt gần một nửa lượt vẽ.
	_sun.directional_shadow_max_distance = 90.0 if chosen == MEDIUM else 130.0
	# Máy yếu đổi sang lưới ít mặt sớm hơn. Cao hơn mức này thì mắt rồng bắt đầu méo.
	view.mesh_lod_threshold = 3.0 if chosen == LOW else 1.0
	RenderingServer.directional_shadow_atlas_set_size(4096 if chosen == HIGH else 2048, true)
	_step = 0
	_calm = 0
	_patience = PATIENCE
	_tried = false
	view.scaling_3d_scale = _base()
	_set_frame_rate()


## D21 §7.2. Chỉ giới hạn cửa sổ toàn màn hình, giữ lựa chọn của người chơi cho đảo và trận đấu.
func _set_frame_rate() -> void:
	var target := frames_per_second()
	Engine.max_fps = mini(target, 30) if Router.top() is GameWindow else target
	# Không dùng thời gian đảo nghỉ sau cửa sổ để điều chỉnh độ phân giải.
	_restart()


## Máy hạng thấp vẽ cảnh ở 75% ngay từ đầu.
func _base() -> float:
	return STEPS[-1] if _applied[0] == LOW else 1.0


func _restart() -> void:
	_since = Time.get_ticks_msec()
	_frames = Engine.get_frames_drawn()


func _measure() -> void:
	# Hệ thống có thể hạn chế số khung vẽ nhưng vẫn để đồng hồ chạy khi ở nền.
	if _paused or not _focused:
		return
	var seconds: float = (Time.get_ticks_msec() - _since) / 1000.0
	var drawn: int = Engine.get_frames_drawn() - _frames
	_restart()
	# Lượt vừa bị ngắt giữa chừng thì không nói lên điều gì.
	if get_viewport().disable_3d or not Settings.auto_performance or _applied[0] == LOW or seconds < WINDOW * 0.8 or seconds > WINDOW * 1.5:
		return
	var ratio: float = drawn / seconds / minf(frames_per_second(), _screen_rate())
	_calm = _calm + 1 if ratio >= EASY else 0
	var next: int = next_step(_step, ratio, _calm, _patience)
	if next == _step:
		return
	if next > _step and _tried:
		_patience *= 2
	_tried = next < _step
	_calm = 0
	_step = next
	if _easing != null:
		_easing.kill()
	_easing = create_tween()
	_easing.tween_property(get_viewport(), "scaling_3d_scale", STEPS[_step], 0.5)


static func _screen_rate() -> float:
	var rate: float = DisplayServer.screen_get_refresh_rate()
	return rate if rate > 0.0 else 60.0

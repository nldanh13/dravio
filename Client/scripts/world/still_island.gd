class_name StillIsland
extends CanvasLayer
## Đỡ tốn pin khi không ai nhìn đảo (D21-Detail §7.2, §7.3).
## Màn lớn che đảo thì thay cảnh 3D bằng một tấm hình chụp ngay lúc đó và cho đảo nghỉ; đóng màn thì đảo chạy tiếp.
## Rồng và người ở ngoài khung nhìn thì hoạt cảnh chỉ nhích thưa để vẫn đúng việc đang làm.

const TICK: float = 0.25
## Coi như còn trong khung nhìn nếu cách mép chưa tới phần này của màn hình, để kéo camera không gặp con nào đứng hình.
const MARGIN: float = 0.25

var _camera: Camera3D
var _objects: Node3D
var _dragons: Dictionary[String, DragonView]
var _people: IslandPeople
var _shot: SubViewport = SubViewport.new()
var _eye: Camera3D = Camera3D.new()
var _picture: TextureRect = TextureRect.new()
## Đảo đang nghỉ sau tấm hình.
var _still: bool = false
## Cảnh tiễn rồng che kín đảo bằng một khung 3D riêng, không cần chụp nền.
var _covered: bool = false


func _init(camera: Camera3D, objects: Node3D, dragons: Dictionary[String, DragonView], people: IslandPeople) -> void:
	# Trên cảnh 3D, dưới mọi giao diện.
	layer = -1
	_camera = camera
	_objects = objects
	_dragons = dragons
	_people = people


func _ready() -> void:
	_shot.render_target_update_mode = SubViewport.UPDATE_DISABLED
	_shot.size = Vector2i(2, 2)
	add_child(_shot)
	_shot.add_child(_eye)
	UiKit.fill(_picture)
	_picture.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_picture.texture = _shot.get_texture()
	add_child(_picture)
	_picture.hide()
	var clock: Timer = Timer.new()
	clock.wait_time = TICK
	clock.timeout.connect(_thin_out)
	add_child(clock)
	clock.start()
	Router.changed.connect(_look)
	get_tree().root.size_changed.connect(_on_resized)


func _exit_tree() -> void:
	_wake()


func is_still() -> bool:
	return _still


## Chỉ màn lớn mới che đảo; hộp nhỏ để đảo sống phía sau, còn trận đấu dùng chính khung 3D này.
static func hides_island(screen: Control) -> bool:
	return screen is GameWindow or screen is Farewell or (screen is HatchReveal and (screen as HatchReveal).covers_island())


func _look() -> void:
	var screen := Router.top()
	if not hides_island(screen):
		_wake()
		return
	var covered := screen is Farewell
	if _still and _covered == covered:
		return
	_wake()
	_rest(covered)


func _rest(covered: bool) -> void:
	_still = true
	_covered = covered
	if not covered:
		await _take()
		# Người chơi có thể đã đóng màn hoặc chuyển sang cảnh tiễn rồng.
		if not _still or _covered or not is_inside_tree():
			return
		_picture.show()
	get_viewport().disable_3d = true
	_objects.process_mode = Node.PROCESS_MODE_DISABLED


## Vẽ đảo một lần vào khung riêng, cùng góc nhìn và chất lượng.
func _take() -> void:
	var view: Viewport = get_viewport()
	_shot.size = get_tree().root.size
	_shot.world_3d = view.find_world_3d()
	_shot.msaa_3d = view.msaa_3d
	_shot.scaling_3d_scale = view.scaling_3d_scale
	_shot.mesh_lod_threshold = view.mesh_lod_threshold
	_eye.fov = _camera.fov
	_eye.near = _camera.near
	_eye.far = _camera.far
	_eye.global_transform = _camera.global_transform
	_eye.make_current()
	_shot.render_target_update_mode = SubViewport.UPDATE_ONCE
	# Hai nhịp thì chắc chắn đã qua một lần vẽ. Không chờ frame_post_draw vì chạy không màn hình thì nó không bao giờ tới.
	for i: int in 2:
		await get_tree().process_frame


func _wake() -> void:
	if not _still:
		return
	_still = false
	_covered = false
	get_viewport().disable_3d = false
	_objects.process_mode = Node.PROCESS_MODE_INHERIT
	_picture.hide()
	# Trả lại bộ nhớ của tấm hình.
	_shot.size = Vector2i(2, 2)


func _on_resized() -> void:
	if _still and not _covered:
		_take()


func _thin_out() -> void:
	if _still:
		return
	var frame: Vector2 = get_viewport().get_visible_rect().size
	for id: String in _dragons:
		_pace(_dragons[id].clips(), is_seen(_dragons[id].global_position, frame))
	for person: PersonView in _people.everyone():
		_pace(person.model.clips(), is_seen(person.global_position, frame))


func is_seen(spot: Vector3, frame: Vector2) -> bool:
	if _camera.is_position_behind(spot):
		return false
	return Rect2(Vector2.ZERO, frame).grow(frame.x * MARGIN).has_point(_camera.unproject_position(spot))


static func _pace(clips: AnimationPlayer, seen: bool) -> void:
	var mode: AnimationMixer.AnimationCallbackModeProcess = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_IDLE if seen else AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	if clips.callback_mode_process != mode:
		clips.callback_mode_process = mode
	# advance() vẫn đổi tư thế khi người chơi đã bật giảm chuyển động và clip đang tạm dừng.
	if not seen and clips.is_playing():
		clips.advance(TICK)

class_name NestScenes
extends Node3D
## Những cảnh ngắn quanh Tổ rồng (AN12 §1): bố mẹ cụng mũi khi bắt đầu lai, tới xem khi có trứng, chào con vừa nở.
## Chỉ để nhìn: đọc từ hai bản đảo liền nhau, không gửi gì. Cảnh chờ tới khi người chơi đóng hết màn con.

signal egg_changed

const GREET_REACH: float = 6.0
## Trứng lai nằm trong ổ chừng này giây rồi mới coi như đã cất vào kho.
const EGG_SECONDS: float = 22.0
const RING_TIME: float = 0.4
const RING_HOLD: float = 0.6
## Thử hẹn trước tổ, xa dần rồi lệch sang hai bên, mét.
const AWAY: Array[float] = [0.6, 1.4, 2.4]
const SIDEWAYS: Array[float] = [0.0, -1.5, 1.5]

## Trứng vừa lai ra đang nằm trong ổ.
var showing_egg: bool = false
var _paths: IslandPaths
var _dragons: Dictionary[String, DragonView]
## Bố mẹ của từng việc lai, theo mã việc.
var _pairs: Dictionary[String, PackedStringArray] = {}
var _state: IslandState
var _known: Dictionary[String, bool] = {}
var _waiting: Array[Callable] = []
var _opened: bool = false
var _eggs: int = 0
var _nest: String = ""
var _egg_timer: Timer = Timer.new()
## Chỗ hẹn của cặp đang tới tổ và số con đã tới.
var _middle: Vector3
var _arrived: int = 0


func _init(paths: IslandPaths, dragons: Dictionary[String, DragonView]) -> void:
	_paths = paths
	_dragons = dragons


func _ready() -> void:
	_egg_timer.one_shot = true
	_egg_timer.timeout.connect(_put_egg.bind(false))
	add_child(_egg_timer)
	Router.emptied.connect(_play)


## Gọi sau khi rồng trên đảo đã theo bản mới.
func refresh(state: IslandState) -> void:
	_state = state
	var nest: BuildingState = state.building_of_type(IslandState.NEST)
	_nest = nest.id if nest != null else ""
	var pairs: Dictionary[String, PackedStringArray] = {}
	for job: JobState in state.jobs_of(JobState.Kind.BREED):
		pairs[job.id] = job.parent_ids
	var known: Dictionary[String, bool] = {}
	for dragon: DragonState in state.dragons:
		known[dragon.id] = true
	if _opened and not _nest.is_empty():
		for id: String in pairs:
			if not _pairs.has(id):
				_waiting.append(_court.bind(pairs[id]))
		for id: String in _pairs:
			if not pairs.has(id) and state.eggs.size() > _eggs:
				_waiting.append(_brood.bind(_pairs[id]))
		for dragon: DragonState in state.dragons:
			if not _known.has(dragon.id) and not dragon.parent_ids.is_empty():
				_waiting.append(_welcome.bind(dragon.id, dragon.parent_ids))
	_pairs = pairs
	_known = known
	_eggs = state.eggs.size()
	_opened = true
	_play()


func _play() -> void:
	if not is_inside_tree() or Router.depth() > 0:
		return
	var scenes: Array[Callable] = _waiting
	_waiting = []
	for scene: Callable in scenes:
		scene.call()


## Bố mẹ tới đứng đối mặt cạnh tổ. Một bên bận hoặc không có đường thì chỉ hiện vòng sáng ở tổ.
func _court(parents: PackedStringArray) -> void:
	var pair: Array[DragonView] = _free(parents)
	if Settings.reduced_motion or not _paths.has_building(_nest):
		return
	if pair.size() == 2:
		var gap: float = pair[0].closeness(pair[1]) / 2
		var aside: Vector3 = _right() * gap
		# Ai ở bên trái thì tới bên trái, khỏi đi cắt mặt nhau.
		var left: int = 0 if pair[0].position.dot(aside) < pair[1].position.dot(aside) else 1
		for away: float in AWAY:
			for shift: float in SIDEWAYS:
				var middle: Vector3 = _paths.before(_nest, away) + _right() * shift
				if not _can_reach(pair[left], middle - aside) or not _can_reach(pair[1 - left], middle + aside):
					continue
				_arrived = 0
				_middle = middle
				var meet: Callable = _meet.bind(pair[0], pair[1])
				pair[left].come_to(middle - aside, meet)
				pair[1 - left].come_to(middle + aside, meet)
				return
	_shine(_paths.before(_nest, AWAY[0]), parents)


## Hướng sang phải trên màn hình, đi trên mặt đất.
static func _right() -> Vector3:
	return Vector3.RIGHT.rotated(Vector3.UP, deg_to_rad(IslandCamera.YAW))


func _can_reach(view: DragonView, spot: Vector3) -> bool:
	return _paths.is_free(IslandPaths.cell_of(spot)) and not _paths.route(view.position, spot).is_empty()


## Ai tới trước thì đợi; đủ đôi mới cụng mũi.
func _meet(one: DragonView, two: DragonView) -> void:
	_arrived += 1
	if _arrived < 2:
		return
	# Con tới trước có thể đã bỏ đi vì đợi lâu; khi ấy vẫn hiện vòng sáng.
	if one.position.distance_to(two.position) <= one.closeness(two) * 1.6:
		one.bond(two)
	_shine(_middle, PackedStringArray([one.dragon_id, two.dragon_id]))


## Vòng sáng hai màu nguyên tố của bố và mẹ lan ra trên cỏ rồi tan.
func _shine(at: Vector3, parents: PackedStringArray) -> void:
	for i: int in parents.size():
		var dragon: DragonState = _state.any_dragon(parents[i])
		var color: Color = Palette.ELEMENTS.get(dragon.element, Palette.HONEY) if dragon != null else Palette.HONEY
		var mesh: TorusMesh = TorusMesh.new()
		mesh.outer_radius = 1.0 + 0.3 * i
		mesh.inner_radius = mesh.outer_radius - 0.16
		mesh.rings = 32
		mesh.ring_segments = 6
		var ring: MeshInstance3D = MeshKit.add(self, mesh, Color(color, 0.9), at + Vector3(0, 0.1, 0))
		ring.name = "Ring%d" % i
		# Vật liệu riêng để vòng này tan mà không kéo theo vật khác cùng màu.
		var paint: StandardMaterial3D = ring.material_override.duplicate()
		ring.material_override = paint
		ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		ring.scale = Vector3.ONE * 0.05
		var tween: Tween = ring.create_tween().set_trans(Tween.TRANS_QUAD)
		tween.tween_property(ring, "scale", Vector3(1.6, 0.6, 1.6), RING_TIME).set_ease(Tween.EASE_OUT)
		tween.tween_interval(RING_HOLD)
		tween.tween_property(paint, "albedo_color:a", 0.0, RING_TIME)
		tween.tween_callback(ring.queue_free)


## Có trứng: trứng hiện trong ổ, bố mẹ đang rảnh thì tới xem.
func _brood(parents: PackedStringArray) -> void:
	_put_egg(true)
	_egg_timer.start(EGG_SECONDS)
	if Settings.reduced_motion or not _paths.has_building(_nest):
		return
	var side: float = -1.0
	for view: DragonView in _free(parents):
		# Đứng chếch hai bên để không che quả trứng.
		var spot: Vector3 = _paths.before(_nest, AWAY[0]) + _right() * side * 1.9
		side = 1.0
		if _can_reach(view, spot):
			view.come_to(spot, _admire.bind(view))


func _admire(view: DragonView) -> void:
	view.gesture_at(_paths.facing(_nest, view.position), &"happy")


func _put_egg(on: bool) -> void:
	showing_egg = on
	egg_changed.emit()


## Con vừa nở: bố mẹ ở gần cúi chào, con mừng.
func _welcome(id: String, parents: PackedStringArray) -> void:
	if not _dragons.has(id) or Settings.reduced_motion:
		return
	var child: DragonView = _dragons[id]
	var near: Array[DragonView] = _free(parents).filter(func(view: DragonView) -> bool: return view.position.distance_to(child.position) <= GREET_REACH)
	for view: DragonView in near:
		view.greet_child(child)
	if not near.is_empty():
		child.cheer()


## Bố mẹ còn trên đảo, đang thức và không bận việc ở công trình nào.
func _free(parents: PackedStringArray) -> Array[DragonView]:
	var out: Array[DragonView] = []
	for id: String in parents:
		if _dragons.has(id) and _dragons[id].mood == MoodRules.Mood.FREE:
			out.append(_dragons[id])
	return out

class_name IslandPeople
extends Node3D
## Người trên đảo (AN06): thủ lĩnh đi dạo và vuốt ve rồng, thợ xây gõ búa ở công trình đang xây.
## Chỉ để nhìn: vuốt rồng không cho gì cả (D01.19), số thợ lấy từ trạng thái máy chủ.

const MOST_BUILDERS: int = 5
## Nghỉ chân giữa hai chặng, giây.
const PAUSE: Vector2 = Vector2(4, 10)
const PET_GAP: float = 60.0
const PET_REACH: float = 16.0
const CHEER_REACH: float = 14.0
const BREAK: float = 4.0

## Giãn cách giữa hai lần vuốt rồng; bài kiểm rút ngắn lại.
static var pet_gap: float = PET_GAP

var leader: PersonView
## Nhân vật cốt truyện đang ghé đảo, do [StoryGuest] đặt.
var guest: PersonView
## Mẫu và trang phục thủ lĩnh đang hiện.
var _look: String = ""
## Thợ đang ở từng chỗ, khóa "mã công trình#thứ tự".
var _builders: Dictionary[String, PersonView] = {}
var _paths: IslandPaths
var _dragons: Dictionary[String, DragonView]
var _rest: Timer = Timer.new()
var _next_pet: int = 0
var _opened: bool = false


func _init(paths: IslandPaths, dragons: Dictionary[String, DragonView]) -> void:
	_paths = paths
	_dragons = dragons
	add_child(_rest)


func _ready() -> void:
	_rest.one_shot = true
	_rest.timeout.connect(_stroll)
	Settings.reduced_motion_changed.connect(_stroll)


## Gọi sau khi [IslandPaths] đã theo đảo mới. [param moved] khi có gì đổi chỗ.
func refresh(state: IslandState, moved: bool) -> void:
	if not state.account.tutorial_done:
		return
	_sync_leader(state, moved)
	_sync_builders(state, moved)
	_opened = true


func _sync_leader(state: IslandState, moved: bool) -> void:
	var door: Vector3 = _door(state)
	if door == Vector3.INF:
		return
	var outfit: String = Showcase.outfit(state)
	var look: String = state.account.leader_model + outfit
	if leader != null and _look != look:
		# Thay đồ tại chỗ.
		door = leader.position
		leader.queue_free()
		leader = null
	if leader == null:
		_look = look
		leader = PersonView.new(PersonModel.Look.LEADER_M if state.account.leader_model == "m" else PersonModel.Look.LEADER_F, _paths, door, outfit)
		leader.add_child(WorldTarget.new(WorldTarget.Kind.LEADER, "leader", Vector3(0.9, PersonModel.HEIGHT, 0.9)))
		add_child(leader)
		greet.call_deferred()
	elif moved:
		if not _paths.is_free(IslandPaths.cell_of(leader.position)):
			leader.stop()
			leader.position = door
		if leader.is_walking() or leader.position == door:
			leader.stop()
			leader.model.rest = &"idle"
			_wait()


func everyone() -> Array[PersonView]:
	var out: Array[PersonView] = _builders.values()
	if leader != null:
		out.append(leader)
	if guest != null:
		out.append(guest)
	return out


## Quay về camera và vẫy tay: lúc mở đảo và khi được chạm.
func greet() -> void:
	leader.stop()
	leader.model.rest = &"idle"
	leader.face(deg_to_rad(DragonView.REST_YAW))
	leader.model.play(&"wave")
	_wait()


## Công trình vừa xong ở gần thì mừng.
func cheer(spot: Vector3) -> void:
	if leader == null or leader.position.distance_to(spot) > CHEER_REACH:
		return
	leader.stop()
	leader.model.rest = &"idle"
	leader.look_at_point(spot)
	leader.model.play(&"cheer")
	_wait()


func _wait() -> void:
	_rest.start(randf_range(PAUSE.x, PAUSE.y))


## Chặng kế tiếp: lâu lâu ghé vuốt một con rồng rảnh, không thì tới xem một công trình, ưu tiên nơi đang xây.
func _stroll() -> void:
	if leader == null or Session.state == null or Settings.reduced_motion or leader.is_walking():
		return
	var state: IslandState = Session.state
	if Time.get_ticks_msec() >= _next_pet and _visit_dragon():
		return
	var sites: Array = state.jobs.filter(func(job: JobState) -> bool: return job.is_construction() and not job.is_paused()).map(func(job: JobState) -> String: return job.target_id)
	var ids: Array = sites if not sites.is_empty() and randf() < 0.5 else state.buildings.map(func(building: BuildingState) -> String: return building.id)
	var id: String = ids.pick_random()
	var spot: Vector3 = _paths.post(id, randi_range(2, 5))
	if spot == Vector3.INF or _paths.route(leader.position, spot).is_empty():
		_wait()
		return
	leader.travel(spot, _look_over.bind(id, sites.has(id)))


func _look_over(id: String, busy: bool) -> void:
	# Vừa rời phiên chơi trong lúc thủ lĩnh đang đi.
	if Session.state == null:
		return
	if Session.state.building(id) != null:
		leader.face(_paths.facing(id, leader.position))
		if busy:
			leader.model.play(&"point")
	_wait()


func _visit_dragon() -> bool:
	var best: DragonView = null
	for id: String in _dragons:
		var dragon: DragonView = _dragons[id]
		var far: float = leader.position.distance_to(dragon.position)
		if dragon.can_be_petted() and far < PET_REACH and (best == null or far < leader.position.distance_to(best.position)):
			best = dragon
	if best == null:
		return false
	var side: Vector3 = (leader.position - best.position).normalized()
	for turn: float in [0.0, PI / 2, -PI / 2, PI]:
		var spot: Vector3 = best.position + side.rotated(Vector3.UP, turn) * best.arm_length()
		if _paths.is_free(IslandPaths.cell_of(spot)) and not _paths.route(leader.position, spot).is_empty():
			leader.travel(spot, _pet.bind(best.dragon_id))
			return true
	return false


func _pet(id: String) -> void:
	_wait()
	var dragon: DragonView = _dragons.get(id)
	# Trên đường tới, con rồng có thể đã bỏ đi hoặc được giao việc.
	if dragon == null or not dragon.can_be_petted() or leader.position.distance_to(dragon.position) > dragon.arm_length() * 1.6:
		return
	_next_pet = Time.get_ticks_msec() + int(pet_gap * 1000)
	leader.look_at_point(dragon.position)
	leader.model.play(&"pet")
	dragon.be_petted(leader.position)


# ── Thợ xây ─────────────────────────────────────────────────────────────────

## Chỗ của từng thợ đang làm: mỗi việc đang chạy một thợ, thêm thợ góp sức.
static func places(state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for job: JobState in state.jobs:
		if job.is_construction() and not job.is_paused() and state.building(job.target_id) != null:
			for i: int in state.work_crews.get(job.target_id, 1):
				if out.size() < MOST_BUILDERS:
					out.append("%s#%d" % [job.target_id, i])
	return out


func _sync_builders(state: IslandState, moved: bool = false) -> void:
	var wanted: PackedStringArray = places(state)
	for key: String in _builders.keys():
		if not wanted.has(key):
			_send_home(_builders[key], state, key.get_slice("#", 0))
			_builders.erase(key)
	for key: String in wanted:
		var id: String = key.get_slice("#", 0)
		var order := int(key.get_slice("#", 1))
		var spot: Vector3 = _paths.workplace(id, order)
		if spot == Vector3.INF:
			continue
		var worker: PersonView = _builders.get(key)
		var new_job := worker == null
		if new_job:
			# Mở đảo ra thì thợ đang làm sẵn; việc mới thì đi từ Nhà chính tới.
			var door: Vector3 = _door(state)
			worker = PersonView.new(PersonModel.Look.BUILDER, _paths, door if _opened and door != Vector3.INF else spot)
			_builders[key] = worker
			add_child(worker)
		if state.construction_job(id) != null:
			worker.goal_level = state.construction_job(id).target_level
		# Công trình khác có thể vừa chắn lối. Giữ nhịp bước nếu đường còn thông.
		if worker.work_spot == spot and not (moved and worker.delivery_blocked()):
			continue
		worker.work_spot = spot
		if worker.position.is_equal_approx(spot):
			worker.stop()
			_work(worker, id)
			continue
		# Chỗ gõ búa nằm ngay trong nền nhà. Đi tới ô trống sát cạnh đó trước.
		var side := Vector2i.UP if order % 2 == 0 else Vector2i.LEFT
		var entry := RoadView.middle(IslandPaths.cell_of(spot) + side)
		var loaded := new_job or worker.model.rest == &"carry"
		worker.travel(spot, _work.bind(worker, id), true, loaded, entry)


func _work(worker: PersonView, id: String) -> void:
	worker.rotation.y = lerp_angle(_paths.facing(id, worker.position), deg_to_rad(DragonView.REST_YAW), 0.35)
	worker.model.rest = &"hammer"


## Xong việc thì mừng rồi về Nhà chính; việc bị hủy hoặc tạm dừng thì về luôn.
func _send_home(worker: PersonView, state: IslandState, id: String) -> void:
	worker.stop()
	worker.model.rest = &"idle"
	var door: Vector3 = _door(state)
	if Settings.reduced_motion or door == Vector3.INF:
		worker.queue_free()
		return
	# Rời danh sách thợ thì StillIsland không còn cập nhật clip cho người vừa ở ngoài khung.
	worker.model.clips().callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_IDLE
	var leave: Callable = func() -> void: worker.travel(door, worker.queue_free, true)
	if state.building(id) != null and state.building(id).level >= worker.goal_level:
		worker.model.play(&"cheer")
		worker.create_tween().tween_callback(leave).set_delay(PersonModel.LENGTHS[&"cheer"])
	elif state.work_pauses.has(id):
		# Tạm dừng thì ngồi nghỉ một lát rồi mới về.
		worker.model.rest = &"rest"
		worker.create_tween().tween_callback(leave).set_delay(BREAK)
	else:
		leave.call()


func _door(state: IslandState) -> Vector3:
	var hall: BuildingState = state.building_of_type(IslandState.HQ)
	return _paths.post(hall.id, 1) if hall != null else Vector3.INF

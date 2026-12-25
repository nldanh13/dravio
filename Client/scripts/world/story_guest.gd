class_name StoryGuest
extends Node3D
## Nhân vật của chương cốt truyện đang mở đứng trước Nhà chính (AN06 §5): thỉnh thoảng nói chuyện, có thưởng chờ thì vẫy tay
## và hiện dấu chấm than. Chạm vào thì mở Hành trình đảo. Chương cuối chỉ có giọng nói trong sương nên không ai đứng đó.

const TARGET: String = "story_guest"
const LOOKS: Dictionary[String, PersonModel.Look] = {
	"CHP_001": PersonModel.Look.FERRY, "CHP_002": PersonModel.Look.CARVER, "CHP_003": PersonModel.Look.SCRIBE, "CHP_004": PersonModel.Look.WATCHER,
}
## Giãn cách giữa hai lần nói, giây.
const TALK: Vector2 = Vector2(9, 16)
const LISTEN_REACH: float = 6.0
## Cách góc Nhà chính bao xa và lệch sang bên bao nhiêu, mét; lấy chỗ trống đầu tiên.
const AWAY: Array[float] = [0.8, 1.8, 3.0, 4.5]
const ASIDE: Array[float] = [2.4, -2.4, 3.8, -3.8]
const MARK_HEIGHT: float = 2.75

static var _mark_mesh: ArrayMesh

var person: PersonView
var _chapter: String = ""
var _waiting: bool = false
var _paths: IslandPaths
var _people: IslandPeople
var _mark: MeshInstance3D
var _bob: Tween
var _talk: Timer = Timer.new()


func _init(paths: IslandPaths, people: IslandPeople) -> void:
	_paths = paths
	_people = people
	_talk.one_shot = true
	_talk.timeout.connect(_speak)
	add_child(_talk)


## Mã chương có nhân vật đang chờ trên đảo, rỗng khi không có ai.
static func chapter_of(state: IslandState) -> String:
	if not state.story_enabled or StoryRules.current(state) == null:
		return ""
	var id: String = StoryRules.current_chapter(state).id
	return id if LOOKS.has(id) else ""


## Gọi sau khi [IslandPaths] đã theo đảo mới. [param moved] khi có gì đổi chỗ.
func refresh(state: IslandState, moved: bool) -> void:
	var chapter: String = chapter_of(state)
	if person == null or chapter != _chapter or moved:
		_place(chapter, state)
	var waiting: bool = person != null and StoryRules.claimable_count(state) > 0
	if waiting and not _waiting:
		person.model.play(&"wave")
	_waiting = waiting
	_show_mark(waiting)


func greet() -> void:
	if person != null:
		person.face(deg_to_rad(DragonView.REST_YAW))
		person.model.play(&"wave")


func _place(chapter: String, state: IslandState) -> void:
	var hall: BuildingState = state.building_of_type(IslandState.HQ)
	var spot: Vector3 = _spot(hall.id) if hall != null and not chapter.is_empty() else Vector3.INF
	if person != null and (chapter != _chapter or spot == Vector3.INF):
		_show_mark(false)
		_people.guest = null
		person.queue_free()
		person = null
		_talk.stop()
	_chapter = chapter
	if spot == Vector3.INF:
		return
	if person == null:
		person = PersonView.new(LOOKS[chapter], _paths, spot)
		# Nhường cú chạm cho công trình và rồng phía sau như thủ lĩnh.
		person.add_child(WorldTarget.new(WorldTarget.Kind.LEADER, TARGET, Vector3(1.1, PersonModel.HEIGHT * PersonView.SIZE.y, 1.1)))
		add_child(person)
		_people.guest = person
		_talk.start(randf_range(TALK.x, TALK.y))
	elif not _paths.is_free(IslandPaths.cell_of(person.position)) or person.position.distance_to(spot) > 0.1:
		person.position = spot
		if _mark != null:
			_mark.position = Vector3(spot.x, _mark.position.y, spot.z)


## Chỗ trống hai bên lối vào Nhà chính, ưu tiên chỗ không có gì đứng chắn phía camera.
func _spot(hall: String) -> Vector3:
	var right: Vector3 = Vector3.RIGHT.rotated(Vector3.UP, deg_to_rad(IslandCamera.YAW))
	var toward: Vector3 = Vector3.BACK.rotated(Vector3.UP, deg_to_rad(IslandCamera.YAW))
	var spare: Vector3 = Vector3.INF
	for away: float in AWAY:
		for aside: float in ASIDE:
			var spot: Vector3 = _paths.before(hall, away) + right * aside
			if not _paths.is_free(IslandPaths.cell_of(spot)):
				continue
			if _paths.is_free(IslandPaths.cell_of(spot + toward * 1.5)) and _paths.is_free(IslandPaths.cell_of(spot + toward * 3.0)):
				return spot
			if spare == Vector3.INF:
				spare = spot
	return spare


func _speak() -> void:
	_talk.start(randf_range(TALK.x, TALK.y))
	if person == null or Settings.reduced_motion or person.model.is_acting():
		return
	var leader: PersonView = _people.leader
	if leader != null and leader.position.distance_to(person.position) < LISTEN_REACH:
		# Quay nửa về thủ lĩnh, nửa về camera để vẫn thấy mặt.
		var toward: Vector3 = leader.position - person.position
		person.face(lerp_angle(atan2(toward.x, toward.z), deg_to_rad(DragonView.REST_YAW), 0.5))
	else:
		person.face(deg_to_rad(DragonView.REST_YAW))
	person.model.play(&"talk")


func _show_mark(on: bool) -> void:
	if on == (_mark != null):
		return
	if not on:
		_bob.kill()
		_mark.queue_free()
		_mark = null
		return
	_mark = MeshInstance3D.new()
	_mark.mesh = _mark_shape()
	_mark.material_override = DecorModel.paint()
	_mark.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Nằm ngoài người để không xoay theo, luôn quay mặt về camera.
	_mark.position = person.position + Vector3(0, MARK_HEIGHT, 0)
	_mark.rotation_degrees.y = DragonView.REST_YAW
	add_child(_mark)
	_bob = _mark.create_tween().set_loops()
	_bob.tween_property(_mark, "position:y", MARK_HEIGHT + 0.18, 0.7).set_trans(Tween.TRANS_SINE)
	_bob.tween_property(_mark, "position:y", MARK_HEIGHT, 0.7).set_trans(Tween.TRANS_SINE)
	if Settings.reduced_motion:
		_bob.pause()


static func _mark_shape() -> ArrayMesh:
	if _mark_mesh == null:
		var parts: Node3D = Node3D.new()
		for rim: bool in [true, false]:
			var color: Color = Palette.HONEY_EDGE if rim else Palette.HONEY
			var grow: float = 0.07 if rim else 0.0
			# Viền sẫm lùi ra sau để dấu nổi trên cỏ sáng.
			var back: float = -0.06 if rim else 0.0
			MeshKit.ball(parts, color, Vector3(0.24 + grow, 0.5 + grow, 0.16), Vector3(0, 0.45, back))
			MeshKit.ball(parts, color, Vector3(0.2 + grow, 0.2 + grow, 0.16), Vector3(0, 0.05, back))
		_mark_mesh = DecorModel.merge(parts)
		parts.free()
	return _mark_mesh

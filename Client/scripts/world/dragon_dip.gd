class_name DragonDip
extends Node
## Nắm kéo một con rồng rồi thả. Trên đất thì nó đứng xuống; ngoài biển thì rơi tõm, ngoi lên, bơi vào bờ,
## chạy lên bãi cát, rũ khô mình rồi chạy vào đảo làm tiếp việc của nó. Chỉ để vui, máy chủ không biết.
## Là con của [DragonView] và tự gỡ khi rồng đã về tới nơi.

## Tiếng cần phát: tên trong [constant NearSounds.NAMES].
signal sounded(sound: String)
## Người chơi vừa thả rồng xuống cỏ.
signal landed

enum Phase { WAIT, LEAP, HELD, FALL, UNDER, RISE, SWIM, RUN, SHAKE, HOME }

const TITLE: NodePath = ^"Dip"
const WATER: float = -IslandTerrain.WATER_DEPTH
## Nhấc cao chừng này so với khoảng cách camera, để ngón tay không che rồng.
const LIFT_SHARE: float = 0.055
const LIFT_LEAST: float = 1.5
const LIFT_MOST: float = 3.2
const FOLLOW: float = 14.0
## Độ nghiêng (radian) cho mỗi mét mỗi giây, và lò xo đưa rồng về thẳng.
const LEAN: float = 0.11
const LEAN_MOST: float = 0.75
const SPRING: float = 70.0
const DAMP: float = 7.0
const GRAVITY: float = 15.0
const TURN: float = 9.0
const UNDER_TIME: float = 0.5
const RISE_TIME: float = 0.7
const RIPPLE_EVERY: float = 0.42
const SWIM_SPEED: PackedFloat32Array = [1.35, 1.6, 1.8]
const RUN_SPEED: PackedFloat32Array = [1.9, 2.3, 2.7]
## Họ sống dưới nước bơi nhanh hơn hẳn.
const AQUATIC: String = "FAM_006"
const AQUATIC_PACE: float = 1.6
## Phần thân chìm dưới nước khi bơi, so với chiều cao.
const SUNK: float = 0.42
## Bơi ra xa bờ tối đa chừng này mét, để không phải bơi cả phút mới vào tới nơi.
const FARTHEST: float = 7.0
## Chỗ rũ nước, cách mép cỏ chừng này về phía biển: cát đã khô.
const DRY_SAND: float = 0.9
## Khi rũ nước, quay gần về phía camera cho thấy mặt.
const SHOW_YAW: float = -27.0

## Bị cháy nên tự nhảy xuống: nhún cao chừng này, trong chừng này giây, ra cách mép nước chừng này.
const LEAP_HIGH: float = 0.9
const LEAP_TIME: float = 0.6
const LEAP_FAR: float = 2.4

var phase: Phase = Phase.WAIT
var _view: DragonView
var _terrain: IslandTerrain
var _paths: IslandPaths
var _edge: LandEdge
var _camera: IslandCamera
var _water: WaterFx
var _aim: Vector3
var _height: float = LIFT_LEAST
var _lean: Vector2
var _sway: Vector2
var _speed: float = 0.0
var _clock: float = 0.0
var _until_ripple: float = 0.0
var _wet: float = 0.0
## Chỗ rơi xuống và hai chặng lên bờ: bãi cát khô, rồi một ô trống trong đảo.
var _landing: Vector3
var _in_sea: bool = false
var _from: Vector3
var _sand: Vector3
var _home: Vector3


static func of(view: DragonView) -> DragonDip:
	var dip: DragonDip = view.get_node_or_null(TITLE) as DragonDip
	return dip if dip != null and not dip.is_queued_for_deletion() else null


func _init(view: DragonView, terrain: IslandTerrain, paths: IslandPaths, edge: LandEdge = null) -> void:
	name = "Dip"
	_view = view
	_terrain = terrain
	_paths = paths
	_edge = edge


func _exit_tree() -> void:
	# Rồng rời đảo giữa chừng thì nước vẫn tan nốt rồi mới dọn.
	if is_instance_valid(_water) and _water.is_inside_tree():
		_water.finish()
	_water = null


## Nhấc lên theo ngón tay của [param camera], kể cả khi rồng còn đang bơi hay rũ nước.
func lift(camera: IslandCamera) -> void:
	_camera = camera
	_height = clampf(camera.distance() * LIFT_SHARE, LIFT_LEAST, LIFT_MOST)
	if not camera.pulled.is_connected(_on_pulled):
		camera.pulled.connect(_on_pulled)
		camera.let_go.connect(release)
	_view.take()
	_aim = Vector3(_view.position.x, 0, _view.position.z)
	_stop_water()
	_enter(Phase.HELD)
	_view.model().play(&"dangle")
	_show_contact(false)


## Đường chạy từ chỗ đang đứng ra tới bãi cát gần nhất để nhảy xuống biển; rỗng khi không có lối.
func way_to_sea() -> PackedVector3Array:
	var angle: float = _angle(_view.position)
	_landing = _terrain.at_ring(angle, IslandTerrain.waterline_radius() + LEAP_FAR)
	_find_way_ashore(_clear_of_boats(_landing))
	var turn: float = _angle(_sand)
	_landing = _clear_of_boats(_terrain.at_ring(turn, IslandTerrain.waterline_radius() + LEAP_FAR))
	_in_sea = true
	var way: PackedVector3Array = _paths.route(_view.position, _home)
	if way.is_empty():
		return way
	for radius: float in [IslandTerrain.HALF, IslandTerrain.HALF + DRY_SAND] as Array[float]:
		var spot: Vector3 = _terrain.at_ring(turn, radius)
		way.append(Vector3(spot.x, _terrain.height_at(spot), spot.z))
	return way


## Từ mép cát lao xuống nước.
func leap() -> void:
	_from = _view.position
	_show_contact(false)
	_view.model().play(&"dangle", 1.6)
	_enter(Phase.LEAP)


func _jump() -> void:
	var part: float = minf(_clock / LEAP_TIME, 1.0)
	var at: Vector3 = _from.lerp(Vector3(_landing.x, WATER + 0.02, _landing.z), part)
	_view.position = at + Vector3.UP * LEAP_HIGH * sin(part * PI)
	_view.floor_y = _terrain.height_at(_view.position) if not is_sea(_view.position) else WATER
	_view.rotation.y = lerp_angle(_view.rotation.y, atan2(_landing.x - _from.x, _landing.z - _from.z), 0.2)
	if part >= 1.0:
		_enter(Phase.FALL)
		_speed = 4.0


func _on_pulled(ground: Vector3) -> void:
	_aim = _within_reach(ground)


## Buông tay: rơi xuống ngay dưới chỗ đang treo.
func release() -> void:
	if phase != Phase.HELD:
		return
	if is_instance_valid(_camera) and _camera.pulled.is_connected(_on_pulled):
		_camera.pulled.disconnect(_on_pulled)
		_camera.let_go.disconnect(release)
	var spot: Vector3 = Vector3(_view.position.x, 0, _view.position.z)
	if Settings.reduced_motion:
		spot = _aim
	_in_sea = is_sea(spot)
	if _in_sea:
		spot = _clear_of_boats(spot)
	elif _on_grass(spot) and not _paths.is_free(IslandPaths.cell_of(spot)):
		# Thả trúng mái nhà hoặc bụi cây thì trượt xuống chỗ trống gần nhất.
		spot = _paths.home_near(spot, [])
	_landing = spot
	if _in_sea or not _on_grass(spot):
		_find_way_ashore(spot)
	if Settings.reduced_motion:
		_straighten()
		_view.position = _home if _in_sea or not _on_grass(spot) else spot
		_done()
		return
	_enter(Phase.FALL)


## Biển đủ sâu để rơi xuống, không tính mép nước.
func is_sea(spot: Vector3) -> bool:
	return _terrain.ring(spot) > IslandTerrain.waterline_radius() + 0.35


func _on_grass(spot: Vector3) -> bool:
	return _paths.has_cell(IslandPaths.cell_of(spot))


func _within_reach(ground: Vector3) -> Vector3:
	var most: float = IslandTerrain.waterline_radius() + FARTHEST
	var away: float = _terrain.ring(ground)
	if away <= most:
		return Vector3(ground.x, 0, ground.z)
	return _terrain.at_ring(_angle(ground), most)


static func _angle(spot: Vector3) -> float:
	return atan2(spot.z + IslandTerrain.CENTER.y, spot.x - IslandTerrain.CENTER.x)


func _things() -> PackedVector3Array:
	var out: PackedVector3Array = _terrain.shore_things()
	if _edge != null and _edge.sign_place() != Vector3.INF:
		var place: Vector3 = _edge.sign_place()
		out.append(Vector3(place.x, place.z, 1.6))
	return out


## Không rơi trúng thuyền hay bến: lùi ra khỏi vật ấy.
func _clear_of_boats(spot: Vector3) -> Vector3:
	for thing: Vector3 in _things():
		var away: Vector2 = Vector2(spot.x - thing.x, spot.z - thing.y)
		if away.length() < thing.z:
			away = (away.normalized() if away.length() > 0.01 else Vector2.from_angle(_angle(spot))) * thing.z
			var moved: Vector3 = Vector3(thing.x + away.x, 0, thing.y + away.y)
			if is_sea(moved):
				spot = moved
	return spot


## Lối lên bờ gần nhất mà không đâm vào cây, đá, bến hay thuyền.
func _find_way_ashore(from: Vector3) -> void:
	var things: PackedVector3Array = _things()
	var angle: float = _angle(from)
	var found: bool = false
	for step: int in 21:
		# 0, 4, -4, 8, -8 … độ quanh hướng đang đứng.
		var turn: float = angle + deg_to_rad(4.0) * ((step + 1) / 2) * (1 if step % 2 == 1 else -1)
		var sand: Vector3 = _terrain.at_ring(turn, IslandTerrain.HALF + DRY_SAND)
		var home: Vector3 = _inland(turn)
		if home == Vector3.INF:
			continue
		if not found:
			_sand = sand
			_home = home
			found = true
		if _is_clear(from, sand, things) and _is_clear(sand, home, things):
			_sand = sand
			_home = home
			return
	if not found:
		_sand = _terrain.at_ring(angle, IslandTerrain.HALF + DRY_SAND)
		_home = _view.home


## Ô trống đầu tiên khi đi từ mép cỏ vào trong.
func _inland(angle: float) -> Vector3:
	for i: int in 12:
		var spot: Vector3 = _terrain.at_ring(angle, IslandTerrain.HALF - 2.5 - i * 0.5)
		if _paths.is_free(IslandPaths.cell_of(spot)):
			return spot
	return Vector3.INF


static func _is_clear(from: Vector3, to: Vector3, things: PackedVector3Array) -> bool:
	for thing: Vector3 in things:
		var spot: Vector2 = Vector2(thing.x, thing.y)
		if Geometry2D.get_closest_point_to_segment(spot, Vector2(from.x, from.z), Vector2(to.x, to.z)).distance_to(spot) < thing.z:
			return false
	return true


func _enter(next: Phase) -> void:
	phase = next
	_clock = 0.0
	_speed = 0.0


func _process(delta: float) -> void:
	_clock += delta
	match phase:
		Phase.LEAP: _jump()
		Phase.HELD: _hang(delta)
		Phase.FALL: _fall(delta)
		Phase.UNDER: _sink()
		Phase.RISE: _rise(delta)
		Phase.SWIM: _swim(delta)
		Phase.RUN: _run(delta)
		Phase.SHAKE: _shake(delta)
		Phase.HOME: _go_home(delta)


func _tall() -> float:
	return _view.model().height


## Lơ lửng dưới ngón tay, đung đưa theo tay kéo như con lắc treo ở gáy.
func _hang(delta: float) -> void:
	var goal: Vector3 = _aim + Vector3.UP * _height
	if Settings.reduced_motion:
		_view.position = goal
		return
	var before: Vector3 = _view.position
	_view.position = before.lerp(goal, 1.0 - exp(-FOLLOW * delta))
	_view.floor_y = WATER if is_sea(_view.position) else _terrain.height_at(_view.position)
	_view.rotation.y = lerp_angle(_view.rotation.y, deg_to_rad(SHOW_YAW), 1.0 - exp(-TURN * delta))
	var move: Vector3 = (_view.position - before) / maxf(delta, 0.001)
	_swing(Vector2(move.x, move.z), delta)


func _swing(move: Vector2, delta: float) -> void:
	var goal: Vector2 = (move * LEAN).limit_length(LEAN_MOST)
	# Bước nhỏ để lò xo không nổ khi máy tụt khung hình.
	var steps: int = maxi(1, ceili(delta / 0.02))
	for i: int in steps:
		_sway += ((goal - _lean) * SPRING - _sway * DAMP) * (delta / steps)
		_lean += _sway * (delta / steps)
	_tilt()


## Thân đong đưa quanh gáy, chân trễ lại phía sau hướng kéo.
func _tilt() -> void:
	var model: DragonModel = _view.model()
	var axis: Vector3 = Vector3(_lean.y, 0, -_lean.x).rotated(Vector3.UP, -_view.rotation.y)
	var turn: Quaternion = Quaternion.IDENTITY if axis.length() < 0.001 else Quaternion(axis.normalized(), -axis.length())
	var hook: Vector3 = Vector3.UP * model.height * 0.85
	model.quaternion = turn
	model.position = hook - turn * hook


func _straighten() -> void:
	_lean = Vector2.ZERO
	_sway = Vector2.ZERO
	_view.model().quaternion = Quaternion.IDENTITY
	_view.model().position = Vector3.ZERO


func _fall(delta: float) -> void:
	_speed += GRAVITY * delta
	var at: Vector3 = _view.position
	var side: Vector3 = Vector3(at.x, 0, at.z).lerp(_landing, 1.0 - exp(-FOLLOW * delta))
	_view.position = Vector3(side.x, at.y - _speed * delta, side.z)
	_swing(Vector2.ZERO, delta)
	if _in_sea:
		if at.y > WATER and _view.position.y <= WATER:
			_open_water().splash(Vector3(side.x, WATER, side.z), _tall())
			sounded.emit("splash")
			Juice.buzz(30)
		if _view.position.y < WATER - _tall() * 1.25:
			_straighten()
			_view.hide()
			_enter(Phase.UNDER)
		return
	var ground: float = _terrain.height_at(_landing)
	if _view.position.y > ground:
		return
	_straighten()
	_view.position = Vector3(_landing.x, ground, _landing.z)
	_view.floor_y = ground
	if _on_grass(_landing):
		_view.model().play(&"idle")
		_done()
		landed.emit()
	else:
		# Rơi trên bãi cát: không ướt nên chạy thẳng vào.
		_wet = 0.0
		_start_running(Phase.HOME)


func _sink() -> void:
	if _clock < UNDER_TIME:
		return
	_view.position = Vector3(_landing.x, WATER - _tall(), _landing.z)
	_view.rotation.y = _yaw_to(_sand)
	_view.show()
	_view.floor_y = WATER
	_view.model().play(&"swim", 1.5)
	_open_water().surface(Vector3(_landing.x, WATER, _landing.z), _tall())
	_enter(Phase.RISE)


## Bật đầu lên quá mặt nước một chút rồi nổi lềnh bềnh.
func _rise(_delta: float) -> void:
	var part: float = minf(_clock / RISE_TIME, 1.0)
	var bob: float = 1.0 - pow(1.0 - part, 3.0) * cos(part * 7.0)
	_view.position.y = lerpf(WATER - _tall(), _float_line(), bob)
	if part >= 1.0:
		_until_ripple = 0.0
		_view.model().play(&"swim")
		_enter(Phase.SWIM)


func _float_line() -> float:
	return WATER - _tall() * SUNK


func _swim(delta: float) -> void:
	_step(_sand, _pace(SWIM_SPEED) * (AQUATIC_PACE if _is_aquatic() else 1.0) * minf(1.0, 0.4 + _clock), delta)
	var bed: float = _terrain.height_at(_view.position)
	_view.position.y = _float_line() + 0.03 * _tall() * sin(_clock * 6.0)
	_ripple(delta)
	if bed >= _view.position.y:
		# Chân chạm đáy.
		_wet = 1.0
		_start_running(Phase.RUN)


func _run(delta: float) -> void:
	var arrived: bool = _step(_sand, _pace(RUN_SPEED), delta)
	_settle(delta)
	if _view.position.y < WATER - 0.02:
		_ripple(delta)
	else:
		_view.floor_y = _terrain.height_at(_view.position)
	_water.drip(_view.position, _tall(), true)
	if arrived:
		_water.drip(_view.position, _tall(), false)
		_view.model().play(&"shake_dry")
		sounded.emit("shake")
		_enter(Phase.SHAKE)


## Cao độ theo dốc cát, đổi êm từ lúc còn nổi sang lúc đứng trên đáy.
func _settle(delta: float) -> void:
	_view.position.y = lerpf(_view.position.y, _terrain.height_at(_view.position), 1.0 - exp(-12.0 * delta))


func _shake(delta: float) -> void:
	_settle(delta)
	_view.rotation.y = lerp_angle(_view.rotation.y, deg_to_rad(SHOW_YAW), 1.0 - exp(-TURN * delta))
	var whole: float = _view.model().duration(&"shake_dry")
	_water.shake(_view.position, _tall(), _clock > whole * 0.12 and _clock < whole * 0.72)
	if _clock >= whole:
		_stop_water()
		_start_running(Phase.HOME)


func _go_home(delta: float) -> void:
	var arrived: bool = _step(_home, _pace(RUN_SPEED), delta)
	_settle(delta)
	_view.floor_y = _view.position.y
	if arrived:
		_view.position = _home
		# Đang rảnh thì mừng một cái rồi mới đi chơi tiếp.
		_view.model().play(&"happy" if _wet > 0.0 and _view.mood == MoodRules.Mood.FREE else &"idle")
		_done()


func _start_running(next: Phase) -> void:
	_show_contact(true)
	_view.model().play(&"walk", _view.model().step_rate(&"walk", _pace(RUN_SPEED)))
	_enter(next)


func _pace(speeds: PackedFloat32Array) -> float:
	return speeds[_view.age()]


func _is_aquatic() -> bool:
	var dragon: DragonState = Session.state.dragon(_view.dragon_id) if Session.state != null else null
	var species: Catalog.Species = Catalog.p1().species(dragon.species_id) if dragon != null else null
	return species != null and species.family == AQUATIC


## Đi một khung hình về phía [param goal], mặt quay theo hướng đi. True khi tới nơi.
func _step(goal: Vector3, speed: float, delta: float) -> bool:
	var at: Vector3 = Vector3(_view.position.x, 0, _view.position.z)
	var flat: Vector3 = Vector3(goal.x, 0, goal.z)
	_view.rotation.y = lerp_angle(_view.rotation.y, _yaw_to(goal), 1.0 - exp(-TURN * delta))
	at = at.move_toward(flat, speed * delta)
	_view.position = Vector3(at.x, _view.position.y, at.z)
	return at.distance_to(flat) < 0.02


func _yaw_to(goal: Vector3) -> float:
	var way: Vector3 = goal - _view.position
	return _view.rotation.y if Vector2(way.x, way.z).length() < 0.05 else atan2(way.x, way.z)


func _ripple(delta: float) -> void:
	_until_ripple -= delta
	if _until_ripple <= 0.0:
		_until_ripple = RIPPLE_EVERY
		_open_water().ripple(Vector3(_view.position.x, WATER, _view.position.z), _tall())


## Nước nằm trong cảnh đảo chứ không gắn vào rồng, để vòng sóng ở lại chỗ cũ.
func _open_water() -> WaterFx:
	if _water == null:
		_water = WaterFx.new()
		_view.get_parent().add_child(_water)
	return _water


func _stop_water() -> void:
	if _water != null:
		_water.finish()
		_water = null


## Bóng gắn theo bàn chân chỉ đúng khi rồng đứng trên đất.
func _show_contact(on: bool) -> void:
	var contact: MeshInstance3D = _view.model().find_child("Contact", true, false) as MeshInstance3D
	if contact != null:
		contact.layers = 1 if on else 0


func _done() -> void:
	set_process(false)
	_show_contact(true)
	_stop_water()
	# Chạm lại đúng lúc này thì phải tạo lượt mới, không nhặt nút đang chờ xóa.
	name = "Done"
	queue_free()
	_view.show()
	_view.free_again()

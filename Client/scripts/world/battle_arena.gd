class_name BattleArena
extends Node3D
## Sân đấu 3D: nền theo vùng, hai đội và hiệu ứng của từng sự kiện. Đặt xa đảo để hai cảnh không lẫn nhau.

const ORIGIN: Vector3 = Vector3(600, 0, 600)
const PITCH: float = -35.0
const FOV: float = 22.0
const DISTANCE: float = 24.5

## Nền, đường viền, vật trang trí và màu trời của năm vùng.
## Không dùng const: Godot 4.8 trả màu rỗng khi đọc trực tiếp một phần tử của mảng Packed nằm trong từ điển const.
static var _looks: Dictionary[String, PackedColorArray] = {
	"forest": [Color("9cbf74"), Color("7fa65c"), Color("5f8f4a"), Color("b7d8c0")],
	"shore": [Color("d9c08a"), Color("bfa269"), Color("b08d58"), Color("8fcad0")],
	"cave": [Color("a08d80"), Color("85746a"), Color("6b5c58"), Color("5d5260")],
	"ridge": [Color("b9b59a"), Color("9d9a82"), Color("848a86"), Color("c3d3dc")],
	"ruins": [Color("bfb08a"), Color("a39572"), Color("94866a"), Color("d8cba8")],
}

var actors: Array[BattleActor] = []
var camera: Camera3D = Camera3D.new()
var _effects: Node3D = Node3D.new()


func _init(replay: BattleReplay) -> void:
	position = ORIGIN
	var place: String = replay.stage.environment if replay.stage != null else "forest"
	var look: PackedColorArray = _looks[place]
	_ground(look, place)
	add_child(_effects)
	for unit: int in replay.hp.size():
		var actor: BattleActor
		if unit < replay.team_size:
			var id: String = replay.battle.team[unit]
			var dragon: DragonState = Session.state.any_dragon(id) if Session.state != null else null
			var portrait: BattleState.Portrait = replay.battle.portraits.get(id, BattleState.Portrait.new())
			# Xem lại trận cũ thì rồng có thể đã được thả đi.
			actor = BattleActor.dragon(portrait, dragon.form, dragon.known_genes) if dragon != null else BattleActor.dragon(portrait)
		else:
			var index: int = unit - replay.team_size
			var id: String = replay.battle.enemy_id
			if replay.stage != null and index < replay.stage.foes.size() and replay.foe_count() == replay.stage.foes.size():
				id = replay.stage.foes[index].enemy.id
			var enemy: PveCatalog.Enemy = PveCatalog.p1().enemy(id)
			actor = BattleActor.foe(enemy if enemy != null else PveCatalog.p1().stages[0].foes[0].enemy)
		var spot: Vector2 = replay.place(unit)
		actor.position = Vector3(spot.x, 0, spot.y)
		actor.rotation_degrees.y = 90.0 if unit < replay.team_size else -90.0
		add_child(actor)
		actors.append(actor)
	camera.fov = FOV
	camera.near = 1.0
	camera.far = 90.0
	camera.rotation_degrees = Vector3(PITCH, 0, 0)
	camera.position = Vector3(0, 0.2, -0.75) + Basis.from_euler(Vector3(deg_to_rad(PITCH), 0, 0)).z * DISTANCE
	camera.environment = Environment.new()
	camera.environment.background_mode = Environment.BG_COLOR
	camera.environment.background_color = look[3]
	camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	camera.environment.ambient_light_color = Color(0.9, 0.9, 0.93)
	camera.environment.ambient_light_energy = 0.42
	add_child(camera)


static func ground_color(place: String) -> Color:
	var look: PackedColorArray = _looks[place]
	return look[0]


## Chuẩn bị đòn: người đánh nhào tới, tia bay chạm mục tiêu sau [param seconds] giây.
func wind_up(actor: int, target: int, heal: bool, seconds: float) -> void:
	if actor < 0 or target < 0:
		return
	var from: BattleActor = actors[actor]
	var to: BattleActor = actors[target]
	if actor != target:
		from.face(to.position)
	from.strike(seconds)
	if Settings.reduced_motion or actor == target or (not heal and from.position.distance_to(to.position) < 4.4):
		return
	var orb: MeshInstance3D = MeshKit.ball(_effects, Palette.MOSS.lightened(0.3) if heal else Palette.ELEMENTS[from.element], Vector3.ONE * 0.34, from.center())
	var goal: Vector3 = to.center()
	var start: Vector3 = from.center()
	var flight: Tween = create_tween()
	flight.tween_interval(seconds * 0.35)
	flight.tween_method(func(t: float) -> void: orb.position = start.lerp(goal, t) + Vector3(0, sin(t * PI) * 0.7, 0), 0.0, 1.0, seconds * 0.65)
	flight.tween_callback(orb.queue_free)


func impact(actor: int, target: int, event: BattleState.Event, seconds: float) -> void:
	var unit: BattleActor = actors[target]
	if event.cast:
		if StatusRules.is_mark(event):
			_ring(unit, Palette.ELEMENTS[actors[actor].element] if actor >= 0 else Palette.HONEY, seconds)
			return
		_ring(unit, Palette.HONEY, seconds)
		unit.rise(seconds)
		return
	if event.heal:
		_ring(unit, Palette.MOSS.lightened(0.25), seconds)
	elif event.amount > 0:
		_burst(unit, Palette.ELEMENTS[actors[actor].element] if actor >= 0 else Palette.HONEY, 1.5 if event.crit else 1.0, seconds)
		unit.flinch(seconds)
	if event.defeat:
		unit.fall()


func _burst(unit: BattleActor, color: Color, size: float, seconds: float) -> void:
	if Settings.reduced_motion:
		return
	for i: int in 6:
		var way: Vector3 = Vector3(cos(i * TAU / 6.0), 0.5 + 0.5 * (i % 2), sin(i * TAU / 6.0)) * 0.8 * size
		var bit: MeshInstance3D = MeshKit.ball(_effects, color, Vector3.ONE * 0.22 * size, unit.center())
		var fly: Tween = create_tween().set_parallel()
		fly.tween_property(bit, "position", unit.center() + way, seconds).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
		fly.tween_property(bit, "scale", Vector3.ONE * 0.01, seconds)
		fly.chain().tween_callback(bit.queue_free)


func _ring(unit: BattleActor, color: Color, seconds: float) -> void:
	if Settings.reduced_motion:
		return
	var ring: MeshInstance3D = MeshKit.cylinder(_effects, Color(color, 0.55), 0.9, 0.9, 0.05, unit.position + Vector3(0, 0.05, 0))
	ring.scale = Vector3(0.3, 1, 0.3)
	var grow: Tween = create_tween()
	grow.tween_property(ring, "scale", Vector3(1.3, 1, 1.3), seconds).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)
	grow.tween_callback(ring.queue_free)


func _ground(look: PackedColorArray, place: String) -> void:
	MeshKit.box(self, look[1], Vector3(60, 0.4, 40), Vector3(0, -0.62, -6))
	var field: MeshInstance3D = MeshKit.cylinder(self, look[0], 8.0, 7.7, 0.3, Vector3(0, -0.3, 0))
	field.scale.z = 0.62
	(field.mesh as CylinderMesh).radial_segments = 48
	# Vòng đứng mờ cho hai đội.
	for side: float in [-1.0, 1.0]:
		var pad: MeshInstance3D = MeshKit.cylinder(self, look[0].lightened(0.06), 2.6, 2.6, 0.02, Vector3(side * 3.4, 0, 0))
		pad.scale.z = 1.35
		(pad.mesh as CylinderMesh).radial_segments = 48
	var random: RandomNumberGenerator = RandomNumberGenerator.new()
	random.seed = place.hash()
	for i: int in 18:
		var x: float = -11.5 + i * 1.35 + random.randf_range(-0.3, 0.3)
		_prop(place, look[2], Vector3(x, -0.22, -6.4 - random.randf_range(0.0, 2.6)), random.randf_range(0.8, 1.35))
	for x: float in [-9.6, -8.4, 8.4, 9.6]:
		_prop(place, look[2], Vector3(x, -0.22, random.randf_range(0.8, 2.6)), random.randf_range(0.45, 0.6))


func _prop(place: String, color: Color, at: Vector3, size: float) -> void:
	match place:
		"forest":
			MeshKit.cylinder(self, Palette.WOOD_DARK, 0.16 * size, 0.12 * size, 0.9 * size, at)
			MeshKit.ball(self, color, Vector3(1.5, 1.4, 1.5) * size, at + Vector3(0, 1.4 * size, 0))
			MeshKit.ball(self, color.lightened(0.12), Vector3(1.0, 0.9, 1.0) * size, at + Vector3(0.25, 1.95, 0.1) * size)
		"shore":
			MeshKit.ball(self, color, Vector3(1.5, 0.7, 1.1) * size, at + Vector3(0, 0.2, 0))
			MeshKit.ball(self, Palette.PANEL, Vector3(0.4, 0.3, 0.35) * size, at + Vector3(0.7, 0.15, 0.5) * size)
		"cave", "ridge":
			MeshKit.cylinder(self, color, 0.75 * size, 0.08, (2.4 if place == "ridge" else 1.8) * size, at, Vector3(0, 0, 5))
			MeshKit.ball(self, color.lightened(0.1), Vector3(1.1, 0.7, 0.9) * size, at + Vector3(0.6, 0.15, 0.4) * size)
		_:
			MeshKit.box(self, color, Vector3(0.9, 0.25, 0.9) * size, at)
			MeshKit.cylinder(self, color.lightened(0.14), 0.32 * size, 0.28 * size, (1.2 + fmod(absf(at.x), 1.0) * 1.2) * size, at + Vector3(0, 0.25 * size, 0))

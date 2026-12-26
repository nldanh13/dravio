class_name BattleArena
extends Node3D
## Sân đấu 3D: nền theo vùng, hai đội và hiệu ứng của từng sự kiện. Đặt xa đảo để hai cảnh không lẫn nhau.

const ORIGIN: Vector3 = Vector3(600, 0, 600)
const PITCH: float = -35.0
const FOV: float = 22.0
## Khoảng cách camera: gần nhất cho trận một đấu một, xa nhất cho màn hẹp.
const NEAREST: float = 14.0
const FARTHEST: float = 34.0
## Rung khi chí mạng và khi trùm vào pha (AN04 §5): tối đa 0,1 m trong 0,15 giây.
const SHAKE_LIMIT: float = 0.1
const SHAKE_SECONDS: float = 0.15
## Người đánh gần dừng cách mục tiêu chừng này.
const MELEE_GAP: float = 1.5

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
var effects: FxPool = FxPool.new()
var director: FxDirector = FxDirector.new(effects, actors)
var _home: Vector3
var _frame_points: PackedVector3Array = []
var _opening: Tween
var _shake: Tween


func _init(replay: BattleReplay) -> void:
	position = ORIGIN
	var place: String = replay.stage.environment if replay.stage != null else "forest"
	var look: PackedColorArray = _looks[place]
	_ground(look, place)
	add_child(effects)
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
		# Lấy mốc lúc vào trận để đổi khung giữa đòn đánh vẫn dùng đội hình ban đầu.
		for side: float in [-1.0, 1.0]:
			_frame_points.append(actor.position + Vector3(side * maxf(1.25, actor.height * 0.8), 0, 0.5))
			_frame_points.append(actor.position + Vector3(side * 0.7, actor.height + 0.45, 0))
		if actor.enemy_bounds.has_volume():
			for corner: int in 8:
				_frame_points.append(actor.transform * actor.enemy_bounds.get_endpoint(corner))
	camera.fov = FOV
	camera.near = 1.0
	camera.far = 90.0
	camera.rotation_degrees = Vector3(PITCH, 0, 0)
	effects.facing = Basis.from_euler(Vector3(deg_to_rad(PITCH), 0, 0))
	frame(16.0 / 9.0, Rect2(0, 0, 1, 1))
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


# ── Camera ──────────────────────────────────────────────────────────────────

## Đặt camera một lần cho cả trận: mọi đơn vị nằm trong [param free] (phần màn hình không bị HUD che, tính theo 0–1).
## Góc nhìn và khoảng cách giữ nguyên tới hết trận.
func frame(aspect: float, free: Rect2) -> void:
	var turn: Basis = effects.facing
	var half: Vector2 = Vector2(aspect, 1.0) * tan(deg_to_rad(FOV / 2.0))
	var focus: Vector3 = Vector3(0, 0.8, 0)
	var distance: float = 24.0
	# Tâm và khoảng cách phụ thuộc nhau vì phối cảnh; vài vòng là hội tụ.
	for i: int in 12:
		var low: Vector2 = Vector2.INF
		var high: Vector2 = -Vector2.INF
		for point: Vector3 in _frame_points:
			var seen: Vector3 = turn.inverse() * (point - focus - turn.z * distance)
			var at: Vector2 = Vector2(seen.x, -seen.y) / -seen.z / half * 0.5 + Vector2.ONE * 0.5
			low = low.min(at)
			high = high.max(at)
		var miss: Vector2 = ((low + high) / 2.0 - free.get_center()) * 2.0 * half * distance
		focus += turn.x * miss.x - turn.y * miss.y
		var fill: Vector2 = (high - low) / free.size
		distance = clampf(distance * maxf(fill.x, fill.y), NEAREST, FARTHEST)
	_home = focus + turn.z * distance
	if _opening != null:
		_opening.kill()
	camera.position = _home


## Mở màn: camera hạ từ xa vào khung. Chỉ chạy trước nhịp đầu, giữa trận không zoom (AN04 §5).
func open(seconds: float) -> void:
	camera.position = _home + effects.facing.z * 5.0
	effects.warm_up(Vector3(0, 1, 0))
	_opening = create_tween()
	_opening.tween_property(camera, "position", _home, seconds).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_CUBIC)


func shake(strength: float) -> void:
	if Settings.reduced_motion or (_shake != null and _shake.is_running()):
		return
	_shake = create_tween()
	_shake.tween_method(func(t: float) -> void:
		var left: float = SHAKE_LIMIT * minf(strength, 1.0) * (1.0 - t)
		camera.h_offset = sin(t * 19.0) * left * 0.7
		camera.v_offset = cos(t * 23.0) * left * 0.7, 0.0, 1.0, SHAKE_SECONDS)
	_shake.tween_callback(func() -> void:
		camera.h_offset = 0.0
		camera.v_offset = 0.0)


# ── Lượt ra đòn ─────────────────────────────────────────────────────────────

## Chuẩn bị đòn: quay mặt, lấy đà, lao tới hoặc bắn, sao cho chạm sau [param seconds] giây.
## [param crowd] là số lượt ra đòn cùng nhịp này.
func prepare(move: BattleReplay.Move, seconds: float, crit: bool, crowd: int) -> void:
	if move.phase != null or move.skill_id == BattleReplay.REFLECT:
		return
	var from: BattleActor = actors[move.actor]
	var to: BattleActor = actors[move.targets[0]]
	if from != to:
		from.face(to.position)
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
	var close: bool = skill.shape == "strike" if skill != null else not from.ranged
	from.strike(seconds, maxf(0.6, from.position.distance_to(to.position) - MELEE_GAP) if close else 0.45, 0.04 if crit else 0.0)
	if not Settings.reduced_motion:
		director.charge(move, seconds, crowd)


## Trùm báo trước chiêu trong [param seconds] giây. Vùng cảnh báo vẫn hiện khi giảm chuyển động.
func warn(move: BattleReplay.Move, seconds: float) -> void:
	director.warn(actors[move.actor], seconds)


## Đòn tới đích.
func land(move: BattleReplay.Move, seconds: float, crowd: int) -> void:
	if move.phase != null:
		actors[move.actor].rise(seconds)
		shake(1.0)
	if not Settings.reduced_motion:
		director.hit(move, seconds, crowd)


## Phản ứng của một đơn vị với từng sự kiện.
func react(actor: int, target: int, event: BattleState.Event, seconds: float) -> void:
	var unit: BattleActor = actors[target]
	if event.cast and StatusRules.is_mark(event):
		if not Settings.reduced_motion:
			director.mark(unit, actors[actor].element if actor >= 0 else "light", seconds)
		return
	if event.cast or event.heal:
		if event.defeat:
			unit.fall()
		return
	# Người đánh bị chói nên trượt: mục tiêu không đỡ, cũng không né.
	if event.skill_id == StatusRules.BLIND:
		return
	if event.skill_id == BattleReplay.DODGE:
		unit.dodge(seconds)
		return
	if not Settings.reduced_motion:
		if event.amount == 0:
			director.block(unit, seconds)
		else:
			director.impact(unit, actors[actor].element if actor >= 0 else "light", 1.4 if event.crit else 0.9 if not event.skill_id.is_empty() else 0.75, seconds)
	if event.amount > 0:
		unit.flinch(seconds, 1.6 if event.crit else 1.0)
	if event.crit and event.amount > 0:
		shake(0.7)
	if event.defeat:
		unit.fall()
		if not Settings.reduced_motion:
			director.collapse(unit)


# ── Sân ─────────────────────────────────────────────────────────────────────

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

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
const LOOKS: Dictionary[String, PackedColorArray] = {
	"forest": [Color("9cbf74"), Color("7fa65c"), Color("5f8f4a"), Color("b7d8c0")],
	"shore": [Color("d9c08a"), Color("bfa269"), Color("b08d58"), Color("8fcad0")],
	"cave": [Color("a08d80"), Color("85746a"), Color("6b5c58"), Color("5d5260")],
	"ridge": [Color("b9b59a"), Color("9d9a82"), Color("848a86"), Color("c3d3dc")],
	"ruins": [Color("bfb08a"), Color("a39572"), Color("94866a"), Color("d8cba8")],
}

var actors: Array[BattleActor] = []
var camera: Camera3D = Camera3D.new()
var effects: BattleEffects = BattleEffects.new()
var _home: Vector3
var _opening: Tween
var _shake: Tween


func _init(replay: BattleReplay) -> void:
	position = ORIGIN
	var place: String = replay.stage.environment if replay.stage != null else "forest"
	var look: PackedColorArray = LOOKS[place]
	_ground(look, place)
	add_child(effects)
	for unit: int in replay.hp.size():
		var actor: BattleActor
		if unit < replay.team_size:
			actor = BattleActor.dragon(replay.battle.portraits.get(replay.battle.team[unit], BattleState.Portrait.new()))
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
	effects.facing = Basis.from_euler(Vector3(deg_to_rad(PITCH), 0, 0))
	frame(16.0 / 9.0, Rect2(0, 0, 1, 1))
	camera.environment = Environment.new()
	camera.environment.background_mode = Environment.BG_COLOR
	camera.environment.background_color = look[3]
	camera.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	camera.environment.ambient_light_color = Color(0.9, 0.9, 0.93)
	camera.environment.ambient_light_energy = 0.42
	add_child(camera)


# ── Camera ──────────────────────────────────────────────────────────────────

## Đặt camera một lần cho cả trận: mọi đơn vị nằm trong [param free] (phần màn hình không bị HUD che, tính theo 0–1).
## Góc nhìn và khoảng cách giữ nguyên tới hết trận.
func frame(aspect: float, free: Rect2) -> void:
	var points: PackedVector3Array = []
	for actor: BattleActor in actors:
		for side: float in [-1.0, 1.0]:
			points.append(actor.position + Vector3(side * maxf(1.25, actor.height * 0.8), 0, 0.5))
			points.append(actor.position + Vector3(side * 0.7, actor.height + 0.45, 0))
	var turn: Basis = effects.facing
	var half: Vector2 = Vector2(aspect, 1.0) * tan(deg_to_rad(FOV / 2.0))
	var focus: Vector3 = Vector3(0, 0.8, 0)
	var distance: float = 24.0
	# Tâm và khoảng cách phụ thuộc nhau vì phối cảnh; vài vòng là hội tụ.
	for i: int in 12:
		var low: Vector2 = Vector2.INF
		var high: Vector2 = -Vector2.INF
		for point: Vector3 in points:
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

## Mẫu hiệu ứng của lượt [param move].
func shape_of(move: BattleReplay.Move) -> String:
	if move.phase != null:
		return "aura"
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
	if skill != null:
		return skill.shape
	return "projectile" if actors[move.actor].ranged else "strike"


func style_of(move: BattleReplay.Move) -> BattleEffects.Style:
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
	var effect: String = move.phase.action if move.phase != null else skill.effect if skill != null else ""
	if effect.contains("heal"):
		return BattleEffects.style("heal")
	if effect.contains("shield"):
		return BattleEffects.style("shield")
	if effect.contains("atk_buff"):
		return BattleEffects.style("power")
	if effect.contains("def_buff"):
		return BattleEffects.style("guard")
	return BattleEffects.style(actors[move.actor].element)


## Chuẩn bị đòn: quay mặt, tụ lực, lao tới hoặc bắn, sao cho chạm sau [param seconds] giây.
func prepare(move: BattleReplay.Move, seconds: float, crit: bool) -> void:
	var from: BattleActor = actors[move.actor]
	var to: BattleActor = actors[move.targets[0]]
	var shape: String = shape_of(move)
	if shape == "proc" or move.phase != null:
		return
	if from != to:
		from.face(to.position)
	var reach: float = 0.45
	if shape == "strike":
		reach = maxf(0.6, from.position.distance_to(to.position) - MELEE_GAP)
	from.strike(seconds, reach, 0.04 if crit else 0.0)
	if Settings.reduced_motion:
		return
	var kind: BattleEffects.Style = style_of(move)
	if not move.skill_id.is_empty():
		effects.glow(from.position, from.height * 0.8, kind, seconds)
	if shape == "projectile":
		effects.bolt(from.mouth(), to.center(), kind, seconds * 0.4, seconds * 0.6)
	elif shape == "cone":
		# Luồng phóng chạm tới hàng địch đúng lúc trúng.
		var blow: Tween = create_tween()
		blow.tween_interval(seconds * 0.6)
		blow.tween_callback(func() -> void: effects.cone(from.mouth(), _furthest(move), kind, seconds * 0.9))


## Trùm báo trước chiêu trong [param seconds] giây. Vùng cảnh báo vẫn hiện khi giảm chuyển động.
func warn(move: BattleReplay.Move, seconds: float) -> void:
	var boss: BattleActor = actors[move.actor]
	effects.warning(boss.position, boss.height * 0.95, seconds)


## Đòn tới đích.
func land(move: BattleReplay.Move, seconds: float) -> void:
	var from: BattleActor = actors[move.actor]
	if move.phase != null:
		from.rise(seconds)
		shake(1.0)
	if Settings.reduced_motion:
		return
	var kind: BattleEffects.Style = style_of(move)
	var shape: String = shape_of(move)
	match shape:
		"strike":
			if not move.skill_id.is_empty():
				effects.claw(actors[move.targets[0]].center(), 1.25, kind, seconds)
		"nova":
			effects.ring(from.ground(), from.position.distance_to(_furthest(move)) + 0.8, kind, seconds * 1.4)
			effects.dust(from.ground(), 1.1, kind, seconds * 1.4)
		"burst":
			var middle: Vector3 = Vector3.ZERO
			for target: int in move.targets:
				middle += actors[target].position / move.targets.size()
			effects.ring(middle, 2.0 + 0.45 * move.targets.size(), kind, seconds * 1.3)
			effects.dust(middle, 1.3, kind, seconds * 1.4)
		"pulse":
			effects.ring(from.ground(), 2.7, kind, seconds * 1.5)
		"beam", "proc":
			for target: int in move.targets:
				effects.beam(from.center(), actors[target].center(), kind, seconds * 1.2)
	if move.support:
		for target: int in move.targets:
			_bless(actors[target], kind, seconds)
	if move.phase != null:
		effects.ring(from.ground(), from.height * 1.5, kind, seconds * 1.6)


func _bless(unit: BattleActor, kind: BattleEffects.Style, seconds: float) -> void:
	if kind == BattleEffects.style("shield"):
		effects.shield(unit.center(), unit.height * 0.58, maxf(0.35, seconds * 2.0))
	else:
		effects.rise(unit.ground() + Vector3(0, unit.height * 0.35, 0), kind, maxf(0.3, seconds * 1.8))


## Phản ứng của một đơn vị với từng sự kiện.
func react(actor: int, target: int, event: BattleState.Event, seconds: float) -> void:
	var unit: BattleActor = actors[target]
	if event.cast or event.heal:
		if event.defeat:
			unit.fall()
		return
	if event.skill_id == BattleReplay.DODGE:
		unit.dodge(seconds)
		return
	var kind: BattleEffects.Style = BattleEffects.style(actors[actor].element if actor >= 0 else "light")
	if not Settings.reduced_motion:
		if event.amount == 0:
			effects.shield(unit.center(), unit.height * 0.55, maxf(0.25, seconds))
		else:
			var strong: bool = event.crit or not event.skill_id.is_empty()
			effects.star(unit.center(), 1.35 if event.crit else 1.0 if strong else 0.7, kind, maxf(0.18, seconds * 0.6))
			effects.splash(unit.center(), kind, 1.35 if event.crit else 1.0 if strong else 0.7, maxf(0.25, seconds))
	if event.amount > 0:
		unit.flinch(seconds, 1.6 if event.crit else 1.0)
	if event.crit and event.amount > 0:
		shake(0.7)
	if event.defeat:
		unit.fall()
		if not Settings.reduced_motion:
			effects.dust(unit.position, 0.7, BattleEffects.style("earth"), 0.6)


## Chỗ của mục tiêu xa nhất, để vòng lan và luồng phun phủ hết những con thật sự trúng.
func _furthest(move: BattleReplay.Move) -> Vector3:
	var from: Vector3 = actors[move.actor].position
	var best: Vector3 = actors[move.targets[0]].position
	for target: int in move.targets:
		if from.distance_to(actors[target].position) > from.distance_to(best):
			best = actors[target].position
	return best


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

class_name BattleShades
extends MultiMeshInstance3D
## Vệt bóng dưới chân cả hai đội trên sân đấu, để không ai trông như lơ lửng. Cả sân chỉ tốn một lượt vẽ.

## Vừa đủ cao hơn cát để không nhấp nháy.
const LIFT: float = 0.02
## Nhảy cao chừng này thì vệt bóng thu còn một nửa.
const HIGH: float = 0.9

var _actors: Array[BattleActor]


func _init(actors: Array[BattleActor]) -> void:
	_actors = actors
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Các vệt di chuyển suốt, nên khỏi tính lại khung bao mỗi khung hình.
	custom_aabb = AABB(Vector3(-30, -1, -30), Vector3(60, 3, 60))
	var mesh: PlaneMesh = PlaneMesh.new()
	mesh.size = Vector2.ONE
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = preload("res://shaders/soft_shade.gdshader")
	# Nằm dưới vùng cảnh báo và hiệu ứng trên mặt đất.
	paint.render_priority = -1
	mesh.material = paint
	multimesh = MultiMesh.new()
	multimesh.transform_format = MultiMesh.TRANSFORM_3D
	multimesh.mesh = mesh
	multimesh.instance_count = actors.size()
	update()


func _ready() -> void:
	# Tween chạy sau _process. Đo ngay trước lúc vẽ để bóng không trễ một khung.
	RenderingServer.frame_pre_draw.connect(update)


func update() -> void:
	if is_inside_tree() and not is_visible_in_tree():
		return
	for i: int in _actors.size():
		multimesh.set_instance_transform(i, spot(_actors[i]))


## Chỗ, hướng và cỡ vệt bóng của một đơn vị.
static func spot(actor: BattleActor) -> Transform3D:
	var size: Vector2 = actor.footprint() / (1.0 + maxf(0.0, actor.lifted()) / HIGH)
	var turn: Basis = Basis(Vector3.UP, actor.heading()) * Basis.from_scale(Vector3(size.x, 1, size.y))
	return Transform3D(turn, actor.ground() + Vector3(0, LIFT, 0))

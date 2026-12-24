class_name ObstacleView
extends Node3D
## Hình một chướng ngại. Gốc đặt giữa đáy ô chiếm; đang được dọn thì lún xuống và có biển báo.

const BARK: Color = Color("8a6240")
const CUT: Color = Color("d3ad78")
const LEAF: Color = Color("6f9a4a")
const ROCK: Color = Color("a89c8a")
const ROCK_LIGHT: Color = Color("bcb09c")

var _shape: Node3D = Node3D.new()
var _sign: Node3D = Node3D.new()


func _init(obstacle: ObstacleState) -> void:
	var size: int = Catalog.p1().obstacle(obstacle.type_id).size
	position = Vector3(obstacle.cell.x + size / 2.0, 0, -(obstacle.cell.y + size / 2.0))
	add_child(_shape)
	draw(_shape, obstacle.type_id)
	# Mỗi cái quay một hướng để không giống nhau, luôn như cũ khi mở lại đảo.
	_shape.rotation_degrees.y = (obstacle.cell.x * 37 + obstacle.cell.y * 61) % 4 * 90
	add_child(WorldTarget.new(WorldTarget.Kind.OBSTACLE, obstacle.id, Vector3(maxf(size, 1.4), size * 0.7 + 0.3, maxf(size, 1.4))))
	add_child(_sign)
	MeshKit.box(_sign, BARK, Vector3(0.08, 1.0, 0.08), Vector3(0, 0, size / 2.0))
	MeshKit.box(_sign, Palette.HONEY, Vector3(0.62, 0.36, 0.08), Vector3(0, 0.7, size / 2.0 + 0.05))
	refresh(obstacle)


func refresh(obstacle: ObstacleState) -> void:
	var clearing: bool = obstacle.clear_at > 0
	_sign.visible = clearing
	_shape.scale = Vector3.ONE * (0.8 if clearing else 1.0)


static func draw(parent: Node3D, type_id: String) -> void:
	match type_id:
		"OBS_001":
			for spot: Vector3 in [Vector3(-0.2, 0.26, 0.05), Vector3(0.2, 0.24, 0.1), Vector3(0, 0.34, -0.16)]:
				MeshKit.ball(parent, LEAF, Vector3(0.62, 0.56, 0.62), spot)
			for spot: Vector3 in [Vector3(-0.28, 0.42, 0.28), Vector3(0.24, 0.46, 0.3), Vector3(0.02, 0.62, 0.06)]:
				MeshKit.ball(parent, Color("c8553d"), Vector3.ONE * 0.11, spot)
		"OBS_002":
			# Gốc cây đứng một đầu, thân nằm ngang, tán đổ ở đầu kia.
			MeshKit.cylinder(parent, BARK, 0.24, 0.2, 0.3, Vector3(0.62, 0, 0))
			MeshKit.cylinder(parent, CUT, 0.17, 0.17, 0.03, Vector3(0.62, 0.29, 0))
			MeshKit.cylinder(parent, BARK, 0.17, 0.12, 1.1, Vector3(-0.1, -0.35, 0), Vector3(0, 0, 90))
			for spot: Vector3 in [Vector3(-0.6, 0.34, 0.12), Vector3(-0.45, 0.3, -0.3), Vector3(-0.85, 0.26, -0.12)]:
				MeshKit.ball(parent, LEAF, Vector3(0.72, 0.6, 0.72), spot)
		"OBS_003":
			MeshKit.cylinder(parent, BARK, 0.42, 0.26, 1.5, Vector3.ZERO)
			for angle: int in 3:
				var root: Vector3 = Vector3(0.45, 0.1, 0).rotated(Vector3.UP, TAU * angle / 3.0)
				MeshKit.ball(parent, BARK, Vector3(0.5, 0.24, 0.5), root)
			for spot: Vector3 in [Vector3(-0.5, 1.8, 0.2), Vector3(0.5, 1.75, 0.15), Vector3(0, 1.95, -0.45), Vector3(0, 2.4, 0)]:
				MeshKit.ball(parent, Color("5f8a40"), Vector3(1.3, 1.05, 1.3), spot)
		"OBS_004":
			_rock(parent, ROCK, Vector3(1.4, 1.1, 1.2), Vector3(-0.1, 0.4, -0.1), 20)
			_rock(parent, ROCK_LIGHT, Vector3(0.7, 0.55, 0.65), Vector3(0.55, 0.2, 0.45), 65)
		_:
			_rock(parent, ROCK, Vector3(2.1, 2.0, 1.9), Vector3(-0.15, 0.75, -0.2), 15)
			_rock(parent, ROCK_LIGHT, Vector3(1.2, 1.0, 1.1), Vector3(0.8, 0.35, 0.6), 50)
			_rock(parent, ROCK, Vector3(0.8, 0.6, 0.7), Vector3(-0.8, 0.2, 0.9), 80)


## Khối cầu rất ít mặt để ra cạnh đá.
static func _rock(parent: Node3D, color: Color, size: Vector3, at: Vector3, turn: float) -> void:
	var mesh: SphereMesh = SphereMesh.new()
	mesh.radial_segments = 7
	mesh.rings = 3
	MeshKit.add(parent, mesh, color, at, Vector3(0, turn, 0)).scale = size

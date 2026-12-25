class_name ObstacleView
extends Node3D
## Bụi cây, cây đổ và tảng đá hoang trên đảo. Mỗi loại một lưới gộp, nên đảo đầy cây đá cũng chỉ tốn sáu lượt vẽ.
## Vật đang được dọn thì lún xuống và có biển báo.

const BARK: Color = Color("8a6240")
const CUT: Color = Color("d3ad78")
const LEAF: Color = Color("6f9a4a")
const ROCK: Color = Color("a89c8a")
const ROCK_LIGHT: Color = Color("bcb09c")
const SIGN: String = "sign"

static var _meshes: Dictionary[String, ArrayMesh] = {}

var _shown: Array = []
var _batches: Dictionary[String, MultiMesh] = {}
var _targets: Dictionary[String, WorldTarget] = {}


func refresh(state: IslandState) -> void:
	var look: Array = state.wild.values().map(func(wild: ObstacleState) -> Array: return [wild.id, wild.type_id, wild.cell, wild.clear_at > 0])
	if look == _shown:
		return
	_shown = look
	var places: Dictionary[String, Array] = {SIGN: []}
	for kind: Catalog.ObstacleKind in Catalog.p1().obstacles:
		places[kind.id] = []
	for id: String in _targets.keys():
		if not state.wild.has(id):
			_targets[id].queue_free()
			_targets.erase(id)
	for wild: ObstacleState in state.wild.values():
		var size: int = Catalog.p1().obstacle(wild.type_id).size
		var spot: Vector3 = DecorView.middle(wild.cell, size)
		var clearing: bool = wild.clear_at > 0
		# Mỗi cái quay một hướng để không giống nhau, luôn như cũ khi mở lại đảo.
		var turn: Basis = Basis(Vector3.UP, deg_to_rad((wild.cell.x * 37 + wild.cell.y * 61) % 4 * 90))
		places[wild.type_id].append(Transform3D(turn * (0.8 if clearing else 1.0), spot))
		if clearing:
			places[SIGN].append(Transform3D(Basis.IDENTITY, spot + Vector3(0, 0, size / 2.0)))
		if not _targets.has(wild.id):
			_targets[wild.id] = WorldTarget.new(WorldTarget.Kind.OBSTACLE, wild.id, Vector3(maxf(size, 1.4), size * 0.7 + 0.3, maxf(size, 1.4)))
			add_child(_targets[wild.id])
		_targets[wild.id].position = spot
	for type_id: String in places:
		_lay(type_id, places[type_id])


func _lay(type_id: String, places: Array) -> void:
	if not _batches.has(type_id):
		if places.is_empty():
			return
		var made: MultiMesh = MultiMesh.new()
		made.transform_format = MultiMesh.TRANSFORM_3D
		made.mesh = mesh(type_id)
		_batches[type_id] = made
		var node: MultiMeshInstance3D = MultiMeshInstance3D.new()
		node.multimesh = made
		node.material_override = DecorModel.paint()
		add_child(node)
	var batch: MultiMesh = _batches[type_id]
	batch.instance_count = places.size()
	for i: int in places.size():
		var place: Transform3D = places[i]
		batch.set_instance_transform(i, place)


static func mesh(type_id: String) -> ArrayMesh:
	if not _meshes.has(type_id):
		var parts: Node3D = Node3D.new()
		_draw(parts, type_id)
		_meshes[type_id] = DecorModel.merge(parts)
		parts.free()
	return _meshes[type_id]


static func _draw(parent: Node3D, type_id: String) -> void:
	match type_id:
		SIGN:
			MeshKit.box(parent, BARK, Vector3(0.08, 1.0, 0.08), Vector3.ZERO)
			MeshKit.box(parent, Palette.HONEY, Vector3(0.62, 0.36, 0.08), Vector3(0, 0.7, 0.05))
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

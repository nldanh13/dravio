class_name MeshKit
extends RefCounted
## Khối dựng tạm bằng mã cho tới khi có model đã duyệt. Vật liệu dùng chung theo màu.

static var _materials: Dictionary[Color, StandardMaterial3D] = {}


static func material(color: Color) -> StandardMaterial3D:
	if not _materials.has(color):
		var made: StandardMaterial3D = StandardMaterial3D.new()
		made.albedo_color = color
		made.roughness = 1.0
		made.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
		if color.a < 1.0:
			made.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			made.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		_materials[color] = made
	return _materials[color]


static func add(parent: Node3D, mesh: Mesh, color: Color, position: Vector3, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var node: MeshInstance3D = MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = material(color)
	node.position = position
	node.rotation_degrees = rotation
	parent.add_child(node)
	return node


static func box(parent: Node3D, color: Color, size: Vector3, position: Vector3, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mesh: BoxMesh = BoxMesh.new()
	mesh.size = size
	return add(parent, mesh, color, position + Vector3(0, size.y / 2, 0), rotation)


## Mái hai dốc, đáy đặt tại [param position].
static func roof(parent: Node3D, color: Color, size: Vector3, position: Vector3, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mesh: PrismMesh = PrismMesh.new()
	mesh.size = size
	return add(parent, mesh, color, position + Vector3(0, size.y / 2, 0), rotation)


static func cylinder(parent: Node3D, color: Color, bottom: float, top: float, height: float, position: Vector3, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mesh: CylinderMesh = CylinderMesh.new()
	mesh.bottom_radius = bottom
	mesh.top_radius = top
	mesh.height = height
	mesh.radial_segments = 16
	mesh.rings = 1
	return add(parent, mesh, color, position + Vector3(0, height / 2, 0), rotation)


static func ball(parent: Node3D, color: Color, size: Vector3, position: Vector3, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mesh: SphereMesh = SphereMesh.new()
	mesh.radius = 0.5
	mesh.height = 1.0
	# Khối nhỏ ít mặt hơn: nhìn vẫn tròn mà đỡ tốn tam giác.
	var side: float = maxf(size.x, maxf(size.y, size.z))
	mesh.radial_segments = 20 if side > 0.8 else 14 if side > 0.3 else 8
	mesh.rings = mesh.radial_segments / 2
	var node: MeshInstance3D = add(parent, mesh, color, position, rotation)
	node.scale = size
	return node

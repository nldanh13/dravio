class_name HolidayProp
extends MeshInstance3D
## Món trang trí ngày lễ đứng ở góc Nhà chính. Chỉ để ngắm: không chiếm ô, không chạm được.

const LEAF: Color = Color("4f9a5c")
const RED: Color = Color("d9483a")
const GOLD: Color = Color("ffd257")
const WOOD: Color = Color("8a6240")
const PUMPKIN: Color = Color("ef8a30")


func _init(holiday: String) -> void:
	name = "HolidayProp"
	var parts: Node3D = Node3D.new()
	match holiday:
		"christmas": _pine(parts)
		"halloween": _pumpkins(parts)
		"tet": _blossom(parts, GOLD, true)
		"valentine": _blossom(parts, Color("f59ab4"), false)
		"mid_autumn": _star_lantern(parts)
		_: _balloons(parts)
	mesh = DecorModel.merge(parts)
	parts.free()
	material_override = DecorModel.paint()


## Thông ba tầng có quả châu, sao trên đỉnh và hai hộp quà.
static func _pine(to: Node3D) -> void:
	MeshKit.cylinder(to, WOOD, 0.13, 0.11, 0.3, Vector3.ZERO)
	for i: int in 3:
		MeshKit.cylinder(to, LEAF.lightened(0.08 * i), 0.62 - 0.15 * i, 0.06, 0.62, Vector3(0, 0.26 + 0.4 * i, 0))
		for k: int in 5:
			var way: float = TAU * (k + 0.5 * i) / 5
			_ball(to, [RED, GOLD, Color("7fc4ee")][(k + i) % 3], Vector3.ONE * 0.13, Vector3(cos(way) * (0.55 - 0.15 * i), 0.32 + 0.4 * i, sin(way) * (0.55 - 0.15 * i)))
	_ball(to, GOLD, Vector3(0.24, 0.24, 0.24), Vector3(0, 1.72, 0))
	_gift(to, RED, GOLD, 0.34, Vector3(0.5, 0, 0.42))
	_gift(to, Color("6fb3d9"), Color("fffbe8"), 0.26, Vector3(-0.42, 0, 0.55))


static func _gift(to: Node3D, color: Color, band: Color, side: float, foot: Vector3) -> void:
	MeshKit.box(to, color, Vector3.ONE * side, foot)
	MeshKit.box(to, band, Vector3(side * 1.04, side * 1.03, side * 0.2), foot)
	MeshKit.box(to, band, Vector3(side * 0.2, side * 1.03, side * 1.04), foot)


static func _pumpkins(to: Node3D) -> void:
	for spot: Vector4 in [Vector4(0, 0, 0, 0.8), Vector4(0.66, 0, 0.2, 0.5), Vector4(-0.52, 0, 0.42, 0.42)]:
		var foot: Vector3 = Vector3(spot.x, 0, spot.z)
		for k: int in 6:
			var way: float = TAU * k / 6
			_ball(to, PUMPKIN.darkened(0.08 * (k % 2)), Vector3(0.62, 0.78, 0.62) * spot.w, foot + Vector3(cos(way) * 0.24, 0.38, sin(way) * 0.24) * spot.w)
		MeshKit.cylinder(to, Color("6f8f45"), 0.08 * spot.w, 0.05 * spot.w, 0.26 * spot.w, foot + Vector3(0, 0.7 * spot.w, 0), Vector3(0, 0, 12))
		for eye: float in [-0.17, 0.17]:
			MeshKit.box(to, GOLD, Vector3(0.13, 0.13, 0.06) * spot.w, foot + Vector3(eye, 0.42, 0.52) * spot.w, Vector3(0, 0, 45))
		MeshKit.box(to, GOLD, Vector3(0.4, 0.07, 0.06) * spot.w, foot + Vector3(0, 0.24, 0.52) * spot.w)


## Chậu cây hoa; ngày Tết có bao lì xì treo cành.
static func _blossom(to: Node3D, petal: Color, envelopes: bool) -> void:
	MeshKit.cylinder(to, Color("b5533c"), 0.24, 0.34, 0.36, Vector3.ZERO)
	MeshKit.cylinder(to, WOOD, 0.08, 0.05, 0.9, Vector3(0, 0.3, 0))
	for k: int in 14:
		var way: float = k * 2.4
		var far: float = 0.2 + 0.3 * (k % 3) / 2.0
		_ball(to, petal.lightened(0.12 * (k % 3)), Vector3(0.44, 0.34, 0.44), Vector3(cos(way) * far, 0.95 + 0.04 * k, sin(way) * far))
	if envelopes:
		for k: int in 4:
			var way: float = TAU * k / 4 + 0.5
			MeshKit.box(to, RED, Vector3(0.14, 0.22, 0.03), Vector3(cos(way) * 0.52, 0.66, sin(way) * 0.52), Vector3(0, 90 - rad_to_deg(way), 0))


## Đèn ông sao trên cán tre.
static func _star_lantern(to: Node3D) -> void:
	MeshKit.cylinder(to, WOOD, 0.05, 0.04, 1.7, Vector3.ZERO)
	for k: int in 5:
		var way: float = TAU * k / 5 + PI / 2
		MeshKit.cylinder(to, RED, 0.2, 0.0, 0.42, Vector3(cos(way) * 0.34, 1.24 + sin(way) * 0.34, 0), Vector3(0, 0, rad_to_deg(way) - 90))
	_ball(to, GOLD, Vector3(0.42, 0.42, 0.26), Vector3(0, 1.45, 0))


static func _balloons(to: Node3D) -> void:
	_gift(to, Color("6a78c4"), GOLD, 0.34, Vector3.ZERO)
	for k: int in 5:
		var way: float = TAU * k / 5
		var top: Vector3 = Vector3(cos(way) * 0.32, 1.25 + 0.22 * (k % 2), sin(way) * 0.32)
		MeshKit.cylinder(to, Color("fffbe8"), 0.012, 0.012, top.y - 0.34, Vector3(cos(way) * 0.16, 0.34, sin(way) * 0.16))
		_ball(to, [RED, GOLD, Color("6fc4b8"), Color("f59ab4"), Color("6fa8dc")][k], Vector3(0.36, 0.44, 0.36), top)


## Khối tròn ít mặt, đủ đẹp ở cỡ nhìn trên đảo.
static func _ball(to: Node3D, color: Color, size: Vector3, at: Vector3) -> void:
	var shape: SphereMesh = SphereMesh.new()
	shape.radial_segments = 10
	shape.rings = 5
	MeshKit.add(to, shape, color, at).scale = size

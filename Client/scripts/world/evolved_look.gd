class_name EvolvedLook
extends RefCounted
## Hình TẠM cho rồng đã tiến hóa, tới khi có model riêng được duyệt: ngả màu theo bảng màu của nhánh,
## thêm mào trên đầu và chót đuôi. Bậc hai có mào lớn hai màu, chót đuôi lớn hơn và thêm bờm gáy. Bậc ba thêm vương miện vàng và hàng vây lưng viền vàng. Nhánh Chiến đấu nhọn, nhánh Hộ vệ tròn. Kích thước thân không đổi (D08.13).
## Thay hình thật thì chỉ cần bỏ lời gọi [method dress] trong DragonModel.

## Theo bậc, từ bậc một: độ ngả màu, và số mảnh của mào xếp thành hình quạt sau gáy.
const TINTS: Array[float] = [0.4, 0.55, 0.65]
const CRESTS: Array[int] = [5, 7, 9]
## Bờm gáy từ bậc hai: mỗi mảnh một độ nghiêng sang bên.
const MANE: Array[float] = [-78.0, -40.0, 0.0, 40.0, 78.0]

const GOLD: Color = Color("f2c14e")
## Vây lưng của bậc ba, từ vai ra hông: chỗ đứng dọc thân và cỡ.
const FINS: Array[Vector2] = [Vector2(0.2, 0.8), Vector2(0.0, 1.0), Vector2(-0.2, 0.75)]
## Vương miện: số mấu vàng quanh đầu.
const CROWN: int = 7

## Theo màu, độ ngả nằm ở kênh alpha.
static var _skins: Dictionary[Color, StandardMaterial3D] = {}
## Đồ gắn thêm của mỗi hình, gộp một lưới bám nhiều xương để mỗi con rồng chỉ thêm một lượt vẽ.
static var _extras: Dictionary[String, ArrayMesh] = {}


static func dress(skeleton: Skeleton3D, body: MeshInstance3D, node: Catalog.Evolution) -> void:
	if node == null:
		return
	body.material_override = _skin(body.material_override as StandardMaterial3D, node.accent, TINTS[node.tier - 1])
	if not _extras.has(node.id):
		_extras[node.id] = _extra(skeleton, node)
	var worn: MeshInstance3D = MeshInstance3D.new()
	worn.name = "Evolved"
	worn.mesh = _extras[node.id]
	worn.material_override = DecorModel.paint()
	worn.skin = body.skin
	# Bóng của thân đã đủ; bóng riêng của mào không thấy rõ mà tốn thêm một lượt vẽ mỗi con.
	worn.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	skeleton.add_child(worn)
	worn.skeleton = NodePath("..")


static func _extra(skeleton: Skeleton3D, node: Catalog.Evolution) -> ArrayMesh:
	var parts: Node3D = Node3D.new()
	var bones: PackedInt32Array = []
	var sharp: bool = node.branch == "assault"
	var head: Node3D = _on_bone(parts, bones, skeleton, "head")
	var grown: float = 1.0 + 0.3 * (node.tier - 1)
	var second: Color = node.accent.lightened(0.45)
	var crest: int = CRESTS[node.tier - 1]
	for i: int in crest:
		var lean: float = (i - (crest - 1) / 2.0) * 120.0 / (crest - 1)
		var color: Color = node.accent if node.tier == 1 or i % 2 == 0 else second
		var spoke: Node3D = Node3D.new()
		spoke.position = Vector3(0, 0.2, -0.14)
		spoke.rotation_degrees = Vector3(-14, 0, -lean)
		head.add_child(spoke)
		var reach: float = 0.36 + 0.1 * (1.0 - absf(lean) / 60.0)
		if sharp:
			MeshKit.cylinder(spoke, color, 0.1, 0.0, 0.46 * grown, Vector3(0, reach - 0.1 + 0.23 * (grown - 1.0), 0))
		else:
			MeshKit.ball(spoke, color, Vector3(0.27, 0.36 * grown, 0.1), Vector3(0, reach + 0.08 + 0.18 * (grown - 1.0), 0))
	var tip: Node3D = _on_bone(parts, bones, skeleton, _last_tail(skeleton))
	if sharp:
		MeshKit.cylinder(tip, node.accent, 0.1 * grown, 0.0, 0.36 * grown, Vector3(0, 0.05, 0), Vector3(-35, 0, 0))
	else:
		MeshKit.ball(tip, node.accent, Vector3.ONE * 0.26 * grown, Vector3(0, 0.08, 0))
	if node.tier > 1:
		_mane(_on_bone(parts, bones, skeleton, _nape(skeleton)), node.accent, second, sharp)
	if node.tier > 2:
		_crown(head)
		_fins(_on_bone(parts, bones, skeleton, _back(skeleton)), node.accent, sharp)
	var made: ArrayMesh = DecorModel.merge(parts, bones)
	parts.free()
	return made


static func _mane(nape: Node3D, main: Color, second: Color, sharp: bool) -> void:
	for i: int in MANE.size():
		var lock: Node3D = Node3D.new()
		lock.rotation_degrees = Vector3(-50, 0, -MANE[i])
		nape.add_child(lock)
		var color: Color = main if i % 2 == 0 else second
		if sharp:
			MeshKit.cylinder(lock, color, 0.08, 0.0, 0.34, Vector3(0, 0.34, 0))
		else:
			MeshKit.ball(lock, color, Vector3(0.22, 0.26, 0.12), Vector3(0, 0.32, 0))


static func _crown(head: Node3D) -> void:
	for i: int in CROWN:
		var turn: Node3D = Node3D.new()
		turn.position = Vector3(0, 0.56, 0.0)
		turn.rotation.y = TAU * i / CROWN
		head.add_child(turn)
		MeshKit.cylinder(turn, GOLD, 0.045, 0.0, 0.2, Vector3(0, 0.05, 0.19), Vector3(12, 0, 0))
		MeshKit.ball(turn, GOLD, Vector3(0.2, 0.07, 0.07), Vector3(0, -0.03, 0.18))


static func _fins(back: Node3D, color: Color, sharp: bool) -> void:
	for fin: Vector2 in FINS:
		var root: Node3D = Node3D.new()
		root.position = Vector3(0, 0.26, fin.x)
		root.rotation_degrees.x = -28
		back.add_child(root)
		for rim: bool in [true, false]:
			var size: float = fin.y * (1.0 if rim else 0.8)
			var tint: Color = GOLD if rim else color
			var thick: float = 0.06 if rim else 0.1
			if sharp:
				var blade: Node3D = Node3D.new()
				blade.scale = Vector3(thick / 0.2, 1, 1)
				root.add_child(blade)
				MeshKit.cylinder(blade, tint, 0.13 * size, 0.0, 0.44 * size, Vector3(0, 0.18, 0))
			else:
				MeshKit.ball(root, tint, Vector3(thick, 0.44 * size, 0.32 * size), Vector3(0, 0.12, 0))


## Chỗ mọc vây lưng; họ rắn không có hông nên lấy đốt sống dưới gáy.
static func _back(skeleton: Skeleton3D) -> String:
	return "pelvis" if skeleton.find_bone("pelvis") >= 0 else "spine_03"


## Họ rắn không có xương cổ riêng nên lấy đốt sống ngay dưới đầu.
static func _nape(skeleton: Skeleton3D) -> String:
	return "neck_01" if skeleton.find_bone("neck_01") >= 0 else "spine_02"


## Xương đuôi cuối; họ rắn không có đuôi riêng nên lấy đốt sống cuối.
static func _last_tail(skeleton: Skeleton3D) -> String:
	var last: String = ""
	for i: int in skeleton.get_bone_count():
		var title: String = skeleton.get_bone_name(i)
		if (title.begins_with("tail_") or title.begins_with("spine_")) and title > last:
			last = title
	return last


## Chỗ gắn ở tư thế gốc của xương.
static func _on_bone(parts: Node3D, bones: PackedInt32Array, skeleton: Skeleton3D, title: String) -> Node3D:
	var bone: int = skeleton.find_bone(title)
	var node: Node3D = Node3D.new()
	node.transform = skeleton.get_bone_global_rest(bone)
	parts.add_child(node)
	bones.append(bone)
	return node


static func _skin(plain: StandardMaterial3D, tint: Color, share: float) -> StandardMaterial3D:
	var key: Color = Color(tint, share)
	if not _skins.has(key):
		var made: StandardMaterial3D = plain.duplicate()
		made.albedo_color = Color.WHITE.lerp(tint, share)
		_skins[key] = made
	return _skins[key]

extends RefCounted
## Khớp cho mặt và chót cánh của cả 30 loài: hàm dưới, hai tai (loài biển là vây má, chim thêm mào) và đoạn cánh ngoài.
## Loài tạc sẵn miệng liền một khối thì rạch theo đường môi rồi đắp khoang miệng và lưỡi, để lúc há thấy trong miệng.
## Chạy sau dragon_joints.gd. Mọi số trong bảng đọc từ ảnh đầu nhìn ngang và nhìn thẳng.

## Mỗi loài: [điểm giữa hai mắt (m), hướng mặt (độ), khớp hàm, đường môi từ khóe ra mũi, có phải rạch môi không,
## góc khép lại so với lúc tạc (độ), chót tai bên trái, chót mào].
## Trừ hai số đầu, mọi chỗ tính bằng đề-xi-mét từ điểm giữa hai mắt: (tới trước, lên) hoặc (sang bên, lên, tới trước).
const FACES: Dictionary[String, Array] = {
	"DRG_001": [Vector3(-0.02, 1.082, 0.889), -1.9, Vector2(-1.9, -1.3), [Vector2(-0.6, -1.25), Vector2(0.2, -1.95), Vector2(1.1, -2.5)], false, 10.0, [Vector3(4.1, 1.8, -3.4)]],
	"DRG_002": [Vector3(-0.006, 1.015, 0.942), 24.6, Vector2(-2, -1.1), [Vector2(-0.7, -1.05), Vector2(0.2, -1.4), Vector2(1, -1.55), Vector2(1.9, -1.85)], true, 0.0, [Vector3(4.5, 2, -3.7)]],
	"DRG_003": [Vector3(-0.005, 1.172, 0.83), -23.7, Vector2(-1.6, -1), [Vector2(-0.45, -0.95), Vector2(0.3, -1.35), Vector2(1.3, -1.95)], false, 10.0, [Vector3(3.7, 1.5, -2.6)]],
	"DRG_004": [Vector3(0.002, 1.073, 0.884), -23.6, Vector2(-1.7, -1.2), [Vector2(-0.3, -1.35), Vector2(0.4, -1.95), Vector2(1.4, -2.45)], false, 8.0, [Vector3(4, -1.1, -2.2)]],
	"DRG_005": [Vector3(-0.007, 1.088, 0.94), -19.7, Vector2(-1.9, -1), [Vector2(-0.75, -0.95), Vector2(0, -1.35), Vector2(0.9, -1.7), Vector2(1.8, -2)], true, 0.0, [Vector3(4.3, 1.5, -3.1)]],
	"DRG_006": [Vector3(-0.004, 1.054, 0.82), -24.6, Vector2(-1.6, -1), [Vector2(-0.5, -1), Vector2(0.2, -1.6), Vector2(1.1, -2.3)], false, 10.0, [Vector3(3.8, 1.85, -2.7)]],
	"DRG_007": [Vector3(0.003, 1.094, 0.86), -24.3, Vector2(-1.6, -1.1), [Vector2(-0.1, -1), Vector2(0.1, -1.4), Vector2(0.7, -1.95), Vector2(1.1, -2.1), Vector2(1.7, -2.15)], true, 0.0, [Vector3(3.9, 1.8, -2.9)]],
	"DRG_008": [Vector3(-0.002, 1.136, 0.865), -14.9, Vector2(-1.7, -0.9), [Vector2(-0.5, -0.85), Vector2(0, -1.25), Vector2(0.5, -1.85), Vector2(1.1, -2.2)], true, 0.0, [Vector3(3.3, 2.1, -2.9)]],
	"DRG_009": [Vector3(-0.005, 1.058, 0.858), -22.8, Vector2(-1.7, -1), [Vector2(-0.5, -0.95), Vector2(0, -1.35), Vector2(0.5, -1.75), Vector2(1.4, -2.05)], true, 0.0, [Vector3(3.7, 1.9, -2.7)]],
	"DRG_010": [Vector3(0.001, 1.047, 0.865), -23.8, Vector2(-1.7, -0.9), [Vector2(-0.5, -0.95), Vector2(0.2, -1.5), Vector2(0.8, -2.05), Vector2(1.5, -2.25)], true, 0.0, [Vector3(3.2, 1.4, -2.2)]],
	"DRG_011": [Vector3(-0.01, 1.025, 0.956), -12.5, Vector2(-1.6, -1.2), [Vector2(-0.2, -1.05), Vector2(0.2, -1.45), Vector2(0.8, -1.9), Vector2(1.5, -2.05)], true, 0.0, [Vector3(3.6, 1.1, -2.6)]],
	"DRG_012": [Vector3(0.029, 0.968, 0.96), -10.0, Vector2(-1.7, -1.1), [Vector2(-0.4, -1.05), Vector2(0.1, -1.45), Vector2(0.8, -1.75), Vector2(1.4, -2)], true, 0.0, [Vector3(3.3, 1.4, -2.6)]],
	"DRG_013": [Vector3(-0.013, 0.854, 0.903), -12.8, Vector2(-1.8, -1.2), [Vector2(-0.5, -1.3), Vector2(0.3, -1.85), Vector2(0.9, -2.05), Vector2(1.4, -2)], true, 0.0, [Vector3(2.8, 1.1, -3.1)]],
	"DRG_014": [Vector3(-0.004, 1.022, 0.944), 0.2, Vector2(-1.7, -1.2), [Vector2(-0.4, -1.1), Vector2(0.1, -1.5), Vector2(0.6, -1.85), Vector2(1, -1.8), Vector2(1.8, -1.95)], true, 0.0, [Vector3(3.3, 0.25, -3)]],
	"DRG_015": [Vector3(-0.002, 1.019, 0.866), -0.4, Vector2(-1.5, -1.1), [Vector2(0, -1.1), Vector2(0.5, -1.6), Vector2(0.9, -1.5), Vector2(1.3, -1.7), Vector2(1.8, -1.95)], true, 0.0, [Vector3(3.5, 1.1, -2.6)]],
	"DRG_016": [Vector3(-0.032, 1.189, 1.184), -0.5, Vector2(-1.8, -1.4), [Vector2(-0.3, -1.7), Vector2(0.4, -2.35), Vector2(1.0, -2.62)], true, 6.0, [Vector3(2.8, 1.9, -3.6)]],
	"DRG_017": [Vector3(-0.05, 1.13, 1.156), 0.2, Vector2(-1.6, -1.1), [Vector2(-0.4, -1.4), Vector2(0.3, -2.05), Vector2(1.0, -2.28), Vector2(1.9, -2.28)], true, 0.0, [Vector3(2.4, 2.1, -3.4)]],
	"DRG_018": [Vector3(-0.096, 1.028, 1.042), -0.5, Vector2(-2, -1), [Vector2(-0.9, -1.1), Vector2(0, -1.8), Vector2(0.9, -2.5)], false, 12.0, [Vector3(3.6, 1.9, -4.5)]],
	"DRG_019": [Vector3(-0.053, 1.139, 1.047), 29.6, Vector2(-1.9, -1.1), [Vector2(-0.6, -1.1), Vector2(-0.1, -1.5), Vector2(0.6, -1.95), Vector2(1.2, -2.2), Vector2(1.8, -2.2)], true, 0.0, [Vector3(3, 2.3, -4.3)]],
	"DRG_020": [Vector3(-0.112, 1.082, 0.989), 0.0, Vector2(-2.2, -0.9), [Vector2(-1.2, -0.9), Vector2(0, -1.6), Vector2(1.3, -2.4)], false, 14.0, [Vector3(3.5, 2.4, -4.5)]],
	"DRG_021": [Vector3(0.005, 1.148, 0.655), -1.7, Vector2(-1.1, -0.6), [Vector2(-0.3, -0.65), Vector2(0.3, -0.95), Vector2(1.2, -1.2), Vector2(1.7, -1.25)], true, 0.0, [Vector3(1.8, 0.7, -2)], Vector3(0, 3.7, -4)],
	"DRG_022": [Vector3(0.008, 1.218, 0.382), 3.8, Vector2(-1, -0.8), [Vector2(-0.1, -0.85), Vector2(0.3, -1), Vector2(0.9, -1.25), Vector2(1.25, -1.35), Vector2(1.35, -1.8)], true, 0.0, [Vector3(2.2, -0.5, -2.1)], Vector3(0, 4.4, -4.4)],
	"DRG_023": [Vector3(0.0, 0.98, 0.262), 4.7, Vector2(-1.1, -0.6), [Vector2(-0.3, -0.65), Vector2(0.2, -0.9), Vector2(0.6, -1.15), Vector2(0.9, -1.35)], true, 0.0, [], Vector3(0.1, 3, -2.9)],
	"DRG_024": [Vector3(-0.003, 1.141, 0.43), 0.0, Vector2(-1, -0.8), [Vector2(0, -0.95), Vector2(0.7, -1.1), Vector2(1.25, -1.35), Vector2(1.4, -1.7)], true, 0.0, [Vector3(2.1, 2.6, -2.5)], Vector3(0, 4, -2.5)],
	"DRG_025": [Vector3(-0.001, 1.042, 0.29), 1.0, Vector2(-1.1, -0.8), [Vector2(-0.2, -1), Vector2(0.4, -1), Vector2(0.7, -1.15), Vector2(0.95, -1.45)], true, 0.0, [Vector3(1.75, 0.5, -1.75)], Vector3(0, 3.5, -3.4)],
	"DRG_026": [Vector3(-0.002, 1.128, 0.834), -44.6, Vector2(-1.5, -1.2), [Vector2(-0.05, -1.25), Vector2(0.4, -1.75), Vector2(1, -2.1)], true, 8.0, [Vector3(4.5, 1.1, -2.9), Vector3(4.6, -0.3, -2.6), Vector3(3.6, -2.3, -1.5)]],
	"DRG_027": [Vector3(-0.017, 1.203, 0.853), -23.8, Vector2(-1.5, -1.5), [Vector2(0, -1.6), Vector2(0.4, -1.95), Vector2(1.1, -2.3)], true, 8.0, [Vector3(4.7, 1, -4.6), Vector3(4.6, -0.7, -4), Vector3(3.5, -2.9, -2.4)]],
	"DRG_028": [Vector3(-0.011, 1.131, 0.774), -27.3, Vector2(-1.6, -1.2), [Vector2(-0.2, -1.3), Vector2(0.3, -1.6), Vector2(1, -2.1)], true, 8.0, [Vector3(3.9, 1.1, -3.6), Vector3(4.3, -0.6, -3.4), Vector3(3.3, -2.7, -3.4)]],
	"DRG_029": [Vector3(-0.005, 1.217, 0.894), -26.5, Vector2(-1.5, -1.5), [Vector2(0.1, -1.6), Vector2(0.4, -1.9), Vector2(1, -2.05), Vector2(1.6, -1.95)], true, 0.0, [Vector3(3.9, 0.8, -4.9), Vector3(4.2, -0.5, -4.5), Vector3(3.5, -2.6, -2.1)]],
	"DRG_030": [Vector3(-0.005, 1.144, 0.862), -20.2, Vector2(-1.7, -1.1), [Vector2(-0.4, -1.05), Vector2(0.1, -1.3), Vector2(0.8, -1.55), Vector2(1.6, -1.65)], true, 0.0, [Vector3(4.9, 0.9, -4.6), Vector3(4.6, -1, -4.2), Vector3(3.4, -2.7, -2.9)]],
}
const UNIT: float = 0.1
## Tai dài chừng này tính theo mặt lưới từ chót (m); loài không ghi thì 0,17.
const EAR: Dictionary[String, float] = {"DRG_004": 0.09, "DRG_010": 0.13, "DRG_012": 0.13, "DRG_014": 0.12, "DRG_016": 0.2, "DRG_017": 0.2, "DRG_018": 0.2, "DRG_019": 0.22, "DRG_020": 0.22, "DRG_021": 0.09, "DRG_022": 0.08, "DRG_025": 0.07, "DRG_026": 0.2, "DRG_027": 0.22, "DRG_028": 0.22, "DRG_029": 0.22, "DRG_030": 0.22}
const CREST: float = 0.24
## Răng nanh mọc từ hàm trên rủ qua môi dưới: chót và chiều dài, phần này đi theo hàm trên.
const TUSKS: Dictionary[String, Vector4] = {"DRG_029": Vector4(1.3, -3.3, 0.4, 0.14)}
## Màu cần tìm trong ảnh da để tô khoang miệng và lưỡi.
const THROAT: Color = Color(0.27, 0.09, 0.11)
const TONGUE: Color = Color(0.74, 0.33, 0.35)
const ADDED: PackedStringArray = ["face:head", "jaw:face", "ear_left:face", "ear_right:face"]

var _mesh: Array
var _count: int
## 1 là phần thuộc hàm dưới ở mép rạch, -1 là hàm trên; 1,5 và -1,5 là răng môi đã biết thuộc hàm nào; 2 là đáy khoang miệng, 0 là tính theo chỗ.
var _sides: PackedFloat32Array = []
var _face: Transform3D
var _hinge: Vector2
var _lips: PackedVector2Array = []
var _radii: PackedFloat32Array = []
var _angles: PackedFloat32Array = []
## Phần thuộc về đầu ở mỗi đỉnh, và phần thuộc cả đầu, sừng lẫn cổ: tai và mào có loài gắn lạc sang sừng hay gáy.
var _held: PackedFloat32Array = []
var _crown: PackedFloat32Array = []
## Đỉnh thêm ở chỗ rạch: nằm giữa hai đỉnh cũ (x, y) ở phần z.
var _between: Dictionary[int, Vector3] = {}
var _throat: Vector2
var _tongue: Vector2


## Các khớp thêm vào [param entries] ("tên:cha"), theo thứ tự nằm trong bộ xương.
static func entries(old: PackedStringArray) -> PackedStringArray:
	var out: PackedStringArray = old.duplicate()
	out.append_array(ADDED)
	if old.has("leg_l_shin:leg_l_thigh"):
		out.append("crest:face")
	for side: String in ["l", "r"]:
		for part: String in ["fore", "lower"]:
			if old.has("wing_%s_%s:wing_%s_upper" % [side, part, side]):
				out.append("wing_%s_tip:wing_%s_%s" % [side, side, part])
	return out


static func add(scene: Node, id: String) -> bool:
	var skeleton: Skeleton3D = scene.get_node("Skeleton")
	if skeleton.find_bone("face") >= 0 or not FACES.has(id):
		return false
	new()._add(id, skeleton, skeleton.get_node("Body") as MeshInstance3D)
	return true


func _add(id: String, skeleton: Skeleton3D, body: MeshInstance3D) -> void:
	var data: Array = FACES[id]
	var surface: Dictionary = (body.mesh.get(&"_surfaces") as Array)[0]
	_mesh = body.mesh.surface_get_arrays(0)
	_count = (_mesh[Mesh.ARRAY_VERTEX] as PackedVector3Array).size()
	var drawn: int = _count
	_sides.resize(_count)
	var bones: PackedInt32Array = _mesh[Mesh.ARRAY_BONES]
	for i: int in bones.size():
		bones[i] = body.skin.get_bind_bone(bones[i])
	_mesh[Mesh.ARRAY_BONES] = bones
	_face = Transform3D(Basis(Vector3.UP, deg_to_rad(data[1] as float)), data[0] as Vector3)
	_read_mouth(data[2] as Vector2, data[3] as Array)
	_give(_muzzle(_owned(["eyes", "lids", "horns"], skeleton)), skeleton.find_bone("head"))
	_held = _owned(["head"], skeleton)
	_crown = _owned(["head", "horns", "neck_01", "neck_02", "chest", "waist", "spine_01", "spine_02", "spine_03"], skeleton)
	var lists: Array[PackedInt32Array] = [_mesh[Mesh.ARRAY_INDEX]]
	var far: PackedFloat32Array = []
	var levels: Array = surface.get("lods", [])
	for i: int in range(0, levels.size(), 2):
		far.append(levels[i] as float)
		lists.append(_indices(levels[i + 1] as PackedByteArray, _count))
	if data[4]:
		_pick_colors(body)
		for i: int in lists.size():
			lists[i] = _cut(lists[i])
	_mesh[Mesh.ARRAY_INDEX] = lists[0]
	var graph: Dictionary[int, PackedInt32Array] = _neighbours(lists[0])
	if not data[4]:
		_sort_teeth(graph)

	var places: Dictionary[String, Vector3] = {"face": _face.origin, "jaw": _at(Vector3(0, _hinge.y, _hinge.x))}
	var shares: Dictionary[String, PackedFloat32Array] = {"jaw": _jaw_share(id)}
	for side: float in [-1.0, 1.0]:
		var tips: PackedVector3Array = []
		for tip: Vector3 in data[6] as Array:
			tips.append(_at(Vector3(tip.x * side, tip.y, tip.z) * UNIT))
		var title: String = "ear_right" if side < 0.0 else "ear_left"
		shares[title] = _flap(graph, tips, EAR.get(id, 0.17) as float, places, title)
	if data.size() > 7:
		shares["crest"] = _flap(graph, [_at((data[7] as Vector3) * UNIT)], CREST, places, "crest")
	for side: String in ["l", "r"]:
		_wing_tip(skeleton, side, places, shares)

	var old: PackedStringArray = []
	for i: int in skeleton.get_bone_count():
		var above: int = skeleton.get_bone_parent(i)
		old.append(skeleton.get_bone_name(i) + (":" + skeleton.get_bone_name(above) if above >= 0 else ""))
	for entry: String in entries(old).slice(old.size()):
		var title: String = entry.get_slice(":", 0)
		var above: int = skeleton.find_bone(entry.get_slice(":", 1))
		var bone: int = skeleton.add_bone(title)
		skeleton.set_bone_parent(bone, above)
		var place: Transform3D = Transform3D(_face.basis if skeleton.get_bone_name(above) in ["face", "head"] else Basis.IDENTITY, places.get(title, _face.origin) as Vector3)
		skeleton.set_bone_rest(bone, _rest(skeleton, above).affine_inverse() * place)
		if shares.has(title):
			_give(shares[title], bone)
	skeleton.reset_bone_poses()

	var levels_out: Dictionary = {}
	for i: int in far.size():
		levels_out[far[i]] = lists[i + 1]
	var made: ArrayMesh = ArrayMesh.new()
	var flags: int = (surface["format"] as int) & ((1 << 35) - 1) & ~((1 << 13) - 1)
	made.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, _mesh, [], levels_out, flags)
	for key: StringName in body.mesh.get_meta_list():
		made.set_meta(key, body.mesh.get_meta(key))
	if data[4]:
		made.set_meta(&"mouth_from", drawn)
	body.mesh = made
	var skin: Skin = skeleton.create_skin_from_rest_transforms()
	# Lưới tạc lúc há sẵn: dáng nghỉ khép bớt lại, còn há bao nhiêu là do clip.
	var jaw: int = skeleton.find_bone("jaw")
	for i: int in skin.get_bind_count():
		if skin.get_bind_bone(i) == jaw:
			skin.set_bind_pose(i, (_rest(skeleton, jaw) * Transform3D(Basis(Vector3.RIGHT, deg_to_rad(data[5] as float)), Vector3.ZERO)).affine_inverse())
	body.skin = skin


static func _rest(skeleton: Skeleton3D, bone: int) -> Transform3D:
	var out: Transform3D = skeleton.get_bone_rest(bone)
	var above: int = skeleton.get_bone_parent(bone)
	while above >= 0:
		out = skeleton.get_bone_rest(above) * out
		above = skeleton.get_bone_parent(above)
	return out


static func _indices(bytes: PackedByteArray, count: int) -> PackedInt32Array:
	if count > 65535:
		return bytes.to_int32_array()
	var out: PackedInt32Array = []
	out.resize(bytes.size() / 2)
	for i: int in out.size():
		out[i] = bytes.decode_u16(i * 2)
	return out


## Chỗ trong model của một điểm tính theo mặt: (sang bên, lên, tới trước), mét.
func _at(point: Vector3) -> Vector3:
	return _face * point


func _read_mouth(hinge: Vector2, lips: Array) -> void:
	_hinge = hinge * UNIT
	for point: Vector2 in lips:
		var way: Vector2 = point * UNIT - _hinge
		_lips.append(way)
		_radii.append(way.length())
		_angles.append(atan2(-way.y, way.x))


## Phần của mỗi đỉnh đang gắn vào các xương [param titles].
func _owned(titles: PackedStringArray, skeleton: Skeleton3D) -> PackedFloat32Array:
	var bones: PackedInt32Array = _mesh[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = _mesh[Mesh.ARRAY_WEIGHTS]
	var mine: PackedInt32Array = []
	for title: String in titles:
		mine.append(skeleton.find_bone(title))
	var out: PackedFloat32Array = []
	out.resize(_count)
	for i: int in _count * 4:
		if mine.has(bones[i]):
			out[i / 4] += weights[i]
	return out


## (cách khớp hàm bao xa, thấp hơn đường môi bao nhiêu góc).
func _polar(point: Vector3) -> Vector2:
	var here: Vector3 = _face.affine_inverse() * point
	var way: Vector2 = Vector2(here.z, here.y) - _hinge
	var far: float = way.length()
	var lip: float = _angles[0]
	for i: int in range(1, _radii.size()):
		if far > _radii[i - 1]:
			lip = lerpf(_angles[i - 1], _angles[i], clampf(inverse_lerp(_radii[i - 1], _radii[i], far), 0.0, 1.0))
	return Vector2(far, angle_difference(lip, atan2(-way.y, way.x)))


## Mõm phải đi trọn theo đầu. Có loài cằm gắn nhầm vào cổ, ngoái đầu là méo miệng. Mắt, mi và sừng ([param apart]) có xương riêng.
func _muzzle(apart: PackedFloat32Array) -> PackedFloat32Array:
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	var out: PackedFloat32Array = []
	out.resize(_count)
	for i: int in _count:
		var here: Vector3 = _face.affine_inverse() * points[i]
		var at: Vector2 = _polar(points[i])
		if at.x < _radii[-1] * 1.2 and absf(here.x) < 0.25:
			out[i] = smoothstep(0.0, _radii[0] * 0.7, here.z - _hinge.x) * (1.0 - smoothstep(0.7, 1.2, at.y)) * (1.0 if apart[i] < 0.01 else 0.0)
	return out


func _jaw_share(id: String) -> PackedFloat32Array:
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	var out: PackedFloat32Array = []
	out.resize(_count)
	var tusk: Vector4 = TUSKS.get(id, Vector4.ZERO)
	for i: int in _count:
		if _held[i] <= 0.0:
			continue
		if _sides[i] == 2.0:
			out[i] = 0.5
			continue
		var at: Vector2 = _polar(points[i])
		# Trước khóe môi thì tách hẳn hai hàm, sau khóe thì da má giãn dần.
		var apart: float = smoothstep(_radii[0], _radii[0] + 0.035, at.x)
		var below: float = _sides[i] if _sides[i] != 0.0 else signf(at.y)
		if _between.has(i):
			# Trong má thì đi đúng theo cạnh cũ, nên chỗ rạch không hở ra với tam giác bên cạnh.
			var parents: Vector3 = _between[i]
			out[i] = lerpf(lerpf(out[int(parents.x)], out[int(parents.y)], parents.z), 1.0 if below > 0.0 else 0.0, apart)
			continue
		var share: float = lerpf(smoothstep(-0.45, 0.45, at.y), 1.0 if below > 0.0 else 0.0, apart) * (1.0 - smoothstep(0.75, 1.45, at.y))
		if tusk.w > 0.0:
			var here: Vector3 = _face.affine_inverse() * points[i]
			var tooth: Vector3 = Vector3(signf(here.x) * tusk.x, tusk.y, tusk.z) * UNIT
			if absf(here.x - tooth.x) < 0.045 and absf(here.z - tooth.z) < 0.05 and here.y < tooth.y + tusk.w:
				share = 0.0
		out[i] = share * smoothstep(0.3, 0.8, _held[i])
	return out


## Miệng tạc há sẵn: răng và lưỡi chìa qua đường giữa hai môi vẫn thuộc về hàm mà chúng mọc ra.
func _sort_teeth(graph: Dictionary[int, PackedInt32Array]) -> void:
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	var unsure: Dictionary[int, float] = {}
	var far: PackedFloat32Array = []
	far.resize(_count)
	far.fill(INF)
	var queue: Array[int] = []
	for i: int in _count:
		if _held[i] <= 0.3:
			continue
		var at: Vector2 = _polar(points[i])
		if at.x < _radii[0] or absf(at.y) > 1.3:
			continue
		if absf(at.y) > 0.3:
			_sides[i] = signf(at.y) * 1.5
			far[i] = 0.0
			queue.append(i)
		else:
			unsure[i] = at.y
	while not queue.is_empty():
		var next: Array[int] = []
		for from: int in queue:
			for to: int in graph.get(from, PackedInt32Array()) as PackedInt32Array:
				var there: float = far[from] + points[from].distance_to(points[to])
				if unsure.has(to) and there < far[to] - 0.00001:
					far[to] = there
					_sides[to] = _sides[from]
					next.append(to)
		queue = next


## Các đỉnh nối nhau; đỉnh trùng chỗ (mép UV) coi là một.
func _neighbours(list: PackedInt32Array) -> Dictionary[int, PackedInt32Array]:
	var out: Dictionary[int, PackedInt32Array] = {}
	var twins: Dictionary[Vector3i, int] = {}
	var same: PackedInt32Array = []
	same.resize(_count)
	for i: int in _count:
		var key: Vector3i = _spot(i)
		if not twins.has(key):
			twins[key] = i
		else:
			_link(out, i, twins[key])
	for i: int in range(0, list.size(), 3):
		for k: int in 3:
			_link(out, list[i + k], list[i + (k + 1) % 3])
	return out


static func _link(graph: Dictionary[int, PackedInt32Array], a: int, b: int) -> void:
	for pair: Vector2i in [Vector2i(a, b), Vector2i(b, a)]:
		var near: PackedInt32Array = graph.get(pair.x, PackedInt32Array())
		near.append(pair.y)
		graph[pair.x] = near


## Phần vểnh ra khỏi đầu, tính theo quãng đường trên mặt da từ chót: chót đi hết, gốc đứng yên. Ghi luôn chỗ khớp ở gốc.
func _flap(graph: Dictionary[int, PackedInt32Array], tips: PackedVector3Array, long: float, places: Dictionary[String, Vector3], title: String) -> PackedFloat32Array:
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	var share: PackedFloat32Array = []
	share.resize(_count)
	if tips.is_empty():
		return share
	var far: PackedFloat32Array = []
	far.resize(_count)
	far.fill(INF)
	var queue: Array[int] = []
	for tip: Vector3 in tips:
		var best: int = -1
		var gap: float = INF
		for i: int in _count:
			# Chót thật nằm xa tâm đầu nhất trong vùng quanh điểm đọc từ ảnh.
			var away: float = points[i].distance_to(tip) - 0.45 * points[i].distance_to(_face.origin)
			if _crown[i] > 0.3 and points[i].distance_to(tip) < 0.11 and away < gap:
				gap = away
				best = i
		if best < 0:
			push_warning("%s: không thấy chót ở %s" % [title, tip])
			continue
		far[best] = 0.0
		queue.append(best)
	while not queue.is_empty():
		var next: Array[int] = []
		for from: int in queue:
			for to: int in graph.get(from, PackedInt32Array()) as PackedInt32Array:
				var there: float = far[from] + points[from].distance_to(points[to])
				if there < far[to] - 0.00001 and there < long * 1.15:
					far[to] = there
					next.append(to)
		queue = next
	var root: Vector3 = Vector3.ZERO
	var parts: int = 0
	for i: int in _count:
		if far[i] > long * 0.85 and far[i] < INF:
			root += points[i]
			parts += 1
		share[i] = smoothstep(0.0, 0.62, 1.0 - far[i] / long) * smoothstep(0.1, 0.5, _crown[i]) if far[i] < long else 0.0
	places[title] = root / maxi(parts, 1)
	return share


## Nửa ngoài của cánh: màng và lông đầu cánh trễ nhịp so với cẳng cánh.
func _wing_tip(skeleton: Skeleton3D, side: String, places: Dictionary[String, Vector3], shares: Dictionary[String, PackedFloat32Array]) -> void:
	var elbow: int = maxi(skeleton.find_bone("wing_%s_fore" % side), skeleton.find_bone("wing_%s_lower" % side))
	if elbow < 0:
		return
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	var bones: PackedInt32Array = _mesh[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = _mesh[Mesh.ARRAY_WEIGHTS]
	var from: Vector3 = _rest(skeleton, elbow).origin
	var end: Vector3 = from
	var mine: PackedFloat32Array = []
	mine.resize(_count)
	for i: int in _count:
		for k: int in 4:
			if bones[i * 4 + k] == elbow:
				mine[i] += weights[i * 4 + k]
		if mine[i] > 0.5 and points[i].distance_to(from) > end.distance_to(from):
			end = points[i]
	var title: String = "wing_%s_tip" % side
	places[title] = from.lerp(end, 0.45)
	var way: Vector3 = end - from
	for i: int in _count:
		mine[i] *= smoothstep(0.2, 0.7, (points[i] - from).dot(way) / maxf(way.length_squared(), 0.0001))
	shares[title] = mine


## Chuyển phần [param share] của mỗi đỉnh sang [param bone], các xương cũ nhường đều. Cánh lấy đúng phần của cẳng cánh.
func _give(share: PackedFloat32Array, bone: int) -> void:
	var bones: PackedInt32Array = _mesh[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = _mesh[Mesh.ARRAY_WEIGHTS]
	for i: int in _count:
		var part: float = minf(share[i], 1.0)
		if part < 0.004:
			continue
		var place: int = 0
		for k: int in 4:
			weights[i * 4 + k] *= 1.0 - part
			if weights[i * 4 + k] < weights[i * 4 + place]:
				place = k
		var there: int = bones.slice(i * 4, i * 4 + 4).find(bone)
		if there >= 0 and weights[i * 4 + there] > 0.0:
			weights[i * 4 + there] += part
		else:
			bones[i * 4 + place] = bone
			weights[i * 4 + place] = part
		var total: float = 0.0
		for k: int in 4:
			total += weights[i * 4 + k]
		for k: int in 4:
			weights[i * 4 + k] /= total
	_mesh[Mesh.ARRAY_BONES] = bones
	_mesh[Mesh.ARRAY_WEIGHTS] = weights


## Rạch các tam giác nằm ngang đường môi và đắp khoang miệng sau chỗ rạch. Đường rạch lấn vào má một đoạn:
## ở đó hai mép đi cùng nhau nên vẫn kín, qua khóe môi mới tách dần.
func _cut(list: PackedInt32Array) -> PackedInt32Array:
	var out: PackedInt32Array = []
	var made: Dictionary[Vector2i, Vector2i] = {}
	var seam: Array[Vector2i] = []
	var before: int = _count
	var polar: Dictionary[int, Vector2] = {}
	for i: int in range(0, list.size(), 3):
		var corners: PackedInt32Array = [list[i], list[i + 1], list[i + 2]]
		var above: int = 0
		var inside: bool = true
		for corner: int in corners:
			if not polar.has(corner):
				polar[corner] = _polar((_mesh[Mesh.ARRAY_VERTEX] as PackedVector3Array)[corner])
			above += 1 if polar[corner].y < 0.0 else 0
			inside = inside and _held[corner] > 0.5 and polar[corner].x > _radii[0] * 0.4 and absf(polar[corner].y) < 1.2
		if not inside or above in [0, 3]:
			out.append_array(corners)
			continue
		# Đỉnh nằm riêng một phía đường môi đứng đầu, giữ nguyên chiều quay.
		var alone: int = 0
		while (polar[corners[alone]].y < 0.0) != (above == 1):
			alone += 1
		var a: int = corners[alone]
		var b: int = corners[(alone + 1) % 3]
		var c: int = corners[(alone + 2) % 3]
		var ab: Vector2i = _split(made, a, b, polar)
		var ac: Vector2i = _split(made, a, c, polar)
		var top: bool = above == 1
		var near: Vector2i = Vector2i(ab.x, ac.x) if top else Vector2i(ab.y, ac.y)
		var rest: Vector2i = Vector2i(ab.y, ac.y) if top else Vector2i(ab.x, ac.x)
		out.append_array([a, near.x, near.y, rest.x, b, c, rest.x, c, rest.y])
		seam.append_array([ab, ac])
	if _count > before:
		out = _mend(out, made)
		_fill(out, seam)
	return out


## Tam giác không bị rạch nhưng chung cạnh với chỗ rạch cũng nhận đỉnh mới trên cạnh ấy, để hai bên luôn khít.
func _mend(list: PackedInt32Array, made: Dictionary[Vector2i, Vector2i]) -> PackedInt32Array:
	var cuts: Dictionary[Array, float] = {}
	for edge: Vector2i in made:
		var from: Vector3i = _spot(edge.x)
		var to: Vector3i = _spot(edge.y)
		var part: float = _between[made[edge].x].z
		cuts[[from, to]] = part
		cuts[[to, from]] = 1.0 - part
	var out: PackedInt32Array = []
	for i: int in range(0, list.size(), 3):
		var ring: PackedInt32Array = []
		for k: int in 3:
			var a: int = list[i + k]
			var b: int = list[i + (k + 1) % 3]
			ring.append(a)
			if not cuts.has([_spot(a), _spot(b)]):
				continue
			var key: Vector2i = Vector2i(mini(a, b), maxi(a, b))
			if not made.has(key):
				var part: float = cuts[[_spot(key.x), _spot(key.y)]]
				made[key] = Vector2i(_new_point(key.x, key.y, part, -1.0), _new_point(key.x, key.y, part, 1.0))
			ring.append(made[key].x)
		if ring.size() == 3:
			out.append_array(ring)
			continue
		# Bắt đầu từ một đỉnh mới thì mọi tam giác trong quạt đều có diện tích.
		var first: int = 0
		while not _between.has(ring[first]):
			first += 1
		for k: int in range(1, ring.size() - 1):
			out.append_array([ring[first], ring[(first + k) % ring.size()], ring[(first + k + 1) % ring.size()]])
	return out


func _spot(point: int) -> Vector3i:
	return Vector3i(((_mesh[Mesh.ARRAY_VERTEX] as PackedVector3Array)[point] * 5000.0).round())


## Đỉnh mới ở chỗ cạnh a-b cắt đường môi: (bản của hàm trên, bản của hàm dưới).
func _split(made: Dictionary[Vector2i, Vector2i], a: int, b: int, polar: Dictionary[int, Vector2]) -> Vector2i:
	var key: Vector2i = Vector2i(mini(a, b), maxi(a, b))
	if not made.has(key):
		var part: float = clampf(polar[key.x].y / (polar[key.x].y - polar[key.y].y), 0.0, 1.0)
		made[key] = Vector2i(_new_point(key.x, key.y, part, -1.0), _new_point(key.x, key.y, part, 1.0))
	return made[key]


func _new_point(a: int, b: int, part: float, side: float) -> int:
	for kind: int in Mesh.ARRAY_INDEX:
		var list: Variant = _mesh[kind]
		if list == null:
			continue
		if list is PackedVector3Array:
			var points: PackedVector3Array = list
			var mixed: Vector3 = points[a].lerp(points[b], part)
			points.append(mixed.normalized() if kind == Mesh.ARRAY_NORMAL else mixed)
			_mesh[kind] = points
		elif list is PackedVector2Array:
			var points: PackedVector2Array = list
			points.append(points[a].lerp(points[b], part))
			_mesh[kind] = points
		elif list is PackedColorArray:
			var colors: PackedColorArray = list
			colors.append(colors[a].lerp(colors[b], part))
			_mesh[kind] = colors
		elif list is PackedInt32Array:
			var bones: PackedInt32Array = list
			for k: int in 4:
				bones.append(bones[(a if part < 0.5 else b) * 4 + k])
			_mesh[kind] = bones
		else:
			var values: Variant = list
			var size: int = values.size() / _count
			for k: int in size:
				if kind == Mesh.ARRAY_WEIGHTS or kind == Mesh.ARRAY_TANGENT and k == 3:
					values.append(values[(a if part < 0.5 else b) * size + k])
				else:
					values.append(lerp(values[a * size + k], values[b * size + k], part))
			_mesh[kind] = values
	for list: PackedFloat32Array in [_held, _crown]:
		list.append(lerpf(list[a], list[b], part))
	_sides.append(side)
	if a != b:
		_between[_count] = Vector3(a, b, part)
	elif _between.has(a):
		_between[_count] = _between[a]
	_count += 1
	return _count - 1


## Vòm miệng treo ở mép trên, sàn miệng nằm ở mép dưới, gặp nhau ở họng; khép miệng thì hai mặt áp vào nhau.
func _fill(out: PackedInt32Array, seam: Array[Vector2i]) -> void:
	var throat: Vector2 = _hinge + _lips[0] * 0.8
	var up: Vector3 = _face.basis.y
	var deep: Vector3 = _at(Vector3(0, throat.y, throat.x))
	var roof: int = _inner(seam[0].x, deep, -up, _throat, 2.0)
	var floor_end: int = _inner(seam[0].x, deep, up, _throat, 2.0)
	var copies: Dictionary[int, int] = {}
	for i: int in range(0, seam.size(), 2):
		for top: bool in [true, false]:
			var from: int = seam[i].x if top else seam[i].y
			var to: int = seam[i + 1].x if top else seam[i + 1].y
			for edge: int in [from, to]:
				if not copies.has(edge):
					copies[edge] = _inner(edge, (_mesh[Mesh.ARRAY_VERTEX] as PackedVector3Array)[edge], -up if top else up, _throat, -1.0 if top else 1.0)
			_face_to(out, copies[from], copies[to], roof if top else floor_end, -up if top else up)
	# Lưỡi: một dải gồ dọc sàn miệng.
	var end: Vector2 = _lips[0].lerp(_lips[-1], 0.72)
	var rows: Array[PackedInt32Array] = []
	for step: int in 4:
		var t: float = step / 3.0
		var middle: Vector2 = _hinge + _lips[0].lerp(end, t)
		var wide: float = [0.03, 0.036, 0.03, 0.012][step] * clampf(_radii[-1] / 0.34, 0.5, 1.0)
		var row: PackedInt32Array = []
		for x: float in [-1.0, 0.0, 1.0]:
			var lift: float = 0.018 if x == 0.0 else 0.009
			row.append(_inner(seam[0].y, _at(Vector3(x * wide, middle.y + lift, middle.x)), (up + _face.basis.x * x * 0.6).normalized(), _tongue, 1.0))
		rows.append(row)
	for step: int in 3:
		for k: int in 2:
			_face_to(out, rows[step][k], rows[step][k + 1], rows[step + 1][k], up)
			_face_to(out, rows[step][k + 1], rows[step + 1][k + 1], rows[step + 1][k], up)


func _inner(like: int, place: Vector3, normal: Vector3, color: Vector2, side: float) -> int:
	var made: int = _new_point(like, like, 0.0, side)
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	points[made] = place
	_mesh[Mesh.ARRAY_VERTEX] = points
	var normals: PackedVector3Array = _mesh[Mesh.ARRAY_NORMAL]
	normals[made] = normal
	_mesh[Mesh.ARRAY_NORMAL] = normals
	var uv: PackedVector2Array = _mesh[Mesh.ARRAY_TEX_UV]
	uv[made] = color
	_mesh[Mesh.ARRAY_TEX_UV] = uv
	_held[made] = 1.0
	if place.distance_to(points[like]) > 0.0001:
		_between.erase(made)
	return made


## Thêm tam giác sao cho mặt trước quay về [param way] (Godot: mặt trước theo chiều kim đồng hồ).
func _face_to(out: PackedInt32Array, a: int, b: int, c: int, way: Vector3) -> void:
	var points: PackedVector3Array = _mesh[Mesh.ARRAY_VERTEX]
	if (points[b] - points[a]).cross(points[c] - points[a]).dot(way) > 0.0:
		out.append_array([a, c, b])
	else:
		out.append_array([a, b, c])


## UV.x từ 1 là họng, từ 2 là lưỡi: dragon_paint.gdshaderinc tô màu riêng. Vật liệu thường thì ảnh lặp lại,
## nên phần lẻ trỏ vào chỗ có màu gần nhất trong ảnh da.
func _pick_colors(body: MeshInstance3D) -> void:
	var skin: BaseMaterial3D = body.material_override as BaseMaterial3D
	if skin == null or skin.albedo_texture == null:
		return
	var picture: Image = skin.albedo_texture.get_image()
	if picture.is_compressed():
		picture.decompress()
	picture.clear_mipmaps()
	picture.resize(256, 256, Image.INTERPOLATE_TRILINEAR)
	_throat = _find_color(picture, THROAT) + Vector2(1, 0)
	_tongue = _find_color(picture, TONGUE) + Vector2(2, 0)


static func _find_color(picture: Image, wanted: Color) -> Vector2:
	var best: Vector2i
	var least: float = INF
	for y: int in range(1, picture.get_height() - 1):
		for x: int in range(1, picture.get_width() - 1):
			var gap: float = 0.0
			for near: Vector2i in [Vector2i.ZERO, Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]:
				var color: Color = picture.get_pixel(x + near.x, y + near.y)
				gap += Vector3(color.r - wanted.r, color.g - wanted.g, color.b - wanted.b).length()
			if gap < least:
				least = gap
				best = Vector2i(x, y)
	return (Vector2(best) + Vector2(0.5, 0.5)) / Vector2(picture.get_size())

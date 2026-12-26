extends SceneTree
## Đổi .glb trong art/buildings, art/props và art/enemies thành lưới có ảnh màu ở thư mục cùng tên trong assets/models; game dùng ngay, không sửa code.
## Chạy: godot --headless --path <thư mục client> -s res://tools/import_buildings.gd [-- BLD_001 ...]

const SOURCE: String = "res://art/"
const TARGET: String = "res://assets/models/"
const FOLDERS: PackedStringArray = ["buildings/", "props/", "enemies/"]
const MAX_TRIANGLES: int = 3000
## Giàn giáo Nhà chính nhiều thanh mảnh, và cả đảo chỉ có một.
const MORE_TRIANGLES: Dictionary[String, int] = {"props/Scaffold_5": 7200}
const MAX_PICTURE: int = 1024
## Đáy được lệch mặt đất từng này mét.
const GROUND_SLACK: float = 0.02
## Loài bay lơ lửng trên mặt đất; trùng HOVER trong tools/art/prepare_prop.py.
const HOVER: Dictionary[String, float] = {"enemies/ENM_003": 0.2, "enemies/ENM_016": 0.12}
## Vật phẩm dựng sẵn lên công trình: tên .glb, chỗ đặt, cỡ.
const PROPS: Dictionary[String, Array] = {
	"BLD_009": ["BrassTelescope", Vector3(0.95, 0.05, 0.85), 0.62],
	"BLD_010": ["CrystalCluster", Vector3(0.18, 0.82, -0.42), 1.0],
	"BLD_012": ["BronzeBell", Vector3(0.45, 0.04, 0.55), 0.5],
	"BLD_013": ["GuardianStone", Vector3(0.95, 0.04, 0.95), 0.6],
	"BLD_014": ["HerbCauldron", Vector3(0.75, 0.04, 0.95), 0.6],
	"BLD_016": ["MarketGoods", Vector3(-0.2, 0.06, 0.75), 0.9],
	"BLD_017": ["AllianceBanner", Vector3(1.2, 0.0, 0.85), 1.0],
}
## Ảnh nén cho GPU, ASTC 6×6 trên Android, giống ảnh của rồng.
const PICTURE_IMPORT: String = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=2
compress/high_quality=true
compress/high_quality_mode=2
mipmaps/generate=true
detect_3d/compress_to=0
"""

var _failed: bool = false


func _initialize() -> void:
	var wanted: PackedStringArray = OS.get_cmdline_user_args()
	var ready: Dictionary[String, Array] = {}
	for folder: String in FOLDERS:
		for file: String in DirAccess.get_files_at(SOURCE + folder):
			var id: String = file.get_basename()
			if file.get_extension() != "glb" or PROPS.values().any(func(prop: Array) -> bool: return prop[0] == id) or not wanted.is_empty() and not wanted.has(id):
				continue
			var parts: Array[Dictionary] = [_read(folder + id, Transform3D.IDENTITY)]
			if PROPS.has(id):
				var prop: Array = PROPS[id]
				parts.append(_read(folder + (prop[0] as String), Transform3D(Basis.from_scale(Vector3.ONE * (prop[2] as float)), prop[1] as Vector3)))
			if parts.all(func(part: Dictionary) -> bool: return not part.is_empty()):
				ready[folder + id] = parts
	# Ảnh phải được Godot nhập xong thì lưới mới trỏ tới bản nén.
	if OS.execute(OS.get_executable_path(), ["--headless", "--path", ProjectSettings.globalize_path("res://"), "--import"]) != 0:
		_fail("Godot không nhập được ảnh")
	for id: String in ready:
		_write(id, ready[id])
	quit(1 if _failed else 0)


## Đọc một .glb, ghi ảnh màu ra TARGET. Trả về rỗng khi tệp sai quy ước.
func _read(id: String, place: Transform3D) -> Dictionary:
	var document: GLTFDocument = GLTFDocument.new()
	var state: GLTFState = GLTFState.new()
	if document.append_from_file(SOURCE + id + ".glb", state) != OK:
		return _fail(id + ": không đọc được")
	var scene: Node = document.generate_scene(state)
	var bodies: Array[Node] = scene.find_children("*", "MeshInstance3D", true, false)
	if scene is MeshInstance3D:
		bodies.append(scene)
	if bodies.size() != 1 or (bodies[0] as MeshInstance3D).mesh.get_surface_count() != 1:
		scene.free()
		return _fail(id + ": cần đúng một lưới, một vật liệu")
	var body: MeshInstance3D = bodies[0]
	var at: Transform3D = body.transform
	var above: Node3D = body.get_parent() as Node3D
	while above != null:
		at = above.transform * at
		above = above.get_parent() as Node3D
	var skin: BaseMaterial3D = body.mesh.surface_get_material(0) as BaseMaterial3D
	var arrays: Array = body.mesh.surface_get_arrays(0)
	scene.free()
	if skin == null or skin.albedo_texture == null or arrays[Mesh.ARRAY_TEX_UV] == null:
		return _fail(id + ": thiếu ảnh màu hoặc UV")
	var picture: Image = skin.albedo_texture.get_image()
	if maxi(picture.get_width(), picture.get_height()) > MAX_PICTURE:
		return _fail("%s: ảnh %s lớn hơn %d px" % [id, picture.get_size(), MAX_PICTURE])
	_place(arrays, place * at)
	picture.convert(Image.FORMAT_RGB8)
	picture.save_png(TARGET + id + ".png")
	if not FileAccess.file_exists(TARGET + id + ".png.import"):
		FileAccess.open(TARGET + id + ".png.import", FileAccess.WRITE).store_string(PICTURE_IMPORT)
	return {"picture": TARGET + id + ".png", "arrays": arrays}


func _place(arrays: Array, at: Transform3D) -> void:
	var spots: PackedVector3Array = at * (arrays[Mesh.ARRAY_VERTEX] as PackedVector3Array)
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	for i: int in normals.size():
		normals[i] = (at.basis * normals[i]).normalized()
	arrays[Mesh.ARRAY_VERTEX] = spots
	arrays[Mesh.ARRAY_NORMAL] = normals
	arrays[Mesh.ARRAY_TANGENT] = null


func _write(id: String, parts: Array) -> void:
	var made: ImporterMesh = ImporterMesh.new()
	var triangles: int = 0
	for part: Dictionary in parts:
		var skin: StandardMaterial3D = StandardMaterial3D.new()
		skin.albedo_texture = load(part["picture"] as String)
		skin.roughness = 1.0
		skin.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
		var arrays: Array = part["arrays"]
		made.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {}, skin)
		triangles += (arrays[Mesh.ARRAY_INDEX] as PackedInt32Array).size() / 3
	made.generate_lods(25.0, 60.0, [])
	var mesh: ArrayMesh = made.get_mesh()
	var low: float = mesh.get_aabb().position.y
	var most: int = MORE_TRIANGLES.get(id, MAX_TRIANGLES)
	if triangles > most or absf(low - HOVER.get(id, 0.0)) > GROUND_SLACK:
		_fail("%s: %d tam giác (tối đa %d), đáy ở %.3f m" % [id, triangles, most, low])
		return
	var error: Error = ResourceSaver.save(mesh, TARGET + id + ".res", ResourceSaver.FLAG_COMPRESS)
	if error != OK:
		_fail("%s: không lưu được, %s" % [id, error_string(error)])
		return
	print("%s %d tam giác, %s" % [id, triangles, mesh.get_aabb().size])


func _fail(why: String) -> Dictionary:
	_failed = true
	printerr(why)
	return {}

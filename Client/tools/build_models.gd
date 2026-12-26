extends SceneTree
## Dựng model của công trình và rồng vào assets/models. Model là tệp sinh ra: sửa hình thì sửa tools/models rồi chạy lại.
## Chạy: godot --headless --path <thư mục client> -s res://tools/build_models.gd [-- BLD_001 DRG_001 ...]
## Chỉ clip: -- --clips-only DRG_001 (đại diện của họ), rồi -- --steps [DRG_001 ...] để đặt lại bàn chân từng loài.
## Thêm khớp cho cảnh nhập từ trước: -- --joints [DRG_001 ...]

const BUILDINGS: String = "res://assets/models/buildings/"
const DRAGONS: String = "res://assets/models/dragons/"

## Model của họa sĩ, nhập bằng tools/import_dragon.gd; không ghi đè.
const ART: String = "res://art/dragons/"
const RAW: String = "res://assets/models/raw/"
## Công trình của họa sĩ, nhập bằng tools/import_buildings.gd.
const HOUSES: String = "res://art/buildings/"

const Builder := preload("models/model_builder.gd")
const BuildingSculptor := preload("models/building_sculptor.gd")
const DragonSculptor := preload("models/dragon_sculptor.gd")
const DragonClips := preload("models/dragon_clips.gd")
const DragonFeet := preload("models/dragon_feet.gd")
const DragonJoints := preload("models/dragon_joints.gd")
const ImportDragon := preload("import_dragon.gd")
const Import := preload("models/dragon_import.gd")
const Specs := preload("models/dragon_specs.gd")

var _buildings: PackedStringArray = []
var _species: PackedStringArray = []
var _houses: Array[Builder] = []
var _dragons: Array[DragonSculptor] = []
var _failed: bool = false


func _has_art(id: String) -> bool:
	return not id.is_empty() and (FileAccess.file_exists(ART + id + ".glb") or FileAccess.file_exists(RAW + id + ".glb"))


func _initialize() -> void:
	for folder: String in [BUILDINGS, DRAGONS]:
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(folder))
	var wanted: PackedStringArray = OS.get_cmdline_user_args()
	if wanted.has("--joints"):
		for i: int in range(1, 31):
			var id: String = "DRG_%03d" % i
			if wanted.size() == 1 or wanted.has(id):
				_save_joints(id)
		quit(1 if _failed else 0)
		return
	if wanted.has("--steps"):
		for i: int in range(1, 31):
			var id: String = "DRG_%03d" % i
			if wanted.size() == 1 or wanted.has(id):
				_save_steps(id)
		quit(1 if _failed else 0)
		return
	if wanted.has("--clips-only"):
		if wanted.size() != 2 or wanted[0] != "--clips-only" or not Import.REPRESENTATIVES.has(wanted[1]):
			push_error("--clips-only cần mã rồng đại diện của một họ")
			quit(1)
			return
		var family: Specs.Rig = Specs.of(wanted[1]).rig
		_save_clips(family, DragonJoints.names_of(Import.RIGS[family]), Import.BASE_PLACES[family])
		quit(1 if _failed else 0)
		return
	for def: Catalog.Building in Catalog.p1().buildings:
		if not wanted.is_empty() and not wanted.has(def.id):
			continue
		if FileAccess.file_exists(HOUSES + def.id + ".glb"):
			print("%s giữ nguyên: đang dùng model của họa sĩ trong %s" % [def.id, HOUSES])
		else:
			_buildings.append(def.id)
	for i: int in range(1, 31):
		var id: String = "DRG_%03d" % i
		if not wanted.is_empty() and not wanted.has(id):
			continue
		if _has_art(id):
			print("%s giữ nguyên: đang dùng model của họa sĩ" % id)
		else:
			_species.append(id)
	_houses.resize(_buildings.size())
	_dragons.resize(_species.size())
	var total: int = _houses.size() + _dragons.size()
	if total == 0:
		quit(0)
		return
	# Nặn hình chạy song song; tạo Mesh phải ở luồng chính.
	WorkerThreadPool.wait_for_group_task_completion(WorkerThreadPool.add_group_task(_sculpt, total))
	for i: int in _buildings.size():
		_save(_houses[i].build(false), BUILDINGS + _buildings[i] + ".res", _houses[i].triangles())
	var done: Dictionary[int, bool] = {}
	for i: int in _species.size():
		var made: DragonSculptor = _dragons[i]
		_save(_scene(made, _species[i]), DRAGONS + _species[i] + ".scn", made.builder.triangles())
		var rig: Specs.Rig = Specs.of(_species[i]).rig
		if not done.has(rig):
			done[rig] = true
			var base: int = made.bone("spine_04" if rig == Specs.Rig.SERPENT else "pelvis")
			_save_clips(rig, DragonJoints.names_of(Import.RIGS[rig]), made.bone_places[base])
	quit(1 if _failed else 0)


func _save_clips(rig: Specs.Rig, bones: PackedStringArray, base: Vector3) -> void:
	var path: String = DRAGONS + _clips_name(rig)
	_save(_keep_art(DragonClips.new().library(rig, bones, base), path), path, 0)


## Thêm khớp cho cảnh đã nhập từ trước. Nhập lại .glb thì khớp tự có, không cần chạy.
func _save_joints(id: String) -> void:
	var path: String = DRAGONS + id + ".scn"
	var before: PackedScene = load(path)
	var scene: Node = before.instantiate(PackedScene.GEN_EDIT_STATE_MAIN)
	if DragonJoints.add(scene, id):
		var packed: PackedScene = PackedScene.new()
		packed.pack(scene)
		ImportDragon._keep_node_ids(packed, before)
		_save(packed, path, 0)
	scene.free()


## Đặt lại bàn chân của một loài theo clip của họ. Chạy lại sau khi đổi clip chung hoặc đổi khớp của model.
func _save_steps(id: String) -> void:
	var scene: Node = (load(DRAGONS + id + ".scn") as PackedScene).instantiate()
	var family: int = Import.family_of(id)
	var made: AnimationLibrary = DragonFeet.new().bake(scene, family, load(DRAGONS + _clips_name(family)) as AnimationLibrary)
	scene.free()
	if made != null:
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(DRAGONS + "steps"))
		_save(made, DRAGONS + "steps/" + id + ".res", 0)


func _sculpt(index: int) -> void:
	if index < _buildings.size():
		_houses[index] = BuildingSculptor.new().build(_buildings[index])
	else:
		var made: DragonSculptor = DragonSculptor.new()
		made.sculpt(_species[index - _buildings.size()])
		_dragons[index - _buildings.size()] = made


static func _clips_name(rig: int) -> String:
	return "clips_%s.res" % (Specs.Rig.find_key(rig) as String).to_lower()


## Clip nhập từ .glb của họa sĩ thắng clip viết bằng code.
func _keep_art(made: AnimationLibrary, path: String) -> AnimationLibrary:
	var old: AnimationLibrary = load(path) if ResourceLoader.exists(path) else null
	if old != null:
		for clip: String in old.get_animation_list():
			var source: String = old.get_animation(clip).get_meta("from_glb", "")
			if _has_art(source):
				if made.has_animation(clip):
					made.remove_animation(clip)
				made.add_animation(clip, old.get_animation(clip))
	return made


func _scene(made: DragonSculptor, id: String) -> PackedScene:
	var root_node: Node3D = Node3D.new()
	root_node.name = "Dragon"
	var skeleton: Skeleton3D = Skeleton3D.new()
	skeleton.name = "Skeleton"
	root_node.add_child(skeleton)
	skeleton.owner = root_node
	for i: int in made.bone_names.size():
		skeleton.add_bone(made.bone_names[i])
		var parent: int = made.bone_parents[i]
		skeleton.set_bone_parent(i, parent)
		skeleton.set_bone_rest(i, Transform3D(Basis.IDENTITY, made.bone_places[i] - (made.bone_places[parent] if parent >= 0 else Vector3.ZERO)))
	skeleton.reset_bone_poses()
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Body"
	body.mesh = made.builder.build(true)
	body.material_override = load("res://assets/models/model.tres")
	var spec: Specs.Spec = Specs.of(id)
	body.set_meta("skin", spec.skin)
	body.set_meta("belly", spec.belly)
	skeleton.add_child(body)
	body.owner = root_node
	body.skin = skeleton.create_skin_from_rest_transforms()
	body.skeleton = NodePath("..")
	var player: AnimationPlayer = AnimationPlayer.new()
	player.name = "Clips"
	root_node.add_child(player)
	player.owner = root_node
	var packed: PackedScene = PackedScene.new()
	DragonJoints.add(root_node, id)
	packed.pack(root_node)
	root_node.free()
	return packed


func _save(resource: Resource, path: String, triangles: int) -> void:
	var error: Error = ResourceSaver.save(resource, path, ResourceSaver.FLAG_COMPRESS)
	_failed = _failed or error != OK
	print("%s %d tam giác%s" % [path.get_file(), triangles, "" if error == OK else " LỖI %d" % error])

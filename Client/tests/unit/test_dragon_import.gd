extends TestCase
## Đường nhập rồng .glb (tools/import_dragon.gd). Tệp giả ở đây có xương xoay lung tung và nhỏ một nửa, như khi xuất từ Blender.

const Import := preload("res://tools/models/dragon_import.gd")
const Joints := preload("res://tools/models/dragon_joints.gd")
const Tool: String = "res://tools/import_dragon.gd"


func test_rig_list_matches_the_models_in_the_game() -> void:
	for i: int in 30:
		var id: String = "DRG_%03d" % (i + 1)
		var skeleton: Skeleton3D = (load(DragonModel.FOLDER + id + ".scn") as PackedScene).instantiate().get_node("Skeleton")
		var bones: PackedStringArray = []
		for bone: int in skeleton.get_bone_count():
			var parent: int = skeleton.get_bone_parent(bone)
			bones.append(skeleton.get_bone_name(bone) + (":" + skeleton.get_bone_name(parent) if parent >= 0 else ""))
		equal(" ".join(bones), Joints.rig_of(Import.RIGS[i / 5]), id)
		var base: int = skeleton.find_bone(Import.BASES[i / 5])
		check(skeleton.get_bone_global_rest(base).origin.distance_to(Import.BASE_PLACES[i / 5]) < 0.001, id + " base")
		skeleton.get_parent().free()


func test_blender_dragon_keeps_its_shape_and_moves_the_same() -> void:
	for id: String in Import.REPRESENTATIVES:
		var family: int = Import.family_of(id)
		var plain: Node3D = (load(DragonModel.FOLDER + id + ".scn") as PackedScene).instantiate()
		var clips: AnimationLibrary = load(DragonModel.FOLDER + DragonModel.CLIPS[family])
		var scene: Node3D = _blender(plain, clips, family)
		var made: Import = Import.new()
		made.room = 400 # Lưới mẫu lấy từ game nên đã có sẵn khoang miệng.
		check(made.convert_scene(scene, id, clips), id + ": " + "; ".join(made.errors))
		var before: AABB = (plain.get_node("Skeleton/Body") as MeshInstance3D).mesh.get_aabb()
		var body: MeshInstance3D = made.root.get_node("Skeleton/Body")
		check(before.position.distance_to(body.mesh.get_aabb().position) < 0.01 and before.end.distance_to(body.mesh.get_aabb().end) < 0.01, "%s changed shape: %s %s" % [id, before, body.mesh.get_aabb()])
		check(body.material_override is StandardMaterial3D, id + " material")
		var skeleton: Skeleton3D = made.root.get_node("Skeleton")
		for socket: String in Import.SOCKETS:
			check(skeleton.has_node(socket + "/" + socket), "%s has no %s" % [id, socket])
		for clip: String in ["walk", "attack"]:
			for t: float in [0.0, 0.2, 0.5]:
				var gap: float = _gap(plain.get_node("Skeleton") as Skeleton3D, _from_template(clips.get_animation(clip), family), skeleton, made.library.get_animation(clip), t)
				check(gap < 0.02, "%s %s at %.1f s is off by %.3f" % [id, clip, t, gap])
		equal(made.library.get_animation_list().size(), clips.get_animation_list().size(), id + " keeps the shared clips")
		made.root.free()
		scene.free()
		plain.free()


func test_broken_files_are_refused() -> void:
	var clips: AnimationLibrary = load(DragonModel.FOLDER + DragonModel.CLIPS[0])
	var plain: Node3D = (load(DragonModel.FOLDER + "DRG_001.scn") as PackedScene).instantiate()
	var backwards: Node3D = _blender(plain, clips)
	(backwards.get_child(0) as Node3D).rotate_y(PI)
	check(not Import.new().convert_scene(backwards, "DRG_001", clips), "faces -Z")
	var nameless: Node3D = _blender(plain, clips)
	var bones: Skeleton3D = nameless.find_children("*", "Skeleton3D", true, false)[0]
	bones.set_bone_name(bones.find_bone("head"), "Bone.001")
	var made: Import = Import.new()
	check(not made.convert_scene(nameless, "DRG_001", clips) and "; ".join(made.errors).contains("head"), "no head bone")
	var heavy: Node3D = _blender(plain, clips)
	var body: MeshInstance3D = heavy.find_children("*", "MeshInstance3D", true, false)[0]
	body.get_parent().add_child(body.duplicate())
	made = Import.new()
	check(not made.convert_scene(heavy, "DRG_001", clips) and "; ".join(made.errors).contains("4500"), "too many triangles")
	for node: Node in [backwards, nameless, heavy, plain]:
		node.free()


## Script nhập không nằm trong bản cài, nên chỉ kiểm nó còn được project gọi tới.
func test_every_glb_goes_through_the_import_script() -> void:
	var defaults: Dictionary = ProjectSettings.get_setting("importer_defaults/scene", {})
	equal(defaults.get("import_script/path", ""), Tool, "import script")
	check(FileAccess.file_exists(Tool), Tool)


## Clip như họa sĩ giao: chỉ có xương của khung mẫu, không có khớp thêm của game (dragon_joints.gd).
func _from_template(clip: Animation, family: int) -> Animation:
	var names: PackedStringArray = []
	for entry: String in Import.RIGS[family].split(" "):
		names.append(entry.get_slice(":", 0))
	var made: Animation = clip.duplicate()
	for track: int in range(made.get_track_count() - 1, -1, -1):
		if not names.has(made.track_get_path(track).get_subname(0)):
			made.remove_track(track)
	return made


## Cùng con rồng và clip, nhưng mỗi xương có hướng nghỉ riêng và cả tệp nhỏ một nửa.
func _blender(plain: Node3D, clips: AnimationLibrary, family: int = 0) -> Node3D:
	var from: Skeleton3D = plain.get_node("Skeleton")
	var scene: Node3D = Node3D.new()
	var armature: Node3D = Node3D.new()
	armature.scale = Vector3.ONE * 0.5
	scene.add_child(armature)
	var skeleton: Skeleton3D = Skeleton3D.new()
	skeleton.name = "Skeleton3D"
	armature.add_child(skeleton)
	var turns: Array[Basis] = []
	for i: int in from.get_bone_count():
		turns.append(Basis.from_euler(Vector3(i * 0.7, i * 1.3, i * 0.4)))
		var parent: int = from.get_bone_parent(i)
		skeleton.add_bone(from.get_bone_name(i))
		skeleton.set_bone_parent(i, parent)
		var before: Basis = turns[parent].inverse() if parent >= 0 else Basis.IDENTITY
		skeleton.set_bone_rest(i, Transform3D(before * turns[i], before * from.get_bone_rest(i).origin))
	skeleton.reset_bone_poses()
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Dragon_LOD0"
	body.mesh = (from.get_node("Body") as MeshInstance3D).mesh
	skeleton.add_child(body)
	body.skin = skeleton.create_skin_from_rest_transforms()
	var library: AnimationLibrary = AnimationLibrary.new()
	for clip: String in ["walk", "attack"]:
		var source: Animation = _from_template(clips.get_animation(clip), family)
		var made: Animation = Animation.new()
		made.length = source.length
		for track: int in source.get_track_count():
			var bone: int = from.find_bone(source.track_get_path(track).get_subname(0))
			var parent: int = from.get_bone_parent(bone)
			var before: Basis = turns[parent].inverse() if parent >= 0 else Basis.IDENTITY
			var type: Animation.TrackType = source.track_get_type(track)
			if type == Animation.TYPE_SCALE_3D:
				continue
			var copy: int = made.add_track(type)
			made.track_set_path(copy, "Armature/Skeleton3D:" + from.get_bone_name(bone))
			for step: int in roundi(source.length * 30) + 1:
				var t: float = minf(step / 30.0, source.length)
				if type == Animation.TYPE_ROTATION_3D:
					made.rotation_track_insert_key(copy, t, (before * Basis(source.rotation_track_interpolate(track, t)) * turns[bone]).get_rotation_quaternion())
				else:
					made.position_track_insert_key(copy, t, before * source.position_track_interpolate(track, t))
		library.add_animation("QWL@" + clip, made)
	var player: AnimationPlayer = AnimationPlayer.new()
	player.add_animation_library("", library)
	scene.add_child(player)
	return scene


## Khớp lệch xa nhất giữa hai bộ xương ở cùng một lúc của clip; [param b] chỉ có xương của khung mẫu.
func _gap(a: Skeleton3D, first: Animation, b: Skeleton3D, second: Animation, t: float) -> float:
	_pose(a, first, t)
	_pose(b, second, t)
	var worst: float = 0.0
	for i: int in b.get_bone_count():
		worst = maxf(worst, _at(a, a.find_bone(b.get_bone_name(i))).distance_to(_at(b, i)))
	return worst


## Tự nhân từ gốc ra: get_bone_global_pose giữ mãi lần đọc đầu khi khung xương chưa nằm trong cây.
func _at(skeleton: Skeleton3D, bone: int) -> Vector3:
	var place: Transform3D = Transform3D.IDENTITY
	while bone >= 0:
		place = skeleton.get_bone_pose(bone) * place
		bone = skeleton.get_bone_parent(bone)
	return place.origin


func _pose(skeleton: Skeleton3D, clip: Animation, t: float) -> void:
	skeleton.reset_bone_poses()
	for track: int in clip.get_track_count():
		var bone: int = skeleton.find_bone(clip.track_get_path(track).get_subname(0))
		match clip.track_get_type(track):
			Animation.TYPE_ROTATION_3D: skeleton.set_bone_pose_rotation(bone, clip.rotation_track_interpolate(track, t))
			Animation.TYPE_POSITION_3D: skeleton.set_bone_pose_position(bone, clip.position_track_interpolate(track, t))

extends TestCase

const BUILDING_TRIANGLES: int = 3000
const DRAGON_TRIANGLES: int = 4500


func test_every_building_has_a_model_within_budget() -> void:
	for def: Catalog.Building in Catalog.p1().buildings:
		var path: String = BuildingView.FOLDER + def.id + ".res"
		check(ResourceLoader.exists(path), def.id + " has no model")
		var mesh: ArrayMesh = load(path)
		var box: AABB = mesh.get_aabb()
		check(_triangles(mesh) <= BUILDING_TRIANGLES, "%s has %d triangles" % [def.id, _triangles(mesh)])
		check(maxf(box.size.x, box.size.z) <= def.footprint + 0.35, "%s spills out of its plot: %s" % [def.id, box.size])


func test_every_species_has_its_own_moving_model() -> void:
	for i: int in range(1, 31):
		var id: String = "DRG_%03d" % i
		check(Catalog.p1().species(id) != null and ResourceLoader.exists(DragonModel.FOLDER + id + ".scn"), id + " has no model")
		var model: DragonModel = DragonModel.new(id)
		var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
		var body: MeshInstance3D = skeleton.get_node("Body")
		var player: AnimationPlayer = model.find_child("Clips", true, false)
		check(_triangles(body.mesh as ArrayMesh) <= DRAGON_TRIANGLES, "%s has %d triangles" % [id, _triangles(body.mesh as ArrayMesh)])
		check(skeleton.get_bone_count() <= 25, id + " has too many bones")
		for clip: String in ["idle", "walk", "eat", "happy", "attack", "hit", "defeat"]:
			check(player.has_animation(clip), "%s cannot %s" % [id, clip])
			for track: int in player.get_animation(clip).get_track_count():
				var bone: String = player.get_animation(clip).track_get_path(track).get_subname(0)
				check(skeleton.find_bone(bone) >= 0, "%s: %s moves missing bone %s" % [id, clip, bone])
		model.free()


func test_dragons_grow_with_age() -> void:
	var baby: DragonModel = DragonModel.new("DRG_001", DragonState.Age.BABY)
	var adult: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT)
	check(baby.height < adult.height, "Adults must be taller than babies")
	baby.free()
	adult.free()


## Hình tạm của bậc một: rồng nào cũng có đủ hai nhánh, đủ xương để gắn, thân không đổi cỡ.
func test_every_first_evolution_has_a_look() -> void:
	for node: Catalog.Evolution in Catalog.p1().evolutions:
		var plain: DragonModel = DragonModel.new(node.species_id)
		var evolved: DragonModel = DragonModel.new(node.species_id, DragonState.Age.ADULT, node.id)
		var pieces: Array[Node] = evolved.find_children("*", "BoneAttachment3D", true, false)
		equal(pieces.size(), 2, node.id)
		for piece: BoneAttachment3D in pieces:
			check((evolved.find_child("Skeleton", true, false) as Skeleton3D).find_bone(piece.bone_name) >= 0, "%s hangs on a missing bone %s" % [node.id, piece.bone_name])
		equal(evolved.height, plain.height, "size stays")
		plain.free()
		evolved.free()


func test_defeated_dragon_lies_down_even_with_reduced_motion() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = true
	var dragon: DragonModel = DragonModel.new("DRG_001")
	Settings.add_child(dragon)
	var skeleton: Skeleton3D = dragon.find_child("Skeleton", true, false)
	var pelvis: int = skeleton.find_bone("pelvis")
	var standing: float = skeleton.get_bone_pose_position(pelvis).y
	dragon.play(&"defeat")
	check(skeleton.get_bone_pose_position(pelvis).y < standing - 0.1, "The dragon is still standing")
	dragon.free()
	Settings.reduced_motion = before


static func _triangles(mesh: ArrayMesh) -> int:
	var total: int = 0
	for surface: int in mesh.get_surface_count():
		total += mesh.surface_get_array_index_len(surface) / 3
	return total

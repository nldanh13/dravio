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
		for clip: String in ["idle", "walk", "sleep", "work", "eat", "happy", "attack", "hit", "defeat", "nose_touch", "greet_bow", "parent_greet", "play_pounce", "play_dodge", "shy_turn", "beg_food", "yawn", "stretch", "look_sky", "evolve_pose", "idle_restless", "idle_lazy", "walk_young", "walk_tired", "sleep_left", "sleep_right"]:
			check(player.has_animation(clip), "%s cannot %s" % [id, clip])
			for track: int in player.get_animation(clip).get_track_count():
				var bone: String = player.get_animation(clip).track_get_path(track).get_subname(0)
				check(skeleton.find_bone(bone) >= 0, "%s: %s moves missing bone %s" % [id, clip, bone])
		model.free()


func test_repeated_dragon_actions_start_a_new_clip_but_keep_walk_and_defeat() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var dragon := DragonModel.new("DRG_001")
	Settings.add_child(dragon)
	var player: AnimationPlayer = dragon.find_child("Clips", true, false)
	dragon.rest = &"work"
	for clip: StringName in [&"happy", &"eat", &"attack", &"hit"]:
		dragon.play(clip)
		var length := dragon.duration(clip)
		player.advance(length * 0.8)
		dragon.play(clip, 2.0)
		var beat := 0.5 if clip == &"attack" else length * 0.5
		player.advance(beat / 2.0)
		equal(player.current_animation, String(clip), "repeat %s before returning to rest" % clip)
		check(is_equal_approx(player.current_animation_position, beat), "new %s uses the new rate" % clip)
		player.advance(length)
		equal(player.current_animation, "work", "resume the chosen rest after %s" % clip)

	dragon.play(&"walk")
	player.advance(0.2)
	dragon.play(&"walk", 1.5)
	player.advance(0.1)
	check(is_equal_approx(player.current_animation_position, 0.35), "keep the step when changing speed")
	dragon.play(&"defeat")
	player.advance(0.3)
	dragon.play(&"defeat")
	player.advance(0.1)
	check(is_equal_approx(player.current_animation_position, 0.4), "do not restart the fall")
	dragon.free()
	Settings.reduced_motion = before
	Settings.changed.emit()


func test_settings_keep_the_dragon_in_step_until_motion_is_reduced() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var dragon := DragonModel.new("DRG_001")
	Settings.add_child(dragon)
	var player: AnimationPlayer = dragon.find_child("Clips", true, false)
	dragon.play(&"attack", 2.0)
	player.advance(0.1)
	dragon.rest = &"work"
	# Đổi tốc độ xem trận và kéo âm lượng đều phát changed.
	Settings.changed.emit()
	equal(player.current_animation, "attack", "keep the strike")
	player.advance(0.15)
	check(is_equal_approx(player.current_animation_position, 0.5), "reach contact at the original rate")
	player.advance(dragon.duration(&"attack"))
	equal(player.current_animation, "work", "keep the queued pose")

	dragon.play(&"walk", 1.4)
	player.advance(0.1)
	Settings.changed.emit()
	equal(player.current_animation, "walk", "keep walking while the island moves the dragon")
	check(is_equal_approx(player.current_animation_position, 0.14), "keep the step phase")
	Settings.reduced_motion = true
	Settings.changed.emit()
	check(not player.is_playing(), "freeze on reduced motion")
	Settings.reduced_motion = false
	Settings.changed.emit()
	equal(player.current_animation, "work", "resume the rest pose")
	dragon.free()
	Settings.reduced_motion = before
	Settings.changed.emit()


func test_reduced_motion_uses_the_rest_pose_even_mid_blend() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = true
	var dragon := DragonModel.new("DRG_001", DragonState.Age.BABY)
	var leader := PersonModel.new(PersonModel.Look.LEADER_F)
	Settings.add_child(dragon)
	Settings.add_child(leader)
	var bones: Skeleton3D = dragon.find_child("Skeleton", true, false)
	var joints: Skeleton3D = leader.get_node("Skeleton")
	var pose := _pose(bones)
	var standing := _pose(joints)
	# Ngắt ngay khi đang pha hai dáng và khi cử chỉ đã hiện rõ.
	for seconds: float in [0.05, 0.4]:
		Settings.reduced_motion = false
		dragon.play(&"happy")
		leader.play(&"wave")
		dragon._player.advance(seconds)
		leader.clips().advance(seconds)
		Settings.reduced_motion = true
		check(not dragon._player.is_playing() and not leader.clips().is_playing(), "stop both gestures")
		for i in pose.size():
			check(bones.get_bone_pose(i).is_equal_approx(pose[i]), "dragon at rest: " + bones.get_bone_name(i))
		for i in standing.size():
			check(joints.get_bone_pose(i).is_equal_approx(standing[i]), "leader at rest: " + joints.get_bone_name(i))
	dragon.free()
	leader.free()
	Settings.reduced_motion = before


func _pose(skeleton: Skeleton3D) -> Array[Transform3D]:
	var pose: Array[Transform3D] = []
	for i in skeleton.get_bone_count():
		pose.append(skeleton.get_bone_pose(i))
	return pose


func test_dragons_grow_with_age() -> void:
	var baby: DragonModel = DragonModel.new("DRG_001", DragonState.Age.BABY)
	var adult: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT)
	check(baby.height < adult.height, "Adults must be taller than babies")
	baby.free()
	adult.free()


## Hình tạm của hai bậc đầu: rồng nào cũng có đủ hai nhánh, đủ xương để gắn, thân không đổi cỡ.
func test_every_evolution_has_a_look() -> void:
	for node: Catalog.Evolution in Catalog.p1().evolutions:
		var plain: DragonModel = DragonModel.new(node.species_id)
		var evolved: DragonModel = DragonModel.new(node.species_id, DragonState.Age.ADULT, node.id)
		var skeleton: Skeleton3D = evolved.find_child("Skeleton", true, false)
		var worn: MeshInstance3D = skeleton.get_node("Evolved")
		var held: Dictionary[int, bool] = {}
		for bone: int in worn.mesh.surface_get_arrays(0)[Mesh.ARRAY_BONES] as PackedInt32Array:
			held[bone] = true
		check(held.has(skeleton.find_bone("head")), node.id + " wears nothing on its head")
		held.erase(0)
		equal(held.size(), 1 + node.tier, node.id)
		equal(evolved.height, plain.height, "size stays")
		plain.free()
		evolved.free()


## Loài nào cũng vẽ được mọi kiểu gen, và gen thường hay chưa biết thì giữ nguyên hình gốc.
func test_known_look_genes_show_on_every_species() -> void:
	var all: Dictionary[String, String] = {}
	for gene: String in GeneRules.looks():
		check(GeneLook.GENES.has(gene), gene + " is not drawn")
		all[gene] = "palette_a+palette_b" if gene.ends_with("_color") and gene != "eye_color" else "variant"
	for species: Catalog.Species in Catalog.p1().species_list:
		var plain: DragonModel = DragonModel.new(species.id)
		var dressed: DragonModel = DragonModel.new(species.id, DragonState.Age.ADULT, "", all)
		var bones: Skeleton3D = dressed.find_child("Skeleton", true, false)
		check(bones.find_bone("horns") >= 0 and bones.find_bone("tip") >= 0, species.id + " has no horns or tail tip to stretch")
		check(bones.get_bone_pose_scale(bones.find_bone("horns")).y > 1.1, species.id + " horns")
		check((bones.get_node("Body") as MeshInstance3D).material_override is ShaderMaterial, species.id + " skin")
		check((plain.find_child("Body", true, false) as MeshInstance3D).material_override is StandardMaterial3D, species.id + " stays plain")
		equal(dressed.height, plain.height, "size stays")
		plain.free()
		dressed.free()


func test_only_different_looks_change_the_dragon() -> void:
	equal(GeneLook.key({"base_color": "palette_a", "horn": "standard", "horn:2": "variant", "hp": "7", "atk~": "2-6"}), "", "nothing to draw")
	check(GeneLook.key({"base_color": "palette_b"}) != GeneLook.key({"base_color": "palette_a+palette_b"}), "both colours are another look")
	var horned: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT, "", {"horn": "variant"})
	check((horned.find_child("Body", true, false) as MeshInstance3D).material_override is StandardMaterial3D, "longer horns need no other skin")
	horned.free()


## Rồng tiến hóa vẫn ngả màu theo nhánh khi có gen màu.
func test_evolved_dragon_keeps_its_tint_with_genes() -> void:
	var node: Catalog.Evolution = Catalog.p1().evolutions[0]
	var evolved: DragonModel = DragonModel.new(node.species_id, DragonState.Age.ADULT, node.id)
	var both: DragonModel = DragonModel.new(node.species_id, DragonState.Age.ADULT, node.id, {"base_color": "palette_b"})
	var tint: Color = ((evolved.find_child("Body", true, false) as MeshInstance3D).material_override as StandardMaterial3D).albedo_color
	equal(((both.find_child("Body", true, false) as MeshInstance3D).material_override as ShaderMaterial).get_shader_parameter(&"tint"), tint, "tint")
	evolved.free()
	both.free()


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


func test_rare_dragons_shine() -> void:
	equal(RarityGlow.extras("Rare", PaceKeeper.HIGH, false).size(), 0)
	equal(RarityGlow.extras("Epic", PaceKeeper.HIGH, false).size(), 0, "only the rim")
	equal(RarityGlow.extras("Mythic", PaceKeeper.LOW, false).size(), 0, "a weak phone draws nothing more")
	equal(RarityGlow.extras("Legendary", PaceKeeper.MEDIUM, false), ["halo"] as Array[String])
	equal(RarityGlow.extras("Mythic", PaceKeeper.MEDIUM, false), ["halo", "sparks"] as Array[String])
	equal(RarityGlow.extras("Mythic", PaceKeeper.HIGH, true), ["halo"] as Array[String], "no sparks when motion is reduced")
	for rarity: String in ["Rare", "Epic", "Mythic"]:
		var dragon: DragonState = DragonState.new()
		dragon.species_id = "DRG_001"
		dragon.rarity = rarity
		dragon.element = "wood"
		var plain: DragonModel = DragonModel.new(dragon.species_id)
		var model: DragonModel = DragonModel.new(dragon.species_id)
		RarityGlow.dress(model, dragon)
		equal(model.height, plain.height, "the light never changes the size")
		var skin: ShaderMaterial = (model.find_child("Body", true, false) as MeshInstance3D).material_override as ShaderMaterial
		equal(skin != null, rarity != "Rare", rarity)
		model.free()
		plain.free()

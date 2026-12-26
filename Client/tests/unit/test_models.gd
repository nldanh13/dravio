extends TestCase

const BUILDING_TRIANGLES: int = 3000
## 4500 của họa sĩ, cộng khoang miệng game đắp thêm (dragon_face.gd).
const DRAGON_TRIANGLES: int = 4500 + 200
const DragonImport := preload("res://tools/import_dragon.gd")


func test_every_building_has_a_model_within_budget() -> void:
	for def: Catalog.Building in Catalog.p1().buildings:
		var path: String = BuildingView.FOLDER + def.id + ".res"
		check(ResourceLoader.exists(path), def.id + " has no model")
		var mesh: ArrayMesh = load(path)
		var box: AABB = mesh.get_aabb()
		check(_triangles(mesh) <= BUILDING_TRIANGLES, "%s has %d triangles" % [def.id, _triangles(mesh)])
		check(maxf(box.size.x, box.size.z) <= def.footprint + 0.35, "%s spills out of its plot: %s" % [def.id, box.size])


func test_scenery_and_goods_have_models() -> void:
	for piece: Array in ShoreLife.PIECES + ShoreLife.FOREST:
		check(ResourceLoader.exists(ShoreLife.FOLDER + (piece[0] as String) + ".res"), str(piece[0]))
	for type: String in BuildingView.GOODS:
		check(ResourceLoader.exists(BuildingView.PROPS + (BuildingView.GOODS[type][0] as String) + ".res"), type)


func test_every_species_has_its_own_moving_model() -> void:
	for i: int in range(1, 31):
		var id: String = "DRG_%03d" % i
		var glb := id + ".glb"
		check(not (FileAccess.file_exists("res://art/dragons/" + glb) and FileAccess.file_exists("res://assets/models/raw/" + glb)), id + " has two import sources")
		check(Catalog.p1().species(id) != null and ResourceLoader.exists(DragonModel.FOLDER + id + ".scn"), id + " has no model")
		var model: DragonModel = DragonModel.new(id)
		var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
		var body: MeshInstance3D = skeleton.get_node("Body")
		var player: AnimationPlayer = model.find_child("Clips", true, false)
		check(_triangles(body.mesh as ArrayMesh) <= DRAGON_TRIANGLES, "%s has %d triangles" % [id, _triangles(body.mesh as ArrayMesh)])
		check(skeleton.get_bone_count() <= 39, id + " has too many bones")
		for clip: String in ["idle", "walk", "sleep", "work", "eat", "happy", "attack", "hit", "defeat", "guard", "breathe", "alert", "hungry_sniff", "shake_dry", "reveal_roar", "dangle", "swim", "nose_touch", "greet_bow", "parent_greet", "play_pounce", "play_dodge", "shy_turn", "beg_food", "yawn", "stretch", "look_sky", "evolve_pose", "idle_restless", "idle_lazy", "walk_young", "walk_tired", "sleep_left", "sleep_right"]:
			check(player.has_animation(clip), "%s cannot %s" % [id, clip])
			for track: int in player.get_animation(clip).get_track_count():
				# Hơi thở là tham số của da, không phải xương.
				if player.get_animation(clip).track_get_type(track) == Animation.TYPE_VALUE:
					continue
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


## Con non cánh nhỏ, sừng ngắn, chưa có lửa; lớn lên thì từng thứ to dần.
func test_wings_horns_and_tail_fire_grow_with_age() -> void:
	for id: String in ["DRG_006", "DRG_007", "DRG_008", "DRG_021"]:
		var last: Dictionary[String, float] = {"wing_l_upper": 0.0, "wing_r_upper": 0.0, "horns": 0.0}
		var fire: float = 0.0
		for age: int in 3:
			var model: DragonModel = DragonModel.new(id, age as DragonState.Age)
			var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
			for bone: String in last:
				var size: float = skeleton.get_bone_pose_scale(skeleton.find_bone(bone)).x
				check(size > last[bone], "%s %s at age %d" % [id, bone, age])
				last[bone] = size
			var flame: TailFire = model.find_child("TailFire", true, false)
			if TailFire.SPECIES.has(id):
				equal(flame != null, age > 0, "%s fire at age %d" % [id, age])
				if flame != null:
					check(flame.scale.y > fire, "%s fire grows" % id)
					fire = flame.scale.y
			else:
				check(flame == null, id + " has no fire")
			model.free()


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
		var skin: ShaderMaterial = (bones.get_node("Body") as MeshInstance3D).material_override as ShaderMaterial
		var original: MeshInstance3D = plain.find_child("Body", true, false)
		check(skin != null, species.id + " skin")
		check(skin != null and skin.shader == GeneLook.HAND_PAINTED, species.id + " genes use painted colours")
		if original.has_meta("hand_painted"):
			equal(original.material_override, original.get_meta("hand_painted"), species.id + " keeps its paint")
		equal(dressed.height, plain.height, "size stays")
		plain.free()
		dressed.free()


func test_glowing_skins_breathe_except_on_low_quality() -> void:
	var quality: String = Settings.quality
	for id: String in LivingSkin.LOOKS:
		for level: String in [PaceKeeper.MEDIUM, PaceKeeper.LOW]:
			Settings.quality = level
			var model: DragonModel = DragonModel.new(id)
			equal((model.find_child("Body", true, false) as MeshInstance3D).material_overlay != null, level != PaceKeeper.LOW, "%s on %s" % [id, level])
			model.free()
	Settings.quality = quality
	var other: DragonModel = DragonModel.new("DRG_001")
	check((other.find_child("Body", true, false) as MeshInstance3D).material_overlay == null, "Other skins cost nothing more")
	other.free()


## Mí phải thu hẳn vào đầu khi mở mắt, nếu không sẽ chòi ra ở sống mũi.
func test_lids_hide_while_awake_and_cover_the_eyes_asleep() -> void:
	for name: String in DragonModel.CLIPS:
		var book: AnimationLibrary = load(DragonModel.FOLDER + name)
		for clip: String in ["idle", "sleep"]:
			var made: Animation = book.get_animation(clip)
			var size: Vector3 = made.scale_track_interpolate(made.find_track("Skeleton:lids", Animation.TYPE_SCALE_3D), 0.0)
			check(size.x < 0.1 if clip == "idle" else size.x > 0.99, "%s %s" % [name, clip])


func test_only_different_looks_change_the_dragon() -> void:
	equal(GeneLook.key({"base_color": "palette_a", "horn": "standard", "horn:2": "variant", "hp": "7", "atk~": "2-6"}), "", "nothing to draw")
	check(GeneLook.key({"base_color": "palette_b"}) != GeneLook.key({"base_color": "palette_a+palette_b"}), "both colours are another look")
	var horned: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT, "", {"horn": "variant"})
	var body: MeshInstance3D = horned.find_child("Body", true, false)
	equal(body.material_override, body.get_meta("hand_painted"), "longer horns need no other skin")
	horned.free()


## Mỗi loài có hai con mắt riêng trong ảnh màu, chớp được và liếc được. Sừng và đuôi không bám vào ngực, cánh hay chân.
func test_every_species_has_living_eyes_and_clean_joints() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		var model := DragonModel.new(species.id)
		var body: MeshInstance3D = model.find_child("Body", true, false)
		var paint := body.material_override as ShaderMaterial
		for eye: StringName in [&"eye_left", &"eye_right"]:
			if species.id == "DRG_001" and eye == &"eye_right":
				continue # Hai mắt Rồng Mộc dùng chung một ô.
			var tile: Vector3 = paint.get_shader_parameter(eye) if paint.get_shader_parameter(eye) != null else Vector3.ZERO
			check(tile.z > 0.02 and tile.z < 0.06, "%s %s tile: %s" % [species.id, eye, tile])
		model.gaze = Vector2(3, -0.5)
		equal(model.gaze, Vector2(1, -0.5), "gaze stays within the eye")
		equal(body.get_instance_shader_parameter(&"gaze"), Vector2(1, -0.5), species.id + " gaze reaches the shader")
		check(_torn_edges(model, "eat") + _torn_edges(model, "sleep") < 60, "%s: %d + %d edges torn while eating and asleep" % [species.id, _torn_edges(model, "eat"), _torn_edges(model, "sleep")])
		model.free()


## LOD dùng lại đỉnh của LOD0 thì giữ đúng chỗ trên ảnh màu. LOD có đỉnh riêng từng lấy nhầm chỗ,
## nên nhìn từ xa rồng như tranh bị kéo méo. Chỉ LOD dựng tay của Rồng Mộc được có đỉnh riêng.
func test_far_dragons_keep_their_painted_surface() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		if species.id == "DRG_001":
			continue
		var model := DragonModel.new(species.id)
		var mesh: Mesh = (model.find_child("Body", true, false) as MeshInstance3D).mesh
		var used: Dictionary[int, bool] = {}
		for corner: int in mesh.surface_get_arrays(0)[Mesh.ARRAY_INDEX] as PackedInt32Array:
			used[corner] = true
		var levels := _wood_levels(mesh)
		check(levels.size() > 1, species.id + " has a lighter level")
		for level: PackedInt32Array in levels:
			# Mép rạch môi và khoang miệng (dragon_face.gd) đắp riêng cho từng mức, UV nội suy từ chính đỉnh của LOD0.
			var mouth: int = mesh.get_meta(&"mouth_from", 1 << 30)
			check(Array(level).all(func(corner: int) -> bool: return used.has(corner) or corner >= mouth), species.id + " level borrows other vertices")
		model.free()


func test_dragons_breathe_with_the_chest_only() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		var model := DragonModel.new(species.id)
		var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
		var arrays := (skeleton.get_node("Body") as MeshInstance3D).mesh.surface_get_arrays(0)
		var swell: PackedFloat32Array = arrays[Mesh.ARRAY_CUSTOM0]
		var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
		var most: float = 0.0
		var stiff: float = 0.0
		for i: int in swell.size():
			most = maxf(most, swell[i])
			var held: String = skeleton.get_bone_name(bones[i * 4])
			if held in ["head", "horns"] or held.ends_with("_foot") or held.ends_with("_toes"):
				stiff = maxf(stiff, swell[i])
		check(most > 0.015, species.id + " chest swells")
		check(stiff < most * 0.5, species.id + " head and paws keep their size")
		for clip: String in ["idle", "sleep", "breathe"]:
			var motion := model._player.get_animation(clip)
			check(motion.find_track(^"Skeleton/Body:instance_shader_parameters/breath", Animation.TYPE_VALUE) >= 0, "%s breathes in %s" % [species.id, clip])
		model.free()


## Bắp đùi phải đi theo chân, không dính vào hông: đó là lý do rồng từng bước như que cứng.
func test_thighs_belong_to_the_legs() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		var model := DragonModel.new(species.id)
		var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
		var arrays := (skeleton.get_node("Body") as MeshInstance3D).mesh.surface_get_arrays(0)
		var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
		var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
		var held: Dictionary[String, int] = {}
		for i: int in bones.size() / 4:
			if weights[i * 4] > 0.5:
				var title: String = skeleton.get_bone_name(bones[i * 4])
				held[title] = held.get(title, 0) + 1
		for i: int in skeleton.get_bone_count():
			var title: String = skeleton.get_bone_name(i)
			if title.begins_with("leg_") or title.begins_with("fin_"):
				if title.ends_with("_upper") or title.ends_with("_thigh"):
					check(held.get(title, 0) >= 10, "%s %s moves its own skin (%d)" % [species.id, title, held.get(title, 0)])
		model.free()


## Số cạnh lưới bị kéo dài gần gấp đôi ở giữa một động tác: dấu hiệu đỉnh bám nhầm xương.
static func _torn_edges(model: DragonModel, clip: String) -> int:
	var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
	var body: MeshInstance3D = skeleton.get_node("Body")
	model._player.play(clip, 0.0)
	model._player.seek(model.duration(clip) * 0.4, true)
	var arrays := body.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var corners: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
	var transforms: Array[Transform3D] = []
	for bind: int in body.skin.get_bind_count():
		transforms.append(skeleton.get_bone_global_pose(body.skin.get_bind_bone(bind)) * body.skin.get_bind_pose(bind))
	var posed := PackedVector3Array()
	for i: int in vertices.size():
		var point := Vector3.ZERO
		for j: int in range(i * 4, i * 4 + 4):
			if weights[j] > 0:
				point += transforms[bones[j]] * vertices[i] * weights[j]
		posed.append(point)
	var torn := 0
	for i: int in corners.size():
		var a := corners[i]
		var b := corners[i + 1 if i % 3 < 2 else i - 2]
		var before := vertices[a].distance_to(vertices[b])
		var after := posed[a].distance_to(posed[b])
		if after - before > 0.05 and after > before * 1.8:
			torn += 1
	return torn


func test_eye_colour_keeps_the_painted_surface_of_each_species() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		var id := species.id
		var scene := (load(DragonModel.FOLDER + id + ".scn") as PackedScene).instantiate()
		var source := (scene.get_node("Skeleton/Body") as MeshInstance3D).material_override as StandardMaterial3D
		var plain := DragonModel.new(id)
		var changed := DragonModel.new(id, DragonState.Age.ADULT, "", {"eye_color": "variant"})
		var base: ShaderMaterial = (plain.find_child("Body", true, false) as MeshInstance3D).material_override
		var skin: ShaderMaterial = (changed.find_child("Body", true, false) as MeshInstance3D).material_override
		# So với cảnh nhập, vì cả hai shader có thể cùng bỏ mất ảnh gốc.
		check(source.albedo_texture != null, id + " has a painted atlas")
		check(base.get_shader_parameter(&"vertex_paint") != true, id + " samples the atlas")
		equal(base.get_shader_parameter(&"albedo_tex"), source.albedo_texture, id + " original colours")
		equal(base.get_shader_parameter(&"orm_tex"), source.roughness_texture, id + " original surface")
		var peer := DragonModel.new(id, DragonState.Age.BABY)
		equal((peer.find_child("Body", true, false) as MeshInstance3D).material_override, base, id + " shares the base paint across ages")
		peer.free()
		scene.free()
		check(skin != base and skin == changed._look, id + " private eye colour")
		equal(skin.shader, GeneLook.HAND_PAINTED, id + " same lighting with genes")
		check(skin.get_shader_parameter("eye") == Color(Catalog.p1().phenotypes[id]["eye"] as String), id + " iris")
		for param: String in ["albedo_tex", "orm_tex", "vertex_paint"]:
			equal(skin.get_shader_parameter(param), base.get_shader_parameter(param), id + " keeps " + param)
		var state := DragonState.new()
		state.rarity = "Epic"
		RarityGlow.dress(changed, state)
		equal((changed.find_child("Body", true, false) as MeshInstance3D).material_override, skin, id + " rim keeps animated genes")
		equal(skin.get_shader_parameter("rarity_rim"), RarityGlow.RIM, id + " rarity")
		plain.free()
		changed.free()


func test_wood_paint_and_head_fit_each_age() -> void:
	for age: int in 3:
		var model := DragonModel.new("DRG_001", age as DragonState.Age)
		var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
		var body: MeshInstance3D = skeleton.get_node("Body")
		var paint := body.material_override as ShaderMaterial
		check(is_zero_approx(body.mesh.get_aabb().position.y), "Rest pose should touch the ground")
		var head: int = skeleton.find_bone("head")
		check(head >= 0 and skeleton.get_bone_pose_scale(head).is_equal_approx(Vector3.ONE * DragonModel.AGE_HEAD[age]), "Head scale at age %d" % age)
		var mouth: Marker3D = skeleton.get_node("sk_mouth/sk_mouth")
		var tip := skeleton.get_bone_global_pose(head) * mouth.position
		var scale_z := (skeleton.get_parent() as Node3D).scale.z
		check(model.reach >= tip.z * scale_z, "Room for the scaled snout at age %d" % age)
		if age == DragonState.Age.ADULT:
			check(is_equal_approx(model.reach, body.mesh.get_aabb().end.z * scale_z), "Keep adult reach")
		check(paint != null and paint.shader == preload("res://assets/shaders/dragon_hand_painted.gdshader"), "Missing hand-painted shader")
		if paint != null:
			var texture := paint.get_shader_parameter(&"albedo_tex") as Texture2D
			check(texture != null and texture.get_size() == Vector2(1024, 1024), "Wood albedo atlas")
		model.free()


## Ba mức chi tiết dùng chung mảng đỉnh. Chỉ đo những đỉnh mà từng mức thật sự vẽ.
func test_wood_each_paw_touches_ground_at_every_lod() -> void:
	var model := DragonModel.new("DRG_001")
	var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
	var body := skeleton.get_node("Body") as MeshInstance3D
	var arrays := body.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var levels := _wood_levels(body.mesh)
	equal(levels.size(), 3, "Wood has three levels of detail")
	for level: int in levels.size():
		var indices := levels[level]
		var soles := {"leg_fl_foot": {}, "leg_fr_foot": {}, "leg_hl_foot": {}, "leg_hr_foot": {}}
		var lowest := INF
		for i: int in indices:
			lowest = minf(lowest, vertices[i].y)
			if absf(vertices[i].y) > 0.001:
				continue
			for slot: int in range(4 * i, 4 * i + 4):
				if weights[slot] > 0.99:
					var joint := skeleton.get_bone_name(body.skin.get_bind_bone(bones[slot]))
					if soles.has(joint):
						soles[joint][vertices[i]] = true
		check(lowest >= -0.001, "LOD%d below the ground: %.5f" % [level, lowest])
		for foot: String in soles:
			var points: int = soles[foot].size()
			check(points >= 3, "LOD%d %s has %d sole points" % [level, foot, points])
	model.free()


## Các tam giác lớn có thể bắc qua phần trống giữa hai đảo UV dù ba đỉnh đều có màu.
func test_wood_simplified_faces_stay_on_the_painted_atlas() -> void:
	var image := Image.new()
	var error := image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://assets/models/raw/DRG_001_Wood_Albedo.png"))
	equal(error, OK, "wood albedo")
	if error != OK:
		return
	var model := DragonModel.new("DRG_001")
	var body := model.find_child("Body", true, false) as MeshInstance3D
	var uv: PackedVector2Array = body.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV]
	var levels := _wood_levels(body.mesh)
	var size := Vector2(image.get_size())
	for level: int in levels.size():
		var indices := levels[level]
		var gaps := 0
		for start: int in range(0, indices.size(), 3):
			var a := uv[indices[start]]
			var b := uv[indices[start + 1]]
			var c := uv[indices[start + 2]]
			for u: int in 5:
				for v: int in 5 - u:
					var at := ((4 - u - v) * a + u * b + v * c) * 0.25
					if image.get_pixelv(Vector2i(at * size)) == Color.BLACK:
						gaps += 1
		equal(gaps, 0, "unpainted UV samples at LOD%d" % level)
	model.free()


static func _wood_levels(mesh: Mesh) -> Array[PackedInt32Array]:
	var surface := RenderingServer.mesh_get_surface(mesh.get_rid(), 0)
	var levels: Array[PackedInt32Array] = [mesh.surface_get_arrays(0)[Mesh.ARRAY_INDEX]]
	var stride := 2 if int(surface.vertex_count) <= 65536 else 4
	for lod: Dictionary in surface.lods:
		var bytes: PackedByteArray = lod.index_data
		var indices := PackedInt32Array()
		for offset: int in range(0, bytes.size(), stride):
			indices.append(bytes.decode_u16(offset) if stride == 2 else bytes.decode_u32(offset))
		levels.append(indices)
	return levels


## Dáng nghỉ của lưới đúng ở y=0 chưa chắc các khung đang diễn cũng đúng.
func test_wood_paws_touch_ground_during_stance_and_stride() -> void:
	for age: int in 3:
		var model := DragonModel.new("DRG_001", age as DragonState.Age)
		Session.add_child(model)
		var player := model._player
		var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
		var paws: Array[int] = []
		for side: String in ["fl", "fr", "hl", "hr"]:
			paws.append(skeleton.find_bone("leg_" + side + "_foot"))
		for clip: String in ["idle", "idle_restless", "idle_lazy", "walk", "walk_young", "walk_tired", "eat", "work", "attack", "happy", "sleep", "sleep_left", "sleep_right", "defeat", "shy_turn", "play_pounce", "play_dodge"]:
			player.play(clip, 0)
			var low := INF
			var high := -INF
			var lifted := 0
			for frame: int in roundi(player.current_animation_length * 30) + 1:
				player.seek(frame / 30.0, true)
				var contact := INF
				for i: int in paws.size():
					var bone := paws[i]
					var pose := skeleton.get_bone_global_pose(bone)
					var rest := skeleton.get_bone_global_rest(bone)
					# Gót và đầu ngón trên mặt đế, không chỉ gốc xương ở mắt cá.
					var heel := pose * Vector3(0, -rest.origin.y, -0.06)
					var toe := pose * Vector3(0, -rest.origin.y, 0.18)
					if minf(heel.y, toe.y) > 0.025:
						lifted |= 1 << i
					contact = minf(contact, minf(heel.y, toe.y))
				low = minf(low, contact)
				high = maxf(high, contact)
			var label := "%s age %d" % [clip, age]
			# Khóa clip được rút gọn nên sai vài milimét.
			check(low >= -0.01, "%s sinks %.4f" % [label, low])
			if clip.begins_with("walk") or clip.begins_with("idle"):
				check(high <= 0.015, "%s floats %.4f" % [label, high])
				equal(lifted, 15 if clip.begins_with("walk") else 0, label + " paws taking a step")
			if clip == "happy":
				check(high > 0.1, "keep the jump")
		model.free()


## Lúc hạ thân, kiểm tra cả bụng và đuôi bằng trọng số thật của lưới.
func test_wood_belly_and_paws_clear_the_floor() -> void:
	var model := DragonModel.new("DRG_001")
	Session.add_child(model)
	var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
	var body := skeleton.get_node("Body") as MeshInstance3D
	var arrays := body.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var samples := {"idle_lazy": 0.0, "walk": 17.0 / 30.0, "walk_tired": 0.6, "sleep": 0.0, "sleep_left": 1.0, "sleep_right": 1.0, "defeat": 1.2, "beg_food": 35.0 / 30.0, "stretch": 7.0 / 30.0}
	for clip: String in samples:
		model._player.play(clip, 0)
		model._player.seek(samples[clip], true)
		var transforms: Array[Transform3D] = []
		for bind: int in body.skin.get_bind_count():
			transforms.append(skeleton.get_bone_global_pose(body.skin.get_bind_bone(bind)) * body.skin.get_bind_pose(bind))
		var lowest := INF
		for i: int in vertices.size():
			var y := 0.0
			for j: int in range(i * 4, i * 4 + 4):
				y += (transforms[bones[j]] * vertices[i]).y * weights[j]
			lowest = minf(lowest, y)
		# Bụng mềm lún chừng 7 cm khi nằm (SOFT trong dragon_feet.gd).
		var soft := 0.08 if clip.begins_with("sleep") or clip in ["idle_lazy", "defeat"] else 0.012
		check(lowest >= -soft and lowest < 0.02, "%s lowest vertex %.4f" % [clip, lowest])
	model.free()


## Góc đùi và độ cao bàn chân được trộn riêng. Đo cả giữa lúc nằm xuống và đứng dậy.
func test_wood_blends_keep_the_soles_near_the_floor() -> void:
	var model := DragonModel.new("DRG_001")
	Session.add_child(model)
	var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
	var player := model._player
	for pose: String in ["sleep", "sleep_left", "sleep_right", "idle_lazy"]:
		for waking: bool in [false, true]:
			player.play(pose if waking else "idle", 0)
			player.seek(0.8, true)
			player.play("idle" if waking else pose)
			var low := INF
			for frame: int in 30:
				player.advance(1.0 / 60.0)
				for side: String in ["fl", "fr", "hl", "hr"]:
					var bone := skeleton.find_bone("leg_" + side + "_foot")
					var ankle := skeleton.get_bone_global_rest(bone).origin.y
					var foot := skeleton.get_bone_global_pose(bone)
					low = minf(low, (foot * Vector3(0, -ankle, -0.06)).y)
					low = minf(low, (foot * Vector3(0, -ankle, 0.18)).y)
			check(low >= -0.08, "%s waking=%s foot dips %.4f" % [pose, waking, low])
	model.free()


func test_wood_contacts_leave_siblings_and_artist_clips_alone() -> void:
	var wood := DragonModel.new("DRG_001")
	var baby := DragonModel.new("DRG_001", DragonState.Age.BABY)
	var other := DragonModel.new("DRG_002")
	var shared := load(DragonModel.FOLDER + "clips_forest.res") as AnimationLibrary
	check(wood._player.get_animation(&"walk") == baby._player.get_animation(&"walk"), "reuse the fitted walk")
	check(other._player.get_animation(&"walk") != wood._player.get_animation(&"walk"), "each species has its own footing")
	check(other._player.get_animation(&"dangle") == shared.get_animation(&"dangle"), "clips off the ground stay shared")
	var path := ^"Skeleton:leg_fl_foot"
	check(wood._player.get_animation(&"walk").find_track(path, Animation.TYPE_POSITION_3D) < 0, "feet turn at the joint, never slide off the leg")
	var artist := AnimationLibrary.new()
	artist.add_animation(&"idle", shared.get_animation(&"idle"))
	var original: Animation = shared.get_animation(&"defeat").duplicate()
	original.set_meta("from_glb", "DRG_001")
	artist.add_animation(&"defeat", original)
	var scene := (load(DragonModel.FOLDER + "DRG_001.scn") as PackedScene).instantiate()
	var baked: AnimationLibrary = preload("res://tools/models/dragon_feet.gd").new().bake(scene, 0, artist)
	check(baked.has_animation(&"idle") and not baked.has_animation(&"defeat"), "artist clips are not refitted")
	scene.free()
	wood.free()
	baby.free()
	other.free()


func test_portraits_keep_ears_whiskers_and_crown() -> void:
	var host := Portraits.new()
	Session.add_child(host)
	var frame := Rect2(Vector2.ZERO, host._shot.size).grow(-4.0)
	for i: int in range(1, 31):
		var id := "DRG_%03d" % i
		for age: int in 3:
			for long_horns: bool in [false, true]:
				var genes: Dictionary[String, String] = {}
				if long_horns:
					genes["horn"] = "variant"
				var model := DragonModel.new(id, age as DragonState.Age, "", genes)
				model.still = true
				host._shot.add_child(model)
				host._frame(model)
				var bounds := _projected_bounds(model, host._camera, true)
				check(bounds.has_area() and frame.encloses(bounds), "%s cropped at age %d, long horns %s: %s" % [id, age, long_horns, bounds])
				model.free()
	host.free()


func _profile_click(stage: DragonStage, point: Vector2, pressed: bool, canceled: bool = false) -> void:
	var button := InputEventMouseButton.new()
	button.button_index = MOUSE_BUTTON_LEFT
	button.position = point
	button.pressed = pressed
	button.canceled = canceled
	stage._gui_input(button)


func test_profile_updates_rarity_and_name_when_browsing_similar_dragons() -> void:
	var previous := Session.state
	var state := IslandState.new()
	Session.state = state
	for rarity: String in ["Common", "Epic"]:
		var dragon := DragonState.new()
		dragon.id = rarity
		dragon.nickname = "Leaf " + rarity
		dragon.species_id = "DRG_001"
		dragon.element = "wood"
		dragon.rarity = rarity
		state.dragons.append(dragon)
	var profile := DragonScreen.new()
	var last: int = 0
	for index: int in [0, 1, 1, 0]:
		var dragon := state.dragons[index]
		var side := VBoxContainer.new()
		profile.draw_portrait(side, dragon)
		var stage := profile._stage
		var frame := stage.get_theme_stylebox("panel") as StyleBoxFlat
		var border: Color = Palette.WOOD if index == 0 else Palette.RARITY["Epic"]
		equal(frame.border_color, border, dragon.rarity + " frame")
		equal(stage.accessibility_name, dragon.nickname, "current name")
		var body := stage._model.find_child("Body", true, false) as MeshInstance3D
		var paint := body.material_override as ShaderMaterial
		equal(paint.get_shader_parameter("rarity_rim") == RarityGlow.RIM, index == 1, dragon.rarity + " glow")
		if index == 1:
			if last != 0:
				equal(stage.get_instance_id(), last, "rename keeps the model")
				check(is_equal_approx(stage._model.rotation_degrees.y, 44.0), "rename keeps the angle")
			last = stage.get_instance_id()
			stage._model.rotation_degrees.y = 44.0
			dragon.nickname = "Mint"
		stage.get_parent().remove_child(stage)
		side.free()
	profile.free()
	Session.state = previous


func test_profile_only_reacts_to_a_tap_inside_the_stage() -> void:
	var previous := Settings.reduced_motion
	Settings.reduced_motion = false
	var paused := AudioManager._paused
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	var dragon := DragonState.new()
	dragon.species_id = "DRG_001"
	var stage := DragonStage.new(dragon, "")
	Settings.add_child(stage)
	stage.size = Vector2(332, 300)
	var sky := stage.get_child(0) as Vista
	check(sky != null and sky.mouse_filter == Control.MOUSE_FILTER_IGNORE, "the sky lets taps through")
	check(stage.get_child(-1) is DragonDiorama, "the dragon is drawn in front of the sky")
	var model := stage._model
	var player := model._player
	for trial: String in ["vertical", "turn", "cancel", "outside", "far", "pause", "tab", "tap", "hungry"]:
		var point := Vector2(160, 3) if trial == "outside" else stage.size / 2
		player.play(model.rest, 0.0)
		stage.hungry = trial in ["vertical", "hungry"]
		var angle := model.rotation_degrees.y
		_profile_click(stage, point, true)
		var end := point
		match trial:
			"vertical", "turn":
				var drag := InputEventMouseMotion.new()
				drag.button_mask = MOUSE_BUTTON_MASK_LEFT
				drag.relative = Vector2(0, 85) if trial == "vertical" else Vector2(68, 0)
				drag.position = point + drag.relative
				stage._gui_input(drag)
				if trial == "turn":
					end = drag.position
			"outside": end.y = -1
			"far": end.x += 45
			"pause": stage.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
			"tab":
				Settings.remove_child(stage)
				Settings.add_child(stage)
			"tap": end += Vector2(2, 3)
		_profile_click(stage, end, false, trial == "cancel")
		var expected: StringName = &"happy" if trial == "tap" else &"beg_food" if trial == "hungry" else model.rest
		equal(player.current_animation, expected, trial)
		var turn := 68.0 * DragonStage.TURN if trial == "turn" else 0.0
		check(is_equal_approx(model.rotation_degrees.y, angle + turn), trial + " rotation")
	stage.free()
	if not paused:
		AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	Settings.reduced_motion = previous


func test_profile_renders_at_screen_density_without_changing_the_framing() -> void:
	var host := SubViewport.new()
	host.size_2d_override = Vector2i(1280, 720)
	host.size_2d_override_stretch = true
	host.size = Vector2i(1280, 720)
	Settings.add_child(host)
	var dragon := DragonState.new()
	dragon.species_id = "DRG_006"
	dragon.age = DragonState.Age.ADULT
	var scene := DragonDiorama.new(dragon, "")
	scene.fit_rotation()
	host.add_child(scene)
	scene.size = Vector2(324, 288)
	var camera := scene._camera.position
	equal(scene._view.size, Vector2i(324, 288), "720p profile")
	host.size = Vector2i(1920, 1080)
	equal(scene._view.size, Vector2i(486, 432), "1080p profile")
	equal(scene.size, Vector2(324, 288), "same UI size")
	check(scene._camera.position.is_equal_approx(camera), "same framing for the wing tips")
	scene.size = Vector2(414, 288)
	equal(scene._view.size, Vector2i(621, 432), "wider profile")
	# Đổi tab trong hồ sơ tạm gỡ khung rồng khỏi cây rồi gắn lại.
	host.remove_child(scene)
	host.size = Vector2i(1280, 720)
	host.add_child(scene)
	equal(scene._view.size, Vector2i(414, 288), "reattached at 720p")
	host.free()


func test_tapping_the_hatching_egg_skips_past_the_hidden_card() -> void:
	var previous := Settings.reduced_motion
	var paused := AudioManager._paused
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	Settings.reduced_motion = false
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	Settings.add_child(host)
	var receipt := CommandReceipt.new()
	receipt.new_dragon = DragonState.new()
	receipt.new_dragon.species_id = "DRG_001"
	receipt.new_dragon.element = "wood"
	receipt.codex_first = true
	var reveal := HatchReveal.new(receipt)
	host.add_child(reveal)
	# Xếp hai cột ngay trong lượt kiểm, khi thẻ bên phải còn trong suốt.
	reveal._info.get_parent().notification(Container.NOTIFICATION_SORT_CHILDREN)
	reveal._info.notification(Container.NOTIFICATION_SORT_CHILDREN)
	var point := reveal._egg.get_global_rect().get_center() + Vector2(85, 0)
	check(reveal._details.get_global_rect().has_point(point), "card overlaps the right side of the egg")
	for down: bool in [true, false]:
		var tap := InputEventMouseButton.new()
		tap.position = point
		tap.button_index = MOUSE_BUTTON_LEFT
		tap.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
		tap.pressed = down
		host.push_input(tap, true)
	check(reveal._greeted and not reveal._tween.is_running(), "tap reaches the egg")
	check(reveal._portrait.material == null and not reveal._skip.visible, "show the baby in colour")
	check(reveal._details.get_mouse_filter_with_override() != Control.MOUSE_FILTER_IGNORE, "restore card scrolling")
	for button: Button in reveal._actions.get_children():
		check(button.can_process() and button.get_mouse_filter_with_override() != Control.MOUSE_FILTER_IGNORE, "restore both actions")
	host.free()
	Settings.reduced_motion = previous
	if not paused:
		AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)


func test_evolution_cocoon_fits_the_stage_before_the_flash() -> void:
	var previous := Settings.reduced_motion
	Settings.reduced_motion = false
	var seen: PackedStringArray = []
	for node: Catalog.Evolution in Catalog.p1().evolutions:
		var id := node.species_id
		if node.tier != 1 or seen.has(id):
			continue
		seen.append(id)
		var before := DragonState.new()
		before.species_id = id
		before.age = DragonState.Age.ADULT
		before.element = Catalog.p1().species(id).element
		var after := DragonState.new()
		after.species_id = id
		after.age = before.age
		after.element = before.element
		after.form = node.id
		var reveal := EvolveReveal.new()
		reveal.args = {"before": before, "after": after}
		Session.add_child(reveal)
		var scene := reveal._scene
		var cocoon := reveal._cocoon
		var frame := Rect2(Vector2.ZERO, scene._view.size)
		var center := scene._camera.unproject_position(cocoon.global_position)
		var bounds := Rect2(center, Vector2.ZERO)
		for point: Vector3 in cocoon.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			bounds = bounds.expand(scene._camera.unproject_position(cocoon.global_transform * point))
		check(frame.grow(-4.0).encloses(bounds), "%s cropped cocoon %s" % [id, bounds])
		check(center.distance_to(frame.get_center()) < 1.0, "%s cocoon not centered" % id)
		reveal.free()
	check(seen.has("DRG_001"), "missing forest evolution")
	Settings.reduced_motion = previous


func test_hatch_reveal_keeps_the_serpent_tail_in_frame_during_the_greeting() -> void:
	var previous := Settings.reduced_motion
	Settings.reduced_motion = false
	for id: String in ["DRG_016", "DRG_017", "DRG_018", "DRG_019", "DRG_020"]:
		for long_tail: bool in [false, true]:
			var dragon := DragonState.new()
			dragon.species_id = id
			dragon.age = DragonState.Age.BABY
			dragon.element = Catalog.p1().species(id).element
			if long_tail:
				dragon.known_genes["tail"] = "variant"
			var receipt := CommandReceipt.new()
			receipt.new_dragon = dragon
			var reveal := HatchReveal.new(receipt)
			Session.add_child(reveal)
			var scene := reveal._portrait
			var frame := Rect2(Vector2.ZERO, scene._view.size).grow(-2.0)
			var player := scene.model._player
			player.play(&"happy", 0.0)
			# Đuôi vươn xa nhất giữa hai khung khóa của clip 30 fps.
			for at: float in [0.0, 43.0 / 60.0, 1.1]:
				player.seek(at, true)
				var bounds := _projected_bounds(scene.model, scene._camera, false)
				check(frame.encloses(bounds), "%s long tail %s at %.3f: %s" % [id, long_tail, at, bounds])
			reveal.free()
	Settings.reduced_motion = previous


func test_profile_keeps_the_lure_and_long_tail_in_frame_at_the_peak_of_happy() -> void:
	var previous := Settings.reduced_motion
	Settings.reduced_motion = false
	for id: String in ["DRG_018", "DRG_030"]:
		for age: int in 3:
			for long_horns: bool in [false, true]:
				var dragon := DragonState.new()
				dragon.species_id = id
				dragon.age = age as DragonState.Age
				if id == "DRG_018":
					dragon.known_genes["tail"] = "variant"
				if long_horns:
					dragon.known_genes["horn"] = "variant"
				var stage := DragonStage.new(dragon, "")
				Settings.add_child(stage)
				var scene := stage.get_child(-1) as DragonDiorama
				scene.model.rotation_degrees.y = 171.0 if id == "DRG_018" else 165.0
				scene.model.play(&"happy")
				# Đỉnh cú nhảy nằm giữa hai khung khóa. Chạy qua cả đoạn pha từ idle.
				for tick: int in 47:
					scene.model._player.advance(1.0 / 120.0)
				for width: int in [324, 402, 414]:
					scene.size = Vector2(width, 288)
					var frame := Rect2(Vector2.ZERO, scene._view.size).grow(-2.0)
					var bounds := _projected_bounds(scene.model, scene._camera, false)
					check(frame.encloses(bounds), "%s age %d horns %s width %d: %s" % [id, age, long_horns, width, bounds])
				stage.free()
	Settings.reduced_motion = previous


func test_adult_crest_and_tail_stay_in_frame_on_the_second_jump() -> void:
	for variant: bool in [false, true]:
		for id: String in ["DRG_021", "DRG_030"]:
			var dragon := DragonState.new()
			dragon.species_id = id
			dragon.age = DragonState.Age.ADULT
			var crest := id == "DRG_021"
			if variant:
				dragon.known_genes["horn" if crest else "tail"] = "variant"
			var stage := DragonStage.new(dragon, "")
			Settings.add_child(stage)
			var scene := stage.get_child(-1) as DragonDiorama
			scene.size = Vector2(414 if crest else 324, 288)
			scene.model.rotation_degrees.y = 120.0 if crest else 15.0
			var player := scene.model._player
			player.play(&"happy", 0.0)
			var peak := 0.86 if crest else 1.0
			for at: float in [peak - 0.06, peak, peak + 0.06]:
				player.seek(at, true)
				var frame := Rect2(Vector2.ZERO, scene._view.size).grow(-2.0)
				check(frame.encloses(_projected_bounds(scene.model, scene._camera, false)), "%s at %.2f, variant %s" % [id, at, variant])
			stage.free()


func test_turning_on_the_profile_stage_keeps_wings_and_tail() -> void:
	var previous := Settings.reduced_motion
	Settings.reduced_motion = true
	for id: String in DragonModel.PILOTS:
		for age: int in 3:
			var dragon := DragonState.new()
			dragon.species_id = id
			dragon.age = age as DragonState.Age
			var stage := DragonStage.new(dragon, "")
			Settings.add_child(stage)
			var scene := stage.get_child(-1) as DragonDiorama
			var view := scene.get_child(0) as SubViewport
			var camera := view.get_camera_3d()
			scene.size = Vector2(560, 288)
			var wide := camera.position
			scene.size = Vector2(324, 288)
			var density := stage.get_viewport().get_stretch_transform().get_scale().max(Vector2.ONE)
			equal(view.size, Vector2i((Vector2(324, 288) * density).round()), "Profile viewport")
			var frame := Rect2(Vector2.ZERO, view.size).grow(-2.0)
			var fixed := camera.position
			for angle: int in [28, 90, 120, 150, 180, 270, 300]:
				scene.model.rotation_degrees.y = angle
				var bounds := _projected_bounds(scene.model, camera, false)
				check(bounds.has_area() and frame.encloses(bounds), "%s age %d yaw %d: %s outside %s" % [id, age, angle, bounds, frame])
			if age == DragonState.Age.ADULT:
				var player := scene.model._player
				player.play(&"happy", 0.0)
				for at: float in [0.38, 0.64, 0.86, 1.08]:
					player.seek(at, true)
					for yaw: int in [28, 120, 270]:
						scene.model.rotation_degrees.y = yaw
						var happy := _projected_bounds(scene.model, camera, false)
						check(frame.encloses(happy), "%s happy at %.2f, yaw %d: %s" % [id, at, yaw, happy])
			equal(camera.position, fixed, "No zoom while dragging")
			scene.size = Vector2(560, 288)
			check(camera.position.is_equal_approx(wide), id + " restores original framing")
			stage.free()
	Settings.reduced_motion = previous


## Đo trên headless bằng tư thế thật của toàn thân hoặc riêng đầu, tai, râu và mi mắt.
static func _projected_bounds(model: DragonModel, camera: Camera3D, face_only: bool) -> Rect2:
	var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
	var body: MeshInstance3D = skeleton.get_node("Body")
	var arrays := body.mesh.surface_get_arrays(0)
	var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
	var transforms: Array[Transform3D] = []
	var face: Array[bool] = []
	for bind: int in body.skin.get_bind_count():
		var bone := body.skin.get_bind_bone(bind)
		transforms.append(skeleton.get_bone_global_pose(bone) * body.skin.get_bind_pose(bind))
		face.append(skeleton.get_bone_name(bone) in ["head", "horns", "eyes", "lids"])
	var base := skeleton.get_bone_global_rest(skeleton.find_bone("horns")).origin.y
	var painted := body.has_meta("hand_painted")
	var bounds := Rect2(camera.get_viewport().get_visible_rect().get_center(), Vector2.ZERO)
	for i: int in vertices.size():
		# Giữ phép đo toàn bộ tán lá ở cả ba LOD của Mộc.
		var include := not face_only or (painted and vertices[i].y >= base)
		var point := Vector3.ZERO
		for j: int in range(i * 4, i * 4 + 4):
			if weights[j] > 0:
				include = include or face[bones[j]]
				point += (transforms[bones[j]] * vertices[i]) * weights[j]
		if include:
			bounds = bounds.expand(camera.unproject_position(body.global_transform * point))
	return bounds


func test_preview_drops_only_unused_vertices() -> void:
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = PackedVector3Array([Vector3.UP, Vector3.ZERO, Vector3.LEFT, Vector3.RIGHT, Vector3.DOWN])
	arrays[Mesh.ARRAY_INDEX] = PackedInt32Array([3, 0, 2, 2, 0, 3])
	arrays[Mesh.ARRAY_TEX_UV] = PackedVector2Array([Vector2.UP, Vector2.ZERO, Vector2.LEFT, Vector2.RIGHT, Vector2.DOWN])
	var bones := PackedInt32Array()
	var weights := PackedFloat32Array()
	for i: int in 5:
		bones.append_array([i, i + 1, i + 2, i + 3])
		weights.append_array([i * 0.25, 1.0 - i * 0.25, 0.0, 0.0])
	arrays[Mesh.ARRAY_BONES] = bones
	arrays[Mesh.ARRAY_WEIGHTS] = weights
	preload("res://tools/preview_dragon.gd")._compact_lod0(arrays)
	equal(arrays[Mesh.ARRAY_INDEX], PackedInt32Array([2, 0, 1, 1, 0, 2]), "same triangles and winding")
	equal(arrays[Mesh.ARRAY_VERTEX], PackedVector3Array([Vector3.UP, Vector3.LEFT, Vector3.RIGHT]))
	equal(arrays[Mesh.ARRAY_TEX_UV], PackedVector2Array([Vector2.UP, Vector2.LEFT, Vector2.RIGHT]))
	equal(arrays[Mesh.ARRAY_BONES], PackedInt32Array([0, 1, 2, 3, 2, 3, 4, 5, 3, 4, 5, 6]))
	equal(arrays[Mesh.ARRAY_WEIGHTS], PackedFloat32Array([0, 1, 0, 0, 0.5, 0.5, 0, 0, 0.75, 0.25, 0, 0]))


func test_dragon_reimport_keeps_ids_only_for_the_same_nodes() -> void:
	var original := _packed_dragon("Body", 1.0)
	var updated := _packed_dragon("Body", 2.0)
	var changed := _packed_dragon("Wing", 3.0)
	var changed_ids: PackedInt32Array = changed._bundled.node_ids
	DragonImport._keep_node_ids(updated, original)
	DragonImport._keep_node_ids(changed, original)
	equal(updated._bundled.node_ids, original._bundled.node_ids, "reimport keeps node IDs")
	equal(changed._bundled.node_ids, changed_ids, "renamed nodes keep their own IDs")
	var instance := updated.instantiate()
	equal((instance.get_node("Body") as Node3D).position.y, 2.0, "updated model is saved")
	instance.free()


static func _packed_dragon(part: String, height: float) -> PackedScene:
	var root := Node3D.new()
	root.name = "Dragon"
	var child := Node3D.new()
	child.name = part
	root.add_child(child)
	child.owner = root
	child.position.y = height
	var packed := PackedScene.new()
	packed.pack(root)
	root.free()
	return packed


func test_dragon_import_repairs_vram_settings_once() -> void:
	var settings := ConfigFile.new()
	settings.set_value("params", "compress/mode", 2)
	settings.set_value("params", "compress/high_quality", false)
	settings.set_value("params", "compress/high_quality_mode", 0)
	settings.set_value("params", "mipmaps/generate", false)
	settings.set_value("remap", "uid", "keep")
	check(DragonImport._set_compression(settings), "VRAM alone does not guarantee ASTC 6x6")
	equal(settings.get_value("params", "compress/mode"), 2, "VRAM")
	equal(settings.get_value("params", "compress/high_quality"), true, "ASTC")
	equal(settings.get_value("params", "compress/high_quality_mode"), 2, "6x6")
	equal(settings.get_value("params", "mipmaps/generate"), true, "mipmaps")
	equal(settings.get_value("params", "detect_3d/compress_to", -1), 0, "no automatic override")
	equal(settings.get_value("remap", "uid"), "keep", "retain texture identity")
	check(not DragonImport._set_compression(settings), "avoid reimport loop")


func test_dragon_import_compresses_emission_once() -> void:
	var scene: Node = (load(DragonModel.FOLDER + "DRG_001.scn") as PackedScene).instantiate()
	var body: MeshInstance3D = scene.get_node("Skeleton/Body")
	var skin: StandardMaterial3D = body.material_override
	var paint: ShaderMaterial = body.get_meta("hand_painted").duplicate()
	body.set_meta("hand_painted", paint)
	var mask := GradientTexture2D.new()
	paint.set_shader_parameter(&"emission_tex", mask)
	var pictures := DragonImport._pictures(scene)
	check(pictures.has(skin.albedo_texture) and pictures.has(skin.roughness_texture), "albedo and ORM")
	check(pictures.has(mask), "emission mask")
	paint.set_shader_parameter(&"emission_tex", skin.albedo_texture)
	equal(DragonImport._pictures(scene).size(), 2, "shared texture only once")
	scene.free()


func test_wood_sockets_and_attack() -> void:
	var model := DragonModel.new("DRG_001")
	var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
	var positions: Dictionary[String, Vector3] = {}
	for socket: String in ["sk_mouth", "sk_head_top", "sk_chest", "sk_hit", "sk_tail_tip", "sk_ground"]:
		var holder := skeleton.get_node_or_null(socket) as BoneAttachment3D
		check(holder != null and holder.get_node_or_null(socket) is Marker3D, socket + " missing")
		if holder == null or not holder.has_node(socket):
			model.free()
			return
		var rest: Transform3D = skeleton.get_bone_global_rest(skeleton.find_bone(holder.bone_name))
		positions[socket] = rest * (holder.get_node(socket) as Marker3D).position
	check(positions["sk_ground"].is_zero_approx(), "Ground at origin")
	check(positions["sk_mouth"].z > positions["sk_chest"].z and positions["sk_chest"].z > positions["sk_hit"].z, "Face towards +Z")
	check(positions["sk_head_top"].y > positions["sk_mouth"].y and positions["sk_tail_tip"].z < 0, "Head and tail")
	var player: AnimationPlayer = model.find_child("Clips", true, false)
	var attack: Animation = player.get_animation(&"attack")
	var track: int = attack.find_track(^"Skeleton:pelvis", Animation.TYPE_POSITION_3D)
	check(track >= 0, "Attack needs a pelvis track")
	if track >= 0:
		var strike: float = attack.position_track_interpolate(track, 0.5).z
		check(strike > attack.position_track_interpolate(track, 0.38).z + 0.2, "Strike at 0.5 s")
		check(attack.track_find_key(track, 0.5, Animation.FIND_MODE_EXACT) >= 0, "Contact on frame 15 at 30 fps")
		for key: int in attack.track_get_key_count(track):
			var pos: Vector3 = attack.track_get_key_value(track, key)
			check(pos.z <= strike + 0.0001, "Peak reach already at contact")
	for clip: StringName in [&"idle", &"walk"]:
		equal(player.get_animation(clip).loop_mode, Animation.LOOP_LINEAR, clip)
	for clip: StringName in [&"eat", &"happy", &"attack", &"hit", &"defeat"]:
		equal(player.get_animation(clip).loop_mode, Animation.LOOP_NONE, clip)
	model.free()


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


func test_android_keeps_dragon_textures_and_font_licenses_without_source_glb() -> void:
	var config := ConfigFile.new()
	var err := config.load("res://export_presets.cfg")
	equal(err, OK, "Cannot read export presets")
	if err != OK:
		return
	var formats: PackedStringArray = []
	for section: String in config.get_sections():
		if config.get_value(section, "platform", "") != "Android":
			continue
		var output: String = config.get_value(section, "export_path", "")
		formats.append(output.get_extension())
		var include: String = config.get_value(section, "include_filter", "")
		var exclude: String = config.get_value(section, "exclude_filter", "")
		for path: String in ["assets/fonts/OFL-Baloo2.txt", "assets/fonts/OFL-Nunito.txt"]:
			check(_matches_filter(path, include) and not _matches_filter(path, exclude), output + " needs " + path)
		check(_matches_filter("assets/models/raw/DRG_001.glb", exclude), output + " should skip source GLB")
		for path: String in ["assets/models/dragons/DRG_001.scn", "assets/models/raw/DRG_001_Wood_Albedo.png", "assets/models/raw/DRG_001_Wood_ORM.png"]:
			check(not _matches_filter(path, exclude), output + " needs " + path)
	check(formats.has("apk") and formats.has("aab"), "Expected both APK and AAB")


static func _matches_filter(path: String, filters: String) -> bool:
	for pattern: String in filters.split(",", false):
		if path.matchn(pattern.strip_edges()):
			return true
	return false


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
	# Rồng Mộc có sẵn shader vẽ tay kể cả khi chưa gắn viền. Thử cả da thường.
	for id: String in ["DRG_001", "DRG_006"]:
		var plain := DragonModel.new(id)
		var original := (plain.find_child("Body", true, false) as MeshInstance3D).material_override
		for rarity: String in ["Rare", "Epic", "Legendary", "Mythic"]:
			var dragon := DragonState.new()
			dragon.species_id = id
			dragon.rarity = rarity
			dragon.element = Catalog.p1().species(id).element
			var model := DragonModel.new(id)
			var body := model.find_child("Body", true, false) as MeshInstance3D
			var before := body.material_override
			RarityGlow.dress(model, dragon)
			equal(model.height, plain.height, "the light never changes the size")
			if rarity == "Rare":
				equal(body.material_override, before, "no extra rim on Rare")
			else:
				var skin := body.material_override as ShaderMaterial
				check(skin != null and skin != original, id + " keeps the other dragon's skin intact")
				if skin != null:
					var uniforms := skin.shader.get_shader_uniform_list()
					for key: StringName in [&"rarity_light", &"rarity_rim"]:
						check(uniforms.any(func(u: Dictionary) -> bool: return u.name == key), id + " shader reads " + str(key))
					equal(skin.get_shader_parameter("rarity_light"), RarityGlow.LIGHT[rarity], rarity)
					equal(skin.get_shader_parameter("rarity_rim"), RarityGlow.RIM, rarity)
					if before is ShaderMaterial:
						equal(skin.get_shader_parameter("albedo_tex"), before.get_shader_parameter("albedo_tex"), "keep painted texture")
			model.free()
		plain.free()


func test_wood_roughness_and_occlusion() -> void:
	var image := Image.new()
	var error := image.load_png_from_buffer(FileAccess.get_file_as_bytes("res://assets/models/raw/DRG_001_Wood_ORM.png"))
	equal(error, OK, "wood ORM")
	if error != OK:
		return
	equal(image.get_size(), Vector2i(1024, 1024), "ORM atlas size")
	check(image.get_pixel(48, 975).g < 0.2 and image.get_pixel(144, 975).g > 0.9, "Only the open eye is glossy")
	var finishes := {}
	var darkest := 1.0
	var dull := true
	for y: int in range(0, 920, 8):
		for x: int in range(0, 1024, 8):
			var orm := image.get_pixel(x, y)
			dull = dull and orm.g > 0.75 and orm.b < 0.01
			darkest = minf(darkest, orm.r)
			finishes[roundi(orm.g * 20)] = true
	check(dull and finishes.size() >= 4, "Different matte finishes on skin, leaves, claws and bark")
	check(darkest >= 0.59 and darkest < 0.9, "Keep detail inside crevices")
	var model := DragonModel.new("DRG_001")
	var paint: ShaderMaterial = (model.find_child("Body", true, false) as MeshInstance3D).material_override
	var orm_tex := paint.get_shader_parameter("orm_tex") as Texture2D
	check(orm_tex != null and orm_tex.resource_path.ends_with("_ORM.png"), "The painted shader must use the exported ORM")
	model.free()


func test_family_silhouettes_change_with_age() -> void:
	for id: String in ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026"]:
		var previous := {}
		for age: int in 3:
			var model := DragonModel.new(id, age as DragonState.Age)
			var bones: Skeleton3D = model.find_child("Skeleton", true, false)
			var body: MeshInstance3D = bones.get_node("Body")
			var shadow := bones.get_node_or_null("Contact") as MeshInstance3D
			check(shadow != null and shadow.skin == body.skin and shadow.mesh.get_surface_count() == 1, id + " contact")
			var skin := body.material_override as ShaderMaterial
			check(skin != null and skin.shader == preload("res://assets/shaders/dragon_hand_painted.gdshader"), id + " common lighting")
			var parts: Array[String] = ["horns", "tip"]
			if id in ["DRG_006", "DRG_021"]:
				parts.append_array(["wing_l_upper", "wing_r_upper"])
			for part: String in parts:
				var bone := bones.find_bone(part)
				var factor := bones.get_bone_pose_scale(bone).y
				check(factor > float(previous.get(part, 0.0)), "%s %s age %d" % [id, part, age])
				if age == DragonState.Age.BABY:
					check(factor <= 0.65, "%s short %s" % [id, part])
				elif age == DragonState.Age.ADULT:
					check(factor > 1.0, "%s full %s" % [id, part])
				previous[part] = factor
				for clip: StringName in model._player.get_animation_list():
					equal(model._player.get_animation(clip).find_track(NodePath("Skeleton:" + part), Animation.TYPE_SCALE_3D), -1, id + " preserves " + part)
			model.free()


func test_emission_stays_inside_the_rare_material() -> void:
	var sample := GradientTexture1D.new()
	for rarity: String in ["Common", "Uncommon", "Rare", "Epic"]:
		var state := DragonState.new()
		state.rarity = rarity
		state.species_id = "DRG_001"
		var model := DragonModel.new(state.species_id)
		var body: MeshInstance3D = model.find_child("Body", true, false)
		var shared := body.material_override as ShaderMaterial
		var paint := shared.duplicate() as ShaderMaterial
		# Lần duplicate đầu tiên làm GLES3 điền giá trị mặc định vào bản gốc.
		# Headless vẫn trả về null. Đo trước khi thay đổi bản sao ở cả hai chế độ.
		var original: Variant = shared.get_shader_parameter("emission_strength")
		check(original == null or original == 0.0, "Shared material starts matte")
		paint.set_shader_parameter("emission_strength", 0.0)
		paint.set_shader_parameter("emission_tex", sample)
		body.material_override = paint
		RarityGlow.dress(model, state)
		var worn := body.material_override as ShaderMaterial
		var power: float = worn.get_shader_parameter("emission_strength")
		if rarity == "Common":
			check(is_zero_approx(power) and worn == paint, "Common uses no glow even with a mask")
			equal(RarityGlow.extras(rarity, PaceKeeper.HIGH, false).size(), 0, "Common has no permanent effects")
		else:
			check(power > 0 and power < 1 and worn != paint, rarity + " only lights its own mask")
			equal(worn.get_shader_parameter("emission_tex"), sample, rarity + " uses the same mask")
		equal(shared.get_shader_parameter("emission_strength"), original, "Shared material stays matte")
		equal(paint.get_shader_parameter("emission_strength"), 0.0, "Template stays matte")
		model.free()


func test_growth_preserves_horn_and_tail_genes() -> void:
	for age: int in 3:
		var model := DragonModel.new("DRG_001", age as DragonState.Age, "", {"horn":"variant", "tail":"variant"})
		var bones: Skeleton3D = model.find_child("Skeleton", true, false)
		var look: Dictionary = Catalog.p1().phenotypes["DRG_001"]
		var horn := bones.get_bone_pose_scale(bones.find_bone("horns")).y
		var tip := bones.get_bone_pose_scale(bones.find_bone("tip")).y
		check(is_equal_approx(horn, float(look.horn) * DragonModel.AGE_CROWN[age]), "Inherited horns")
		check(is_equal_approx(tip, float(look.tail) * DragonModel.AGE_TIP[age]), "Inherited tail")
		model.free()


func test_farewell_keeps_one_sky_until_the_first_draw() -> void:
	var dragon := DragonState.new()
	dragon.species_id = "DRG_001"
	var first := Farewell.new(dragon)
	Settings.add_child(first)
	var sky: WeakRef = weakref(first._model.get_viewport().get_camera_3d().environment.sky)
	first.free()
	# Back và mở lại ngay trước khi GPU kịp vẽ khung đầu tiên.
	var next := Farewell.new(dragon)
	Settings.add_child(next)
	var current := next._model.get_viewport().get_camera_3d().environment.sky
	check(current != null and current == sky.get_ref(), "reuse the sky before the first draw")
	next.free()


func test_farewell_renders_only_the_shore_at_screen_density() -> void:
	var previous_host := Router._host
	var factories := Router._factories.duplicate()
	var root := SubViewport.new()
	root.size_2d_override = Vector2i(1600, 720)
	root.size_2d_override_stretch = true
	root.size = Vector2i(1600, 720)
	Settings.add_child(root)
	var host := Control.new()
	UiKit.fill(host)
	root.add_child(host)
	var camera := Camera3D.new()
	root.add_child(camera)
	var objects := Node3D.new()
	root.add_child(objects)
	var dragons: Dictionary[String, DragonView] = {}
	var still := StillIsland.new(camera, objects, dragons, null)
	root.add_child(still)
	var dragon := DragonState.new()
	dragon.species_id = "DRG_001"
	Router.setup(host)
	Router.register("farewell", func() -> Control: return Farewell.new(dragon))
	Router.open("farewell")
	var farewell := Router.top() as Farewell
	var view := farewell._model.get_viewport() as SubViewport
	check(still.is_still() and root.disable_3d and not objects.can_process(), "island sleeps behind the shore")
	check(not view.disable_3d and view.own_world_3d, "shore keeps its own 3D view")
	equal(view.size, Vector2i(1600, 720), "720p shore")
	root.size = Vector2i(2400, 1080)
	equal(view.size, Vector2i(2400, 1080), "1080p shore")
	root.scaling_3d_scale = 0.75
	root.size = Vector2i(1600, 720)
	equal(view.size, Vector2i(1600, 720), "keep the previous 720p detail on low")
	root.size = Vector2i(2400, 1080)
	equal(view.size, Vector2i(1800, 810), "respect the island render scale on low")
	equal(still._shot.size, Vector2i(2, 2), "no full-size screenshot behind an opaque scene")
	Router.back()
	check(not root.disable_3d and objects.can_process() and not still.is_still(), "island resumes on back")
	Router._factories.assign(factories)
	Router.setup(previous_host if is_instance_valid(previous_host) else null)
	root.free()


func test_farewell_keeps_feet_and_shadows_on_the_beach() -> void:
	var previous := Settings.reduced_motion
	var tree := Settings.get_tree()
	for id: String in ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026", "DRG_002"]:
		var dragon := DragonState.new()
		dragon.species_id = id
		dragon.nickname = "Leaf"
		for still: bool in [true, false]:
			Settings.reduced_motion = still
			var existing := tree.get_processed_tweens()
			var scene := Farewell.new(dragon)
			Settings.add_child(scene)
			var model := scene._model
			var sand_y := -INF
			for node: Node in model.get_parent().find_children("*", "MeshInstance3D", true, false):
				var part := node as MeshInstance3D
				if part.mesh is CylinderMesh and part.material_override == MeshKit.material(Palette.SAND):
					sand_y = part.global_position.y + part.get_aabb().end.y
			check(is_finite(sand_y) and is_equal_approx(sand_y, model.global_position.y), "%s shore %.3f feet %.3f" % [id, sand_y, model.global_position.y])
			var shadow := model.find_child("Contact", true, false) as MeshInstance3D
			equal(shadow != null, id != "DRG_002", id + " pilot contact")
			check(shadow == null or shadow.visible, id + " shadow on shore")
			for tween: Tween in tree.get_processed_tweens():
				if not existing.has(tween):
					tween.custom_step(Farewell.BOW + Farewell.TURN * 0.5)
					check(shadow == null or shadow.visible, id + " shadow while turning")
					tween.custom_step(Farewell.TURN)
			if still:
				check(is_equal_approx(sand_y, model.global_position.y) and (shadow == null or shadow.visible), id + " stays ashore")
			else:
				check(model.global_position.y > sand_y and model.visible, id + " takes off")
				check(shadow == null or not shadow.visible, id + " ground shadow must not fly")
			scene.free()
	Settings.reduced_motion = previous


func test_old_forms_spend_less_on_ground_shadows_at_low_quality() -> void:
	var previous := Settings.quality
	Settings.quality = PaceKeeper.LOW
	var plain := DragonModel.new("DRG_001")
	var form := EvolutionRules.branches("DRG_001")[0].id
	var dressed := DragonModel.new("DRG_001", DragonState.Age.ADULT, form)
	Settings.add_child(plain)
	Settings.add_child(dressed)
	var normal := plain.find_child("Contact", true, false) as MeshInstance3D
	var shadow := dressed.find_child("Contact", true, false) as MeshInstance3D
	check(dressed.find_child("Evolved", true, false) != null, "The ornament uses its own draw")
	equal(shadow.mesh, normal.mesh, "Base and evolved share geometry")
	check(normal.visibility_range_end > IslandCamera.START_DISTANCE, "Base shadow at normal zoom")
	check(shadow.visibility_range_end <= IslandCamera.NEAR_DISTANCE, "Cull extra draw at island zoom")
	var short := shadow.material_override as ShaderMaterial
	check(short != null and normal.material_override == null, "Short fade only on the evolved instance")
	if short != null:
		var fade: Vector2 = short.get_shader_parameter("fade_range")
		check(fade.x > 16.0 and fade.x < fade.y, "Close views retain contact")
		check(fade.y <= shadow.visibility_range_end - shadow.visibility_range_end_margin, "Fade before culling")
	Settings.quality = PaceKeeper.MEDIUM
	Settings.changed.emit()
	equal(shadow.visibility_range_end, normal.visibility_range_end, "Restore distance")
	check(shadow.material_override == null, "Restore shared material")
	Settings.quality = PaceKeeper.LOW
	Settings.changed.emit()
	check(shadow.visibility_range_end <= IslandCamera.NEAR_DISTANCE, "Reduce distance on a live model")
	equal(shadow.material_override, short, "Reuse the short fade")
	plain.free()
	dressed.free()
	Settings.quality = previous
	Settings.changed.emit()


func test_flight_leaves_the_contact_shadow_with_the_grounded_dragon() -> void:
	var viewport := SubViewport.new()
	Settings.add_child(viewport)
	var camera := Camera3D.new()
	viewport.add_child(camera)
	camera.make_current()
	var dragon := DragonState.new()
	dragon.id = "returning"
	dragon.species_id = "DRG_001"
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(dragon, Vector3.ZERO, IslandPaths.new(), herd)
	herd[dragon.id] = view
	viewport.add_child(view)
	var flights := TripFlights.new(herd)
	viewport.add_child(flights)
	for leaving: bool in [true, false]:
		var trip := TripFlights.Trip.new()
		trip.dragon = dragon
		trip.leaving = leaving
		flights._fly(trip, 0.0)
		var actor := flights.get_child(-1) as DragonModel
		var shadow := actor.find_child("Contact", true, false) as MeshInstance3D
		check(shadow != null and not shadow.visible, "Airborne contact, leaving = %s" % leaving)
	var ground := view.model().find_child("Contact", true, false) as MeshInstance3D
	check(ground != null and ground.visible, "The dragon on the island keeps its shadow")
	viewport.free()


## Bàn chân trụ phải lùi đúng bằng tốc độ thân, nếu không rồng trượt trên cỏ. Đủ mọi loài có chân, cả ba tuổi dùng chung clip.
func test_every_walking_foot_grips_the_ground() -> void:
	for i: int in range(1, 31):
		var id := "DRG_%03d" % i
		var model := DragonModel.new(id)
		Session.add_child(model)
		var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
		var foot := maxi(skeleton.find_bone("leg_hl_foot"), maxi(skeleton.find_bone("fin_hl_foot"), skeleton.find_bone("leg_l_toes")))
		if foot < 0:
			check(DragonImport.Import.family_of(id) == 3, id + " has no feet")
			model.free()
			continue
		var walk := model._player.get_animation(&"walk")
		var speed: float = walk.get_meta("ground_speed", 0.0)
		check(speed > 0.3 and speed < 1.5, "%s walks at %.2f" % [id, speed])
		model._player.play(&"walk", 0.0)
		# Chân sau bên trái chạm đất ở 0,25 vòng và trụ tới 0,87 vòng.
		var spots: PackedFloat32Array = []
		for part: float in [0.35, 0.5, 0.65]:
			model._player.seek(part * walk.length, true)
			spots.append(skeleton.get_bone_global_pose(foot).origin.z + speed * part * walk.length)
		check(absf(spots[0] - spots[1]) < 0.03 and absf(spots[1] - spots[2]) < 0.03, "%s slips: %s" % [id, spots])
		model.free()


## Gối sau và gối chim gập ra trước, khuỷu chân trước gập ra sau, dù đứng, đi hay nằm.
func test_knees_and_elbows_bend_the_way_animals_do() -> void:
	for i: int in range(1, 31):
		var id := "DRG_%03d" % i
		var model := DragonModel.new(id)
		Session.add_child(model)
		var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
		for leg: String in ["leg_fl", "leg_hl", "fin_fl", "fin_hl", "leg_l"]:
			var hip := maxi(skeleton.find_bone(leg + "_upper"), skeleton.find_bone(leg + "_thigh"))
			var knee := maxi(skeleton.find_bone(leg + "_lower"), skeleton.find_bone(leg + "_shin"))
			if hip < 0:
				continue
			for clip: StringName in [&"idle", &"walk", &"sleep"]:
				model._player.play(clip, 0.0)
				for part: float in [0.1, 0.4, 0.7]:
					model._player.seek(part * model._player.current_animation_length, true)
					var top := skeleton.get_bone_global_pose(hip).origin
					var middle := skeleton.get_bone_global_pose(knee).origin
					var ankle := skeleton.get_bone_global_pose(skeleton.find_bone(leg + "_foot")).origin
					var line := ankle - top
					var ahead := (middle - top - line * ((middle - top).dot(line) / line.length_squared())).z
					var wanted := -1.0 if leg.ends_with("_fl") else 1.0
					# Nằm bẹp thì gối ngả hẳn ra ngoài.
					check(ahead * wanted > (-0.02 if clip == &"sleep" else -0.004), "%s %s bends the wrong way in %s: %.3f" % [id, leg, clip, ahead])
		model.free()


## Trườn thật: đốt giữa thân đi lại đúng vệt mà đốt trước vừa đi qua.
func test_serpents_follow_their_own_track() -> void:
	for i: int in range(16, 21):
		var id := "DRG_%03d" % i
		var model := DragonModel.new(id)
		Session.add_child(model)
		var skeleton := model.find_child("Skeleton", true, false) as Skeleton3D
		var walk := model._player.get_animation(&"walk")
		var speed: float = walk.get_meta("ground_speed", 0.0)
		model._player.play(&"walk", 0.0)
		var track := PackedVector2Array()
		var later := PackedVector2Array()
		for frame: int in 80:
			var t := frame * 0.03
			model._player.seek(fposmod(t, walk.length), true)
			for bone: String in ["spine_06", "spine_10"]:
				var at := skeleton.get_bone_global_pose(skeleton.find_bone(bone)).origin
				var spot := Vector2(at.x, at.z + speed * t)
				if bone == "spine_06":
					track.append(spot)
				elif frame > 45:
					later.append(spot)
		var worst := 0.0
		var wide := 0.0
		for spot: Vector2 in later:
			var near := INF
			for k: int in track.size() - 1:
				near = minf(near, spot.distance_to(Geometry2D.get_closest_point_to_segment(spot, track[k], track[k + 1])))
			worst = maxf(worst, near)
			wide = maxf(wide, absf(spot.x))
		check(worst < 0.06, "%s slides off its track by %.3f" % [id, worst])
		check(wide > 0.15, "%s barely winds: %.2f" % [id, wide])
		model.free()


## Đầu, đuôi, cánh và chân của mọi loài không chìm xuống đất khi đứng, ngủ, ăn, đánh hay gục.
func test_no_species_sinks_into_the_ground() -> void:
	var feet: GDScript = preload("res://tools/models/dragon_feet.gd")
	for i: int in range(1, 31):
		var id := "DRG_%03d" % i
		var model := DragonModel.new(id)
		var scene := (load(DragonModel.FOLDER + id + ".scn") as PackedScene).instantiate()
		var probe: Object = feet.new()
		probe.call(&"open", scene, DragonImport.Import.family_of(id))
		for clip: String in ["idle", "walk", "eat", "sleep", "attack", "defeat"]:
			var low: float = probe.call(&"lowest", model._player.get_animation(clip), 4)
			check(low > -0.15, "%s %s sinks %.3f" % [id, clip, low])
		scene.free()
		model.free()


## Lớp nhìn quanh chỉ chạy cho rồng đang sống động, ở mức đồ họa đủ mạnh, và không sửa tư thế của clip.
func test_spirit_rests_when_motion_is_reduced_or_quality_is_low() -> void:
	var before := Settings.reduced_motion
	var quality := Settings.quality
	Settings.reduced_motion = false
	Settings.quality = PaceKeeper.HIGH
	var host := SubViewport.new()
	host.own_world_3d = true
	Settings.add_child(host)
	var camera := Camera3D.new()
	camera.position = Vector3(0, 1, 8)
	host.add_child(camera)
	camera.make_current()
	var herd: Array[DragonModel] = []
	for i: int in DragonSpirit.CROWD + 2:
		var dragon := DragonModel.new("DRG_001")
		dragon.position = Vector3(0, 0, -i * 0.5)
		host.add_child(dragon)
		herd.append(dragon)
	var awake := func() -> int:
		var count := 0
		for dragon: DragonModel in herd:
			dragon.spirit()._choose()
			count += 1 if dragon.spirit().active else 0
		return count
	equal(awake.call(), DragonSpirit.CROWD, "only the nearest dragons")
	check(herd[0].spirit().active and not herd[-1].spirit().active, "nearest first")
	Settings.quality = PaceKeeper.LOW
	equal(awake.call(), 0, "off on weak phones")
	Settings.quality = PaceKeeper.HIGH
	Settings.reduced_motion = true
	equal(awake.call(), 0, "off with reduced motion")
	host.free()
	Settings.reduced_motion = before
	Settings.quality = quality

extends TestCase
## Công thức hiệu ứng trận: gõ sai tên hình, chỗ đặt hay phong cách là báo ngay, và kho không vượt trần.


func test_recipes_name_only_things_that_exist() -> void:
	var library: FxLibrary = FxLibrary.main()
	for figure: String in library.figures:
		check(ResourceLoader.exists(FxLibrary.SHADERS + figure + ".gdshader"), "shader of " + figure)
		check(library.figures[figure] in ["ground", "standing", "floating", "line"], "placing of " + figure)
	for id: String in library.styles:
		check(library.figures.has(library.styles[id].signature) and library.figures.has(library.styles[id].mark), "signature of " + id)
	for element: String in Palette.ELEMENTS:
		equal(FxLibrary.FORMS[library.style(element).form], element, "shape of " + element)
		check(library.styles.has(element), "style of " + element)
	for id: String in library.recipes:
		for layer: FxLibrary.Layer in library.recipes[id].charge + library.recipes[id].hit:
			check(library.figures.has(layer.draw) or FxLibrary.SPECIAL.has(layer.draw), "%s draws %s" % [id, layer.draw])
			check(FxLibrary.PLACES.has(layer.at), "%s at %s" % [id, layer.at])


func test_every_skill_can_be_staged() -> void:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.team = ["A", "B"]
	battle.enemy_maxima = [100, 100]
	var arena: BattleArena = BattleArena.new(BattleReplay.new(battle))
	Session.add_child(arena)
	arena.director.always_full = true
	for id: String in (load(PveCatalog.PATH) as JSON).data["skills"]:
		check(FxLibrary.main().recipes.has(PveCatalog.p1().skill(id).shape), "recipe of " + id)
		var move: BattleReplay.Move = BattleReplay.Move.new()
		move.skill_id = id
		move.actor = 0
		move.targets = [2, 3]
		arena.prepare(move, 0.5, false, 1)
		arena.land(move, 0.4, 1)
	check(arena.effects.busy_count() <= FxPool.EMITTERS + FxPool.SHEETS, "the pools never grow")
	arena.free()


## Đồng đội lấy đà thì cả đội ngoái theo, còn con đang ra đòn nhìn mục tiêu.
func test_the_team_watches_whoever_strikes() -> void:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.enemy_maxima = [100]
	for id: String in ["DRG_006", "DRG_021"]:
		battle.team.append(id)
		var portrait: BattleState.Portrait = BattleState.Portrait.new()
		portrait.species_id = id
		portrait.age = DragonState.Age.ADULT
		battle.portraits[id] = portrait
	var arena: BattleArena = BattleArena.new(BattleReplay.new(battle))
	Session.add_child(arena)
	var move: BattleReplay.Move = BattleReplay.Move.new()
	move.actor = 0
	move.targets = [2]
	arena.prepare(move, 0.5, false, 1)
	var watched: Vector3 = arena.actors[1]._dragon.spirit()._point
	var aimed: Vector3 = arena.actors[0]._dragon.spirit()._point
	check(watched.distance_to(arena.to_global(arena.actors[0].position)) < 2.0, "the ally looks at the striker")
	check(aimed.distance_to(arena.to_global(arena.actors[2].position)) < 2.0, "the striker looks at its target")
	arena.free()


## Hình dùng ảnh nướng sẵn mà quên khai ảnh thì chỉ hiện một ô trắng.
func test_baked_figures_have_their_pictures() -> void:
	for figure: String in FxLibrary.main().figures:
		var baked: bool = FxPool.shader(figure).code.contains("fx_book")
		equal(FxPool.BOOKS.has(figure), baked, "picture of " + figure)


func test_the_ground_lights_up_again_after_a_skill() -> void:
	var dusk: FxDusk = FxDusk.new()
	Session.add_child(dusk)
	check(not dusk.visible, "nothing drawn between skills")
	dusk.fall(0.2, 0.1)
	dusk._fade.custom_step(0.25)
	check(dusk.visible, "a skill dims the ground")
	dusk._fade.custom_step(2.0)
	check(not dusk.visible, "and then it is bright again")
	dusk.free()


## Mọi núm chỉnh phải thật sự tới được shader hoặc dàn cảnh, và tệp không ghi số ngoài khoảng.
func test_every_knob_turns_something() -> void:
	var code: String = ""
	for file: String in DirAccess.get_files_at("res://shaders/fx"):
		if file.get_extension().begins_with("gdshader"):
			code += FileAccess.get_file_as_string("res://shaders/fx/" + file)
	for file: String in ["fx_director", "fx_pool"]:
		code += FileAccess.get_file_as_string("res://scripts/world/fx/%s.gd" % file)
	for knob: String in FxLibrary.KNOBS:
		check(code.contains("uniform float %s " % knob) or code.contains("knobs[\"%s\"]" % knob), knob + " is used")
	var rows: Dictionary = (load(FxLibrary.PATH) as JSON).data["styles"]
	for id: String in rows:
		for key: String in rows[id]:
			check(FxLibrary.STYLE_KEYS.has(key) or FxLibrary.KNOBS.has(key), "%s knows %s" % [id, key])
			if FxLibrary.KNOBS.has(key):
				check(rows[id][key] >= FxLibrary.KNOBS[key][0] and rows[id][key] <= FxLibrary.KNOBS[key][1], "%s of %s in range" % [key, id])


## Phòng thử lưu lại mà không chỉnh gì thì tệp không đổi một chữ.
func test_the_lab_writes_the_file_back_as_it_was() -> void:
	var text: String = FileAccess.get_file_as_string(FxLibrary.PATH)
	var lab: GDScript = load("res://tools/fx_lab.gd")
	equal(lab.call("written", JSON.parse_string(text)), text.replace("\r\n", "\n"), "same file")


func test_particle_budget() -> void:
	check(FxPool.EMITTERS <= 20 and FxPool.EMITTERS * FxPool.BITS_EACH <= 300, "low-end particle budget")


func test_new_move_continues_from_the_current_pose() -> void:
	var actor: BattleActor = BattleActor.foe(PveCatalog.p1().stages[0].foes[0].enemy)
	Session.add_child(actor)
	actor._rig.position = Vector3(0, 0, 1.4)
	actor.strike(0.5, 2.0)
	actor._motion.custom_step(0.4)
	var before: Vector3 = actor._rig.position + actor._model().position
	actor.flinch(0.3, 1.0)
	check(before.is_equal_approx(actor._rig.position + actor._model().position), "a hit does not pull an attacker back")
	actor.dodge(0.3)
	check(before.is_equal_approx(actor._rig.position + actor._model().position), "no snap when interrupted")
	actor._motion.custom_step(1.0)
	check(actor._rig.position.is_zero_approx(), "ends at home")
	actor.free()


func test_every_fighter_has_one_shade_that_follows_the_feet() -> void:
	var battle: BattleState = BattleState.new()
	battle.stage_id = "PVE_006"
	battle.team = ["A", "B"]
	battle.enemy_maxima = [100, 100]
	var arena: BattleArena = BattleArena.new(BattleReplay.new(battle))
	Session.add_child(arena)
	var shades: BattleShades = arena.find_children("*", "BattleShades", false, false)[0]
	check(shades.multimesh.instance_count == arena.actors.size(), "one shade each")
	for actor: BattleActor in arena.actors:
		check(actor.footprint().x > 0.3 and actor.footprint().y > 0.3, "a visible shade")
		for contact: Node in actor.find_children("Contact", "MeshInstance3D", true, false):
			check(not (contact as Node3D).visible, "no second shade under a dragon")
	var foe: BattleActor = arena.actors[2]
	foe._rig.position = Vector3(0, 0.9, 1.4)
	var at: Transform3D = BattleShades.spot(foe)
	check(at.origin.is_equal_approx(foe.ground() + Vector3(0, BattleShades.LIFT, 0)), "the shade stays on the ground under a leap")
	check(is_equal_approx(at.basis.get_scale().x, foe.footprint().x / 2.0), "a leap shrinks the shade")
	foe._enemy.hide()
	check(foe.footprint() == Vector2.ZERO, "a vanished foe leaves no shade")
	arena.free()


## Hơi thở và đạn bay phải ra từ miệng của dáng đang diễn, không từ một chỗ ước chừng trước mặt.
func test_muzzle_follows_the_head_of_every_species() -> void:
	for species: Catalog.Species in Catalog.p1().species_list:
		for age: DragonState.Age in [DragonState.Age.BABY, DragonState.Age.ADULT] as Array[DragonState.Age]:
			var model: DragonModel = DragonModel.new(species.id, age)
			Session.add_child(model)
			check(model.muzzle().z > model.head().z and model.muzzle().z <= model.reach + 0.05, "%s breathes ahead of its eyes, not beyond its nose" % species.id)
			var skeleton: Skeleton3D = model.find_child("Skeleton", true, false)
			var before: Vector3 = model.muzzle()
			skeleton.set_bone_pose_rotation(skeleton.find_bone("head"), Quaternion(Vector3.UP, 0.8))
			check(model.muzzle().distance_to(before) > 0.05, species.id + " turns its breath with its head")
			model.free()


func test_a_hit_gives_the_living_skin_back() -> void:
	var before: bool = Settings.reduced_motion
	var quality: String = Settings.quality
	Settings.reduced_motion = false
	Settings.quality = "high"
	var portrait: BattleState.Portrait = BattleState.Portrait.new()
	portrait.species_id = "DRG_013"
	portrait.age = DragonState.Age.ADULT
	var actor: BattleActor = BattleActor.dragon(portrait)
	Session.add_child(actor)
	var body: MeshInstance3D = actor._dragon.find_child("Body", true, false)
	var lava: Material = body.material_overlay
	check(lava != null, "the volcano dragon glows")
	actor.kindle(FxLibrary.main().style("fire"), 0.5)
	check(body.material_overlay != lava, "a skill lights the body")
	actor.flash(Color.RED)
	check(body.material_overlay != lava, "a hit during a skill still flashes")
	actor._glow.custom_step(1.0)
	check(body.material_overlay == lava, "the lava keeps breathing after the hit")
	actor.free()
	Settings.reduced_motion = before
	Settings.quality = quality


func test_dragons_breathe_only_on_their_beats() -> void:
	for id: String in Palette.ELEMENTS:
		check(DragonBreath.LOOKS.has(id), "breath of " + id)
	for heavy: Array in [["DRG_011", true], ["DRG_006", false]] as Array[Array]:
		var before: bool = Settings.reduced_motion
		Settings.reduced_motion = false
		var breath: DragonBreath = DragonBreath.new(2)
		Session.add_child(breath)
		var model: DragonModel = DragonModel.new(str(heavy[0]))
		Session.add_child(model)
		breath.watch([model])
		equal(_puffs_during(breath, model, &"idle"), 0, "calm while idle")
		equal(_puffs_during(breath, model, &"yawn"), 1, "one breath per yawn")
		equal(_puffs_during(breath, model, &"sleep"), 1, "one breath per sleeping cycle")
		equal(_puffs_during(breath, model, &"walk"), 2 if heavy[1] else 0, "only heavy feet raise dust")
		Settings.reduced_motion = true
		equal(_puffs_during(breath, model, &"yawn"), 0, "nothing with reduced motion")
		Settings.reduced_motion = before
		breath.free()
		model.free()


## Số luồng hơi bay ra khi diễn trọn một lượt [param clip].
func _puffs_during(breath: DragonBreath, model: DragonModel, clip: StringName) -> int:
	var player: AnimationPlayer = model.clips()
	player.play(clip, 0.0)
	player.seek(0.0, true)
	breath.watch([])
	breath.watch([model])
	var from: int = breath._next
	var count: int = 0
	for step: int in 19:
		player.seek(player.current_animation_length * step / 19.0, true)
		breath._process(0.0)
		if breath._next != from:
			count += 1
			from = breath._next
	return count

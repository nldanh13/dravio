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

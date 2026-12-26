extends Node
## Đếm lượt vẽ và tam giác của một đảo đông ở mức chất lượng thấp; quá ngân sách thì thoát với mã 1. Cần màn hình hoặc xvfb-run:
##   godot --rendering-driver opengl3 --path <thư mục client> res://tests/scene_cost.tscn [-- <thư mục ảnh>]

## Lượt vẽ theo D21-Detail §7.3. Tam giác ở đó là 150.000; đảo thử này dồn đủ 40 rồng vào một góc nên cho thêm một phần.
const MAX_DRAWS: int = 150
const MAX_TRIANGLES: int = 190000
const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"

var _over: bool = false


func _ready() -> void:
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	_fill(state)
	Session.state = state
	Settings.reduced_motion = true
	Settings.quality = "low"
	DayLight.fixed = 0
	var island: IslandScene = (load("res://scenes/IslandScene.tscn") as PackedScene).instantiate()
	add_child(island)
	await get_tree().create_timer(1.5).timeout
	Router.clear()
	await get_tree().create_timer(4.0).timeout
	# Ở 37–38, nhiều rồng quanh tổ vừa lọt vào khung hình khi lưới vẫn còn chi tiết.
	for far: float in [28.0, 37.0, 38.0, 52.0, 110.0, 400.0] as Array[float]:
		island._camera.focus_on(Vector3(32, 0, -32), far)
		await _count("zoom %d" % roundi(island._camera.distance()), true)
	island._camera.focus_on(Vector3(32, 0, -32), 52.0)
	for minute: int in [80, 95, 115] as Array[int]:
		DayLight.fixed = minute * 60
		island._light.refresh()
		await _count("minute %d" % minute, true)
	island._camera.focus_on(Vector3(32, 0, -32), 400.0)
	DayLight.fixed = 95 * 60
	island._light.refresh()
	await _count("night far", true)
	for group: Array in [["dragons", island._dragons.values()], ["wild", [island._wild]], ["buildings", island._buildings.values()], ["decor", [island._decor]], ["terrain", [island._terrain]]] as Array[Array]:
		for node: Node3D in group[1] as Array:
			node.hide()
		await _count("  without " + str(group[0]))
	get_tree().quit(1 if _over else 0)


func _count(title: String, judged: bool = false) -> void:
	for i: int in 4:
		await RenderingServer.frame_post_draw
	var view: RID = get_viewport().get_viewport_rid()
	var draws: int = RenderingServer.viewport_get_render_info(view, RenderingServer.VIEWPORT_RENDER_INFO_TYPE_VISIBLE, RenderingServer.VIEWPORT_RENDER_INFO_DRAW_CALLS_IN_FRAME)
	var triangles: int = RenderingServer.viewport_get_render_info(view, RenderingServer.VIEWPORT_RENDER_INFO_TYPE_VISIBLE, RenderingServer.VIEWPORT_RENDER_INFO_PRIMITIVES_IN_FRAME)
	var flat: int = RenderingServer.viewport_get_render_info(view, RenderingServer.VIEWPORT_RENDER_INFO_TYPE_CANVAS, RenderingServer.VIEWPORT_RENDER_INFO_DRAW_CALLS_IN_FRAME)
	print("%-20s %4d draws %7d triangles   UI %3d draws" % [title, draws, triangles, flat])
	if judged and (draws == 0 or draws > MAX_DRAWS or triangles > MAX_TRIANGLES):
		_over = true
		printerr("FAIL %s is over the budget of %d draws, %d triangles" % [title, MAX_DRAWS, MAX_TRIANGLES])
	if not OS.get_cmdline_user_args().is_empty():
		get_viewport().get_texture().get_image().save_png("%s/%s.png" % [OS.get_cmdline_user_args()[0], title.strip_edges().replace(" ", "_")])


## Đảo lớn nhất với 40 rồng, đủ mọi công trình, cây đá hoang và ba mươi loại trang trí.
static func _fill(state: IslandState) -> void:
	var book: Catalog = Catalog.p1()
	state.account.tutorial_done = true
	state.land_step = book.land_steps.size() - 1
	state.decor_enabled = true
	state.dragons.clear()
	for i: int in 40:
		var dragon: DragonState = DragonState.new()
		dragon.id = "DRG_C%d" % i
		dragon.species_id = book.species_list[i % book.species_list.size()].id
		dragon.age = (2 - i % 5 / 3) as DragonState.Age
		if dragon.age == DragonState.Age.ADULT:
			for form: Catalog.Evolution in book.evolutions:
				if form.species_id == dragon.species_id and form.tier == 1 + i % 2:
					dragon.form = form.id
		dragon.satiety = 80
		dragon.energy = 80
		dragon.health = 100
		state.dragons.append(dragon)
	var hq: BuildingState = state.building_of_type(IslandState.HQ)
	var near: Vector2i = Vector2i(hq.x, hq.y)
	for def: Catalog.Building in book.buildings:
		var have: int = state.buildings.filter(func(other: BuildingState) -> bool: return other.type_id == def.id).size()
		for i: int in range(have, def.max_instances):
			var cell: Vector2i = BuildRules.nearest_free(def.footprint, near, state)
			var made: BuildingState = BuildingState.new()
			made.id = "BLD_C%s_%d" % [def.id, i]
			made.type_id = def.id
			made.level = 1
			made.x = cell.x
			made.y = cell.y
			state.buildings.append(made)
	# Đủ năm thợ trên ba công trình.
	state.jobs.clear()
	for i: int in 3:
		var job: JobState = JobState.new()
		job.id = "JOB_C%d" % i
		job.kind = JobState.Kind.UPGRADE
		job.target_id = state.buildings[i].id
		job.target_level = 9
		job.end_at = Session.server_now() + 90000
		state.jobs.append(job)
		state.work_crews[job.target_id] = 2
	for i: int in 24:
		var kind: Catalog.ObstacleKind = book.obstacles[i % book.obstacles.size()]
		var rock: ObstacleState = ObstacleState.new()
		rock.id = "OBS_C%d" % i
		rock.type_id = kind.id
		rock.cell = BuildRules.nearest_free(kind.size, Vector2i(20 + i * 7 % 24, 20 + i * 11 % 24), state)
		state.wild[rock.id] = rock
	for i: int in 90:
		var kind: Catalog.DecorKind = book.decorations[i % book.decorations.size()]
		var piece: Decoration = Decoration.new()
		piece.id = "DEC_C%d" % i
		piece.type_id = kind.id
		piece.cell = BuildRules.nearest_free(kind.size, Vector2i(18 + i * 5 % 28, 18 + i * 13 % 28), state)
		state.decor[piece.id] = piece

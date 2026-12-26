extends SceneTree
## Chụp cả bộ vật thể và nhân vật thành các bảng ảnh để soi lỗi hình, cùng nắng với đảo.
## Cần màn hình (hoặc xvfb-run):
##   godot --rendering-driver opengl3 --path Client -s res://tools/shoot_models.gd -- <thư mục ra> [nhóm ...]
## Nhóm: buildings, props, obstacles, decor, people, dragons, babies, enemies. Trong một bảng, mọi hình cùng tỷ lệ,
## theo thứ tự in ra; góc phải trên mỗi ô là mặt sau.

const CELL: int = 320
const COLUMNS: int = 6
const GROUND: Color = Color("a9c26b")
const GROUPS: PackedStringArray = ["buildings", "props", "obstacles", "decor", "people", "dragons", "babies", "enemies"]

var _stage: SubViewport
var _camera: Camera3D


func _initialize() -> void:
	_run()


func _run() -> void:
	await process_frame
	var args: PackedStringArray = OS.get_cmdline_user_args()
	if args.is_empty():
		push_error("Thiếu thư mục ra.")
		quit(1)
		return
	_set_stage()
	for group: String in args.slice(1) if args.size() > 1 else GROUPS:
		await _shoot(group, args[0])
	quit()


func _set_stage() -> void:
	_stage = SubViewport.new()
	_stage.own_world_3d = true
	_stage.msaa_3d = Viewport.MSAA_4X
	_stage.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(_stage)
	var island: Node = (load("res://scenes/IslandScene.tscn") as PackedScene).instantiate()
	for light: Node in island.find_children("*", "DirectionalLight3D", true, false):
		_stage.add_child(light.duplicate(0))
	var world: WorldEnvironment = WorldEnvironment.new()
	world.environment = (island.find_children("*", "WorldEnvironment", true, false)[0] as WorldEnvironment).environment.duplicate()
	world.environment.fog_enabled = false
	world.environment.background_mode = Environment.BG_COLOR
	world.environment.background_color = GROUND
	_stage.add_child(world)
	island.free()
	# Mặt đất che phần chôn dưới chân và đỡ bóng đổ, như trên đảo.
	var ground: MeshInstance3D = MeshInstance3D.new()
	ground.mesh = PlaneMesh.new()
	(ground.mesh as PlaneMesh).size = Vector2.ONE * 60.0
	var grass: StandardMaterial3D = StandardMaterial3D.new()
	grass.albedo_color = GROUND.darkened(0.12)
	grass.roughness = 1.0
	ground.material_override = grass
	_stage.add_child(ground)
	_camera = Camera3D.new()
	_camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	_camera.rotation_degrees = Vector3(-28, 0, 0)
	_stage.add_child(_camera)


## Các hình của một nhóm, theo tên. Lớp của game được nạp lúc chạy vì công cụ này mở trước các autoload.
func _models(group: String) -> Dictionary[String, Node3D]:
	var out: Dictionary[String, Node3D] = {}
	match group:
		"buildings":
			var view: GDScript = load("res://scripts/world/building_view.gd")
			for id: String in _ids("buildings"):
				out[id if ResourceLoader.exists("res://assets/models/buildings/%s.res" % id) else id + " (tạm)"] = view.call(&"model", id)
		"props":
			for file: String in DirAccess.get_files_at("res://assets/models/props"):
				if file.ends_with(".res"):
					out[file.get_basename()] = _solid(load("res://assets/models/props/" + file) as Mesh)
		"obstacles":
			var view: GDScript = load("res://scripts/world/obstacle_view.gd")
			for id: String in _ids("obstacles"):
				out[id] = _solid(view.call(&"mesh", id) as Mesh)
		"decor":
			var decor: GDScript = load("res://scripts/world/decor_model.gd")
			for id: String in _ids("decorations"):
				out[id] = decor.call(&"instance", id)
		"people":
			var person: GDScript = load("res://scripts/world/person_model.gd")
			var looks: Dictionary = person.get_script_constant_map()["Look"]
			for look: String in looks:
				out[look] = person.new(looks[look])
		"dragons", "babies":
			var dragon: GDScript = load("res://scripts/world/dragon_model.gd")
			for i: int in 30:
				var id: String = "DRG_%03d" % (i + 1)
				out[id] = dragon.new(id, 2 if group == "dragons" else 0)
		"enemies":
			var enemy: GDScript = load("res://scripts/world/enemy_model.gd")
			var catalog: Object = (load("res://scripts/domain/pve_catalog.gd") as GDScript).call(&"p1")
			for id: String in _ids("enemies"):
				out[id] = enemy.new(catalog.call(&"enemy", id))
	return out


func _ids(table: String) -> PackedStringArray:
	var out: PackedStringArray = []
	var path: String = ProjectSettings.globalize_path("res://").path_join("../GameData/GCD-1.0/%s.json" % table)
	var rows: Array = (JSON.parse_string(FileAccess.get_file_as_string(path)) as Dictionary)["data"]
	for row: Dictionary in rows:
		out.append(str(row["id"]))
	return out


## Hai hướng nhìn cho mỗi hình: mặt trước hơi chếch và mặt sau, vì lỗi hay nằm ở phía không ai thấy khi chụp.
func _shoot(group: String, folder: String) -> void:
	var models: Dictionary[String, Node3D] = _models(group)
	var side: float = 0.5
	for id: String in models:
		_stage.add_child(models[id])
		var player: AnimationPlayer = _find_player(models[id])
		if player != null and player.has_animation("idle"):
			player.play("idle")
			player.advance(0.4)
			player.pause()
		side = maxf(side, _box(models[id]).size.length() * 1.05)
		models[id].hide()
	_camera.size = side
	var rows: int = ceili(models.size() / float(COLUMNS))
	_stage.size = Vector2i(CELL * 2, CELL)
	var sheet: Image = Image.create_empty(COLUMNS * CELL, rows * CELL, false, Image.FORMAT_RGBA8)
	sheet.fill(GROUND)
	var at: int = 0
	for id: String in models:
		var twin: Node3D = models[id]
		twin.show()
		var middle: Vector3 = _box(twin).get_center()
		var views: Array[Image] = []
		for turn: float in [-25.0, 155.0]:
			twin.rotation_degrees.y = turn
			_camera.position = Vector3(0, middle.y, 0) + _camera.basis.z * 14.0
			for frame: int in 3:
				await RenderingServer.frame_post_draw
			var shot: Image = _stage.get_texture().get_image()
			shot.convert(Image.FORMAT_RGBA8)
			views.append(shot.get_region(Rect2i(CELL / 2, 0, CELL, CELL)))
		twin.free()
		var corner: Vector2i = Vector2i(at % COLUMNS, at / COLUMNS) * CELL
		sheet.blit_rect(views[0], Rect2i(0, 0, CELL, CELL), corner)
		views[1].resize(CELL / 3, CELL / 3, Image.INTERPOLATE_LANCZOS)
		sheet.blit_rect(views[1], Rect2i(0, 0, CELL / 3, CELL / 3), corner + Vector2i(CELL - CELL / 3, 0))
		at += 1
	sheet.save_png(folder.path_join(group + ".png"))
	print("%s: %s" % [group, ", ".join(models.keys())])


func _find_player(node: Node) -> AnimationPlayer:
	var found: Array[Node] = node.find_children("*", "AnimationPlayer", true, false)
	return found[0] as AnimationPlayer if not found.is_empty() else null


func _box(node: Node3D) -> AABB:
	var out: AABB = AABB()
	var parts: Array[Node] = node.find_children("*", "VisualInstance3D", true, false)
	if node is VisualInstance3D:
		parts.append(node)
	for part: VisualInstance3D in parts:
		var box: AABB = part.global_transform * part.get_aabb()
		out = box if out.size == Vector3.ZERO else out.merge(box)
	return out


func _solid(mesh: Mesh) -> MeshInstance3D:
	var body: MeshInstance3D = MeshInstance3D.new()
	body.mesh = mesh
	if mesh.surface_get_material(0) == null:
		body.material_override = (load("res://scripts/world/decor_model.gd") as GDScript).call(&"paint")
	return body

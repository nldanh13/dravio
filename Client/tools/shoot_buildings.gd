extends SceneTree
## Chụp ảnh công trình cho menu từ chính model đang đứng trên đảo, cùng nắng với đảo.
## Cần màn hình (hoặc xvfb-run):
##   godot --rendering-driver opengl3 --path Client -s res://tools/shoot_buildings.gd -- [BLD_001 ...]

const SOURCES: String = "res://art/buildings"
const OUTPUT: String = "res://assets/skins/dravio_v2/portrait.building.%s.png"
const SIZE: int = 336
const MARGIN: int = 8


func _initialize() -> void:
	_run()


func _run() -> void:
	await process_frame
	var ids: PackedStringArray = OS.get_cmdline_user_args()
	if ids.is_empty():
		for file: String in DirAccess.get_files_at(SOURCES):
			if file.begins_with("BLD_") and file.ends_with(".glb"):
				ids.append(file.get_basename())
	var stage: SubViewport = _stage()
	for id: String in ids:
		await _shoot(stage, id)
	quit()


func _stage() -> SubViewport:
	var stage: SubViewport = SubViewport.new()
	stage.size = Vector2i.ONE * SIZE * 4
	stage.own_world_3d = true
	stage.transparent_bg = true
	stage.msaa_3d = Viewport.MSAA_4X
	stage.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(stage)
	var island: Node = (load("res://scenes/IslandScene.tscn") as PackedScene).instantiate()
	for light: Node in island.find_children("*", "DirectionalLight3D", true, false):
		stage.add_child(light.duplicate(0))
	var world: WorldEnvironment = WorldEnvironment.new()
	world.environment = (island.find_children("*", "WorldEnvironment", true, false)[0] as WorldEnvironment).environment.duplicate()
	world.environment.fog_enabled = false
	stage.add_child(world)
	island.free()
	var camera: Camera3D = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 6.0
	camera.rotation_degrees = Vector3(-28, -32, 0)
	camera.position = Vector3(0, 1.2, 0) + camera.basis.z * 12.0
	stage.add_child(camera)
	return stage


func _shoot(stage: SubViewport, id: String) -> void:
	var view: GDScript = load("res://scripts/world/building_view.gd")
	var model: Node3D = view.call(&"model", id)
	stage.add_child(model)
	for frame: int in 4:
		await RenderingServer.frame_post_draw
	var shot: Image = stage.get_texture().get_image()
	model.free()
	shot.convert(Image.FORMAT_RGBA8)
	shot = shot.get_region(shot.get_used_rect())
	var room: int = SIZE - MARGIN * 2
	var fit: float = float(room) / maxi(shot.get_width(), shot.get_height())
	shot.resize(maxi(1, roundi(shot.get_width() * fit)), maxi(1, roundi(shot.get_height() * fit)), Image.INTERPOLATE_LANCZOS)
	var out: Image = Image.create_empty(SIZE, SIZE, false, Image.FORMAT_RGBA8)
	out.blit_rect(shot, Rect2i(Vector2i.ZERO, shot.get_size()), Vector2i((SIZE - shot.get_width()) / 2, SIZE - MARGIN - shot.get_height()))
	out.save_png(OUTPUT % id)
	print("%s %s" % [id, shot.get_size()])

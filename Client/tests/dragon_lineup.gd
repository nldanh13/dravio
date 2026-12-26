extends Node3D
## Chạy với cửa sổ 16:9. Ghi ảnh vào Client/.godot, không ghi lại cảnh đảo hoặc dữ liệu nuôi rồng.

const TILT := 50.0
# Cỏ A của đảo giảm 25% độ bão hòa HSV trong phòng mẫu.
const GRASS := Color(0.5325, 0.60, 0.42)

var _camera := Camera3D.new()
var _stage := Node3D.new()
var _captions := CanvasLayer.new()


func _ready() -> void:
	var folder := "res://.godot/dragon-lineup"
	if DirAccess.make_dir_recursive_absolute(folder) != OK:
		get_tree().quit(1)
		return
	add_child(_camera)
	add_child(_stage)
	add_child(_captions)
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = GRASS
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color.WHITE
	env.ambient_light_energy = 0.40
	_camera.environment = env
	_camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	_camera.rotation_degrees.x = -TILT
	_camera.position = _camera.basis.z * 20.0
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-45, 25, 0)
	sun.light_energy = 0.85
	add_child(sun)
	get_viewport().msaa_3d = Viewport.MSAA_4X
	_camera.size = 14.7
	var ages: Array[String] = ["Rồng non", "Rồng lớn", "Trưởng thành"]
	for i: int in DragonModel.PILOTS.size():
		var id := DragonModel.PILOTS[i]
		var x := 0.083 + (i + 0.5) * 0.91 / 6.0
		_label(id, x, 0.055)
		for age: int in 3:
			if i == 0:
				_label(ages[age], 0.051, 0.237 + age * 0.302)
			_place(id, age, x, 0.237 + age * 0.302, false)
	var ok := await _snapshot(folder.path_join("six_families.png"))
	# Thử cử động riêng. Chỉ dùng trong phòng mẫu cho đến khi đo trên Android.
	for n: int in _stage.get_child_count():
		_motion(_stage.get_child(n) as DragonModel, n % 3)
	for i: int in 24:
		await RenderingServer.frame_post_draw
	ok = await _snapshot(folder.path_join("gaze.png")) and ok
	for child: Node in _stage.get_children() + _captions.get_children():
		child.free()
	_camera.size = 8.25
	for age: int in 3:
		var x := (age + 0.5) / 3.0
		_label(ages[age], x, 0.059)
		_place("DRG_001", age, x, 0.303, false)
		_place("DRG_001", age, x, 0.788, true)
	_label("DRG_001    /    50°     •     Dáng khi đưa thân về cùng kích thước", 0.5, 0.551)
	ok = await _snapshot(folder.path_join("DRG_001_50.png")) and ok
	print(ProjectSettings.globalize_path(folder))
	get_tree().quit(0 if ok else 1)


func _place(id: String, age: int, x: float, y: float, silhouette: bool) -> void:
	var dragon := DragonModel.new(id, age as DragonState.Age)
	dragon.still = true
	_stage.add_child(dragon)
	dragon.rotation_degrees.y = 18 if id in ["DRG_006", "DRG_021"] else 41
	var half_height := dragon.height * 0.48
	if silhouette:
		# Giữ nguyên khớp đầu, sừng, cánh và đuôi. Chỉ bỏ chênh lệch cỡ toàn thân.
		var factor := 1.17 / DragonModel.AGE_SIZE[age]
		dragon.scale *= factor
		half_height *= factor
		var body: MeshInstance3D = dragon.find_child("Body", true, false)
		var ink := StandardMaterial3D.new()
		ink.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		ink.albedo_color = Color("192e2b")
		body.material_override = ink
		(dragon.find_child("Contact", true, false) as MeshInstance3D).hide()
	var vertical := (y - 0.5) * _camera.size
	var canvas := get_viewport().get_visible_rect().size
	dragon.position = Vector3((x - 0.5) * _camera.size * canvas.aspect(), 0,
			(vertical + half_height * cos(deg_to_rad(TILT))) / sin(deg_to_rad(TILT)))


func _label(caption: String, x: float, y: float) -> void:
	var label := Label.new()
	label.text = caption
	label.add_theme_font_size_override("font_size", 16)
	label.add_theme_color_override("font_color", Color("fbf9e7"))
	label.add_theme_color_override("font_outline_color", Color("263a2b"))
	label.add_theme_constant_override("outline_size", 4)
	_captions.add_child(label)
	label.position = get_viewport().get_visible_rect().size * Vector2(x, y) - label.size * 0.5


func _snapshot(path: String) -> bool:
	for i: int in 4:
		await RenderingServer.frame_post_draw
	var picture := get_viewport().get_texture().get_image()
	return picture.save_png(path) == OK


## Ba hàng lần lượt nhìn sang bên, khép mi và nhìn về phía đối diện.
func _motion(model: DragonModel, age: int) -> void:
	var bones: Skeleton3D = model.find_child("Skeleton", true, false)
	var target := Marker3D.new()
	model.add_child(target)
	target.position = Vector3((age - 1) * 3.0, model.height * 0.95, 3.0)
	var gaze := LookAtModifier3D.new()
	bones.add_child(gaze)
	gaze.bone_name = "head"
	gaze.forward_axis = SkeletonModifier3D.BONE_AXIS_PLUS_Z
	gaze.primary_rotation_axis = Vector3.AXIS_Y
	gaze.use_angle_limitation = true
	gaze.primary_limit_angle = deg_to_rad(18)
	gaze.secondary_limit_angle = deg_to_rad(8)
	gaze.target_node = gaze.get_path_to(target)
	var tip := bones.find_bone("tip")
	var spring := SpringBoneSimulator3D.new()
	bones.add_child(spring)
	spring.set_setting_count(1)
	spring.set_root_bone(0, bones.get_bone_parent(tip))
	spring.set_end_bone(0, tip)
	spring.set_stiffness(0, 2.5)
	spring.set_drag(0, 0.45)
	spring.set_gravity(0, 0.0)
	spring.influence = 0.24
	spring.reset()
	var player := model._player
	player.play(&"idle")
	if age == 1:
		player.seek(2.61, true)
		player.pause()

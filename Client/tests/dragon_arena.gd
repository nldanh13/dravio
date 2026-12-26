extends Node3D
## So sánh da Rồng Mộc trên sân PVE_001 với chính khung hình đó khi tắt sáng viền.
## Cần GPU. Không nạp đảo, không gửi lệnh và không lưu cài đặt.

var _shots: String
var _failed: bool = false


func _ready() -> void:
	if DisplayServer.get_name() == "headless":
		_fail("Cần cửa sổ Godot để đọc ảnh GPU")
		return
	_shots = "res://.godot/dragon-arena-%d" % Time.get_unix_time_from_system()
	if DirAccess.make_dir_absolute(_shots) != OK:
		_fail("Không tạo được " + _shots)
		return
	print(ProjectSettings.globalize_path(_shots))
	get_tree().create_timer(60.0).timeout.connect(_fail.bind("Hết giờ chờ khung hình"))
	Settings.reduced_motion = false
	var sun := _sun()
	if sun == null:
		_fail("Thiếu Sun trong IslandScene")
		return
	add_child(sun)
	var arena := _arena()
	add_child(arena)
	if arena.actors.size() != 2:
		_fail("Thiếu đơn vị trên sân")
		return
	arena.camera.make_current()
	arena.actors[1].process_mode = Node.PROCESS_MODE_DISABLED
	var actor: BattleActor = arena.actors[0]
	var body: MeshInstance3D = actor._dragon.find_child("Body", true, false)
	var skin := body.material_override as ShaderMaterial
	if skin == null or skin.shader != preload("res://assets/shaders/dragon_hand_painted.gdshader"):
		_fail("DRG_001 không dùng shader vẽ tay")
		return
	var paint := skin.duplicate() as ShaderMaterial
	body.material_override = paint
	var strength: float = paint.get_shader_parameter("rim_strength")
	var player: AnimationPlayer = actor._dragon._player
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	await get_tree().process_frame
	for clip: StringName in [&"idle", &"attack", &"hit", &"defeat"]:
		var at: float = _pose(actor, clip)
		player.advance(at)
		if player.assigned_animation != clip or not is_equal_approx(player.current_animation_position, at):
			_fail("Sai tư thế %s ở %.3f s" % [clip, at])
			return
		paint.set_shader_parameter("rim_strength", strength)
		var normal := await _capture()
		paint.set_shader_parameter("rim_strength", 0.0)
		var control := await _capture()
		var repeat := await _capture()
		if normal.save_png(_shots.path_join(clip + ".png")) != OK or control.save_png(_shots.path_join(clip + "-off.png")) != OK:
			_fail("Không lưu được ảnh " + clip)
			return
		if not _compare(clip, normal, control, repeat):
			_failed = true
	get_tree().quit(1 if _failed else 0)


## Chỉ lấy cấu hình đèn của đảo, không khởi tạo các hệ thống chơi.
static func _sun() -> DirectionalLight3D:
	var scene := preload("res://scenes/IslandScene.tscn").get_state()
	for i: int in scene.get_node_count():
		if scene.get_node_name(i) == &"Sun" and scene.get_node_type(i) == &"DirectionalLight3D":
			var sun := DirectionalLight3D.new()
			for j: int in scene.get_node_property_count(i):
				sun.set(scene.get_node_property_name(i, j), scene.get_node_property_value(i, j))
			return sun
	return null


static func _arena() -> BattleArena:
	Session.state = IslandState.new()
	var wood := DragonState.new()
	wood.id = "wood"
	wood.species_id = "DRG_001"
	wood.element = "wood"
	wood.age = DragonState.Age.ADULT
	Session.state.dragons.append(wood)
	var battle := BattleState.new()
	battle.stage_id = "PVE_001"
	battle.team = [wood.id]
	var portrait := BattleState.Portrait.new()
	portrait.species_id = wood.species_id
	portrait.element = wood.element
	portrait.age = wood.age
	battle.portraits[wood.id] = portrait
	return BattleArena.new(BattleReplay.new(battle))


## Giữ nguyên cả xương lẫn bước nhào của diễn viên trong lúc chụp.
static func _pose(actor: BattleActor, clip: StringName) -> float:
	var at: float = 0.0
	# Tư thế trước bị dừng giữa chừng nên cờ ra đòn chưa kịp tắt.
	actor._striking = false
	match clip:
		&"idle":
			actor._dragon.play(clip)
		&"attack":
			actor.strike(0.5, 0.45)
			at = 0.5
		&"hit":
			actor.flinch(0.3)
			at = 0.3 * 0.35
		&"defeat":
			actor.fall()
			at = actor._dragon.duration(clip)
	if actor._motion != null and actor._motion.is_valid():
		actor._motion.pause()
		actor._motion.custom_step(at)
	return at


func _capture() -> Image:
	for frame: int in 3:
		await get_tree().process_frame
		await RenderingServer.frame_post_draw
	return get_viewport().get_texture().get_image()


## Hai ảnh tắt viền phải giống nhau để loại trừ chuyển động hoặc nhiễu.
static func _compare(clip: StringName, normal: Image, control: Image, repeat: Image) -> bool:
	if control.get_size() != normal.get_size() or control.get_size() != repeat.get_size():
		printerr("Cửa sổ đổi kích thước khi thử ", clip)
		return false
	var count: int = 0
	var peak: int = 0
	var noise: int = 0
	for y: int in normal.get_height():
		for x: int in int(normal.get_width() * 0.5):
			var a: Color = normal.get_pixel(x, y)
			var b: Color = control.get_pixel(x, y)
			if b != repeat.get_pixel(x, y):
				noise += 1
			var delta: int = maxi(a.r8 - b.r8, maxi(a.g8 - b.g8, a.b8 - b.b8))
			if delta >= 2:
				count += 1
				peak = maxi(peak, delta)
	print("%s  brighter=%d  max=%d  noise=%d" % [clip, count, peak, noise])
	return count > 0 and noise == 0


func _fail(message: String) -> void:
	printerr(message)
	get_tree().quit(1)

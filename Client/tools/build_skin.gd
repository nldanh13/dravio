extends SceneTree
## Sinh vân gỗ của khung cửa sổ. Chạy: godot --headless --path <thư mục client> -s res://tools/build_skin.gd rồi --import.

const OUT: String = "res://assets/skins/dravio_v2/wood.grain.png"
const SIZE: Vector2i = Vector2i(1024, 128)


## Thớ chạy ngang, uốn nhẹ; trong suốt trừ thớ sẫm và thớ sáng.
func _initialize() -> void:
	var streak: FastNoiseLite = FastNoiseLite.new()
	streak.seed = 7
	streak.frequency = 0.07
	streak.fractal_octaves = 3
	var bend: FastNoiseLite = FastNoiseLite.new()
	bend.seed = 21
	bend.frequency = 0.004
	var picture: Image = Image.create_empty(SIZE.x, SIZE.y, false, Image.FORMAT_RGBA8)
	for y: int in SIZE.y:
		for x: int in SIZE.x:
			var level: float = streak.get_noise_2d(x * 0.02, y + bend.get_noise_2d(x, y * 2.0) * 22.0)
			var ink: Color = Color("4d2c10") if level < 0.0 else Color("ffe2ad")
			picture.set_pixel(x, y, Color(ink, smoothstep(0.06, 0.5, absf(level)) * (0.26 if level < 0.0 else 0.2)))
	var error: Error = picture.save_png(OUT)
	print("skin: ", error_string(error))
	quit(0 if error == OK else 1)

class_name StageNode
extends Button
## Một ải trên bản đồ: mặt bệ đá tròn nhìn nghiêng, số ở giữa. Ải kế tiếp màu mật ong và có cờ; trùm to hơn, viền đỏ,
## đội vương miện; ải chưa mở là mặt đá xám, chìm vào tranh.

const AREA: Vector2 = Vector2(80, 68)
## Bệ trong tranh nhìn chếch từ trên xuống nên hình tròn dẹt chừng này.
const TILT: float = 0.68
const STONE: Color = Color("e4dac6")

var _number: String
var _won: bool
var _next: bool
var _boss: bool
var _locked: bool


func _init(stage: PveCatalog.Stage, state: IslandState, chosen: bool, action: Callable) -> void:
	_won = state.pve.first_wins.has(stage.id)
	_locked = not PveRules.is_unlocked(stage, state)
	_next = PveRules.next_stage(state) == stage and not _won
	_boss = not stage.boss_phases.is_empty()
	_number = str(stage.number)
	name = "Stage" + _number
	theme_type_variation = "GhostButton"
	toggle_mode = true
	set_pressed_no_signal(chosen)
	custom_minimum_size = AREA
	size = custom_minimum_size
	accessibility_name = stage.title()
	pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.TAP)
		action.call(stage))


func _draw() -> void:
	var middle: Vector2 = size / 2 + Vector2(0, 2)
	var radius: float = 36.0 if _boss else 32.0
	var rim: Color = Palette.DANGER if _boss else Palette.WOOD
	var face: Color = Palette.MOSS if _won else Palette.HONEY if _next else Palette.CARD
	var ink: Color = Palette.TEXT_SCENE if _won else Palette.TEXT
	if _locked:
		rim = Palette.DANGER.lerp(STONE, 0.5) if _boss else STONE.darkened(0.32)
		face = STONE
		ink = Palette.TEXT_SOFT
	if button_pressed:
		_disc(middle + Vector2(0, 2), radius + 8, Palette.TEXT)
		_disc(middle + Vector2(0, 2), radius + 6, Color.WHITE)
	_disc(middle + Vector2(0, 4), radius, rim.darkened(0.35))
	_disc(middle, radius, rim)
	_disc(middle, radius - 4, face.darkened(0.08))
	_disc(middle - Vector2(0, 1), radius - 6, face.lightened(0.12))
	var font_size: int = 24 if _locked else 28
	draw_string(get_theme_font("font"), Vector2(0, middle.y + font_size * 0.36), _number, HORIZONTAL_ALIGNMENT_CENTER, size.x, font_size, ink)
	var top: Vector2 = middle - Vector2(0, radius * TILT)
	if _boss:
		_crown(top + Vector2(0, 2), Palette.HONEY if not _locked else STONE.lightened(0.3))
	elif _next:
		_flag(top)
	# Dấu tích để nhận ra ải đã thắng mà không cần nhìn màu.
	if _won:
		var mark: Vector2 = middle + Vector2(radius * 0.8, radius * 0.45)
		draw_circle(mark, 11, Palette.CARD, true, -1.0, true)
		draw_polyline(PackedVector2Array([mark + Vector2(-5, 0), mark + Vector2(-1, 4), mark + Vector2(6, -4)]), Palette.SUCCESS_TEXT, 3.5, true)


func _disc(at: Vector2, radius: float, color: Color) -> void:
	draw_set_transform(at, 0.0, Vector2(1.0, TILT))
	draw_circle(Vector2.ZERO, radius, color, true, -1.0, true)
	draw_set_transform(Vector2.ZERO)


func _crown(foot: Vector2, color: Color) -> void:
	_solid([foot + Vector2(-13, 3), foot + Vector2(-15, -9), foot + Vector2(-7, -4), foot + Vector2(0, -13), foot + Vector2(7, -4), foot + Vector2(15, -9), foot + Vector2(13, 3)], color.darkened(0.4))
	_solid([foot + Vector2(-11, 1), foot + Vector2(-12, -5), foot + Vector2(-6, -1), foot + Vector2(0, -9), foot + Vector2(6, -1), foot + Vector2(12, -5), foot + Vector2(11, 1)], color)


func _flag(foot: Vector2) -> void:
	draw_line(foot + Vector2(0, 2), foot - Vector2(0, 12), Palette.WOOD_DARK, 3.0, true)
	_solid([foot - Vector2(0, 13), foot + Vector2(17, -8), foot - Vector2(0, 2)], Palette.DANGER)


func _solid(shape: PackedVector2Array, color: Color) -> void:
	draw_colored_polygon(shape, color)
	shape.append(shape[0])
	draw_polyline(shape, color, 1.2, true)

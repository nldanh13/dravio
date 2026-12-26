class_name StageNode
extends Button
## Một ải trên bản đồ: phiến tròn, số ở giữa. Ải kế tiếp màu mật ong và có cờ; trùm to hơn, viền đỏ, đội vương miện;
## ải chưa mở là phiến đá nhỏ, chìm hơn hẳn nên không cần thêm dấu khóa.

const SIZE: float = 80.0
const STONE: Color = Color("d9cdb8")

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
	custom_minimum_size = Vector2(SIZE, SIZE)
	size = custom_minimum_size
	accessibility_name = stage.title()
	pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.TAP)
		action.call(stage))


func _draw() -> void:
	var middle: Vector2 = size / 2
	var radius: float = (34.0 if _boss else 30.0) if not _locked else 30.0 if _boss else 24.0
	if button_pressed:
		draw_circle(middle, radius + 4, Palette.TEXT, true, -1.0, true)
		draw_circle(middle, radius + 2, Palette.CARD, true, -1.0, true)
	var rim: Color = Palette.DANGER if _boss else Palette.WOOD
	var face: Color = Palette.MOSS if _won else Palette.HONEY if _next else Palette.CARD
	var ink: Color = Palette.TEXT_SCENE if _won else Palette.TEXT
	if _locked:
		rim = Palette.DANGER.lerp(STONE, 0.55) if _boss else STONE.darkened(0.25)
		face = STONE
		ink = Palette.TEXT_SOFT
	draw_circle(middle + Vector2(0, 4), radius, rim.darkened(0.35), true, -1.0, true)
	draw_circle(middle, radius, rim, true, -1.0, true)
	draw_circle(middle, radius - 4, face.darkened(0.08), true, -1.0, true)
	draw_circle(middle - Vector2(0, 2), radius - 6, face.lightened(0.12), true, -1.0, true)
	var font_size: int = 22 if _locked else 28
	var font: Font = get_theme_font("font")
	draw_string(font, Vector2(0, middle.y + font_size * 0.36), _number, HORIZONTAL_ALIGNMENT_CENTER, size.x, font_size, ink)
	if _boss:
		_crown(middle - Vector2(0, radius - 3), Palette.HONEY if not _locked else STONE.lightened(0.3))
	elif _next:
		_flag(middle - Vector2(0, radius - 4))
	# Dấu tích để nhận ra ải đã thắng mà không cần nhìn màu.
	if _won:
		var spot: Vector2 = middle + Vector2.ONE * radius * 0.72
		draw_circle(spot, 11, Palette.CARD, true, -1.0, true)
		draw_polyline(PackedVector2Array([spot + Vector2(-5, 0), spot + Vector2(-1, 4), spot + Vector2(6, -4)]), Palette.SUCCESS_TEXT, 3.5, true)


func _crown(foot: Vector2, color: Color) -> void:
	IsleArt.solid(self, [foot + Vector2(-13, 3), foot + Vector2(-15, -9), foot + Vector2(-7, -4), foot + Vector2(0, -13), foot + Vector2(7, -4), foot + Vector2(15, -9), foot + Vector2(13, 3)], color.darkened(0.4))
	IsleArt.solid(self, [foot + Vector2(-11, 1), foot + Vector2(-12, -5), foot + Vector2(-6, -1), foot + Vector2(0, -9), foot + Vector2(6, -1), foot + Vector2(12, -5), foot + Vector2(11, 1)], color)


func _flag(foot: Vector2) -> void:
	draw_line(foot + Vector2(0, 2), foot - Vector2(0, 12), Palette.WOOD_DARK, 3.0, true)
	IsleArt.solid(self, [foot - Vector2(0, 13), foot + Vector2(17, -8), foot - Vector2(0, 2)], Palette.DANGER)

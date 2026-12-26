class_name StageNode
extends Button
## Một ải trên bản đồ: tròn, số ở giữa. Trùm to hơn và có viền đỏ; ải kế tiếp màu mật ong.

const SIZE: float = 80.0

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
	var radius: float = 37.0 if _boss else 32.0
	if button_pressed:
		draw_circle(middle, radius + 5, Palette.TEXT, true, -1.0, true)
		draw_circle(middle, radius + 2, Palette.PANEL, true, -1.0, true)
	draw_circle(middle + Vector2(0, 3), radius, Palette.WOOD_DARK if not _locked else Palette.WOOD, true, -1.0, true)
	var rim: Color = Palette.DANGER if _boss and not _locked else Palette.WOOD
	draw_circle(middle, radius, rim, true, -1.0, true)
	draw_circle(middle, radius - (6 if _boss else 4), Palette.MOSS if _won else Palette.HONEY if _next else Palette.PLANK if _locked else Palette.PANEL, true, -1.0, true)
	var font: Font = get_theme_font("font")
	var ink: Color = Palette.TEXT_FAINT if _locked else Palette.TEXT_SCENE if _won else Palette.TEXT
	draw_string(font, Vector2(0, middle.y + 11), _number, HORIZONTAL_ALIGNMENT_CENTER, size.x, 30, ink)
	# Dấu ở góc để phân biệt đã thắng và chưa mở mà không cần nhìn màu.
	if _won or _locked:
		var spot: Vector2 = middle + Vector2(radius * 0.72, radius * 0.72)
		draw_circle(spot, 13, Palette.PANEL, true, -1.0, true)
		if _won:
			draw_polyline(PackedVector2Array([spot + Vector2(-6, 0), spot + Vector2(-1, 5), spot + Vector2(7, -5)]), Palette.SUCCESS_TEXT, 4.0, true)
		else:
			draw_arc(spot + Vector2(0, -2), 4.0, PI, TAU, 12, Palette.TEXT_FAINT, 2.5, true)
			draw_rect(Rect2(spot + Vector2(-6, -2), Vector2(12, 9)), Palette.TEXT_FAINT)

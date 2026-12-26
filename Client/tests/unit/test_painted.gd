extends TestCase
## Nền vẽ bằng nét của theme và huy hiệu tiêu đề.


func test_every_named_crest_has_a_picture() -> void:
	for key: String in Crest.HUD:
		check(Art.hud(Crest.HUD[key]) != null, "no picture for " + key)
		check(I18n.t(key) != key, "no such title: " + key)
	for key: String in Crest.GLYPHS:
		check(Crest.GLYPHS[key] == "heart" or Art.clay(Crest.GLYPHS[key]) != null, "no picture for " + key)
		check(I18n.t(key) != key, "no such title: " + key)
	check(Crest.of("ui.nothing") == null, "an unknown screen has no crest")


func test_outline_stays_inside_its_box() -> void:
	var box: Rect2 = Rect2(10, 20, 60, 24)
	for by: float in [0.0, 8.0, 100.0]:
		var shape: PackedVector2Array = PaintedBox.outline(box, by)
		check(shape.size() >= 4, "a shape needs corners")
		for point: Vector2 in shape:
			check(box.grow(0.01).has_point(point), "%s left the box at radius %.0f" % [point, by])
		check(not Geometry2D.triangulate_polygon(shape).is_empty(), "the shape cannot be filled at radius %.0f" % by)


func test_the_plain_copy_keeps_the_room_for_text() -> void:
	var theme: Theme = ThemeDB.get_project_theme()
	for type: String in ["Button", "PrimaryButton", "TabButton", "CardPanel", "ScreenPanel", "WindowPanel", "HeaderPanel", "ChipPanel"]:
		var painted: PaintedBox = theme.get_stylebox("panel" if type.ends_with("Panel") else "normal", type)
		equal(painted.plain().get_minimum_size(), painted.get_minimum_size(), type)


func test_a_dyed_bar_leaves_the_theme_alone() -> void:
	var fill: PaintedBox = ThemeDB.get_project_theme().get_stylebox("fill", "ProgressBar")
	var before: Color = fill.top
	var red: PaintedBox = fill.dyed(Palette.DANGER)
	check(red.top != before and fill.top == before, "the shared bar changed colour")
	equal(red.get_minimum_size(), fill.get_minimum_size())

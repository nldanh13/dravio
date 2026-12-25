extends TestCase
## Chữ xuống dòng không bẻ đôi một từ dài.


func test_a_long_word_shrinks_the_text() -> void:
	var text: Label = UiKit.paragraph("Enhancement Stone")
	Session.add_child(text)
	# Vừa vào cây thì nhãn rộng 1 px và đã co, nên lấy cỡ gốc mà nó nhớ.
	var full: int = text.get_meta(UiKit.FULL_SIZE)
	var wide: float = text.get_theme_font("font").get_string_size("Enhancement", HORIZONTAL_ALIGNMENT_LEFT, -1, full).x
	text.size = Vector2(wide + 10, 200)
	UiKit.fit_words(text)
	equal(text.get_theme_font_size("font_size"), full, "it fits")
	text.size = Vector2(wide * 0.85, 200)
	UiKit.fit_words(text)
	var small: int = text.get_theme_font_size("font_size")
	check(small < full, "smaller")
	check(text.get_theme_font("font").get_string_size("Enhancement", HORIZONTAL_ALIGNMENT_LEFT, -1, small).x <= text.size.x + 1.0, "the word fits now")
	text.size = Vector2(wide * 0.2, 200)
	UiKit.fit_words(text)
	equal(text.get_theme_font_size("font_size"), ceili(full * UiKit.SMALLEST_FIT), "never unreadable")
	text.size = Vector2(wide + 10, 200)
	UiKit.fit_words(text)
	equal(text.get_theme_font_size("font_size"), full, "back to full size when there is room")
	text.free()

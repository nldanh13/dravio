extends TestCase
## Màn khởi động: thanh tải chỉ tiến, mẹo nào cũng có chữ và đủ ngắn.


func test_bar_never_goes_back() -> void:
	var boot: BootProgress = BootProgress.new()
	equal(boot.share, 0.2)
	boot.reach(0.6, "data")
	boot.reach(0.4, "connect")
	equal(boot.share, 0.6, "a second try keeps the bar where it was")
	boot.reach(1.0, "island")
	equal(boot.share, 1.0)
	boot.free()


func test_tips_have_text() -> void:
	for id: String in BootProgress.TIPS:
		var text: String = I18n.t("ui.boot.tip." + id)
		check(text != "ui.boot.tip." + id, "tip %s has text" % id)
		check(text.length() <= 80, "tip %s fits in 80 characters" % id)


## Thanh và logo đi theo tranh, nên phải nằm trọn trong màn ở mọi tỉ lệ từ máy tính bảng tới điện thoại dài.
func test_picture_covers_and_keeps_its_parts() -> void:
	for area: Vector2 in [Vector2(1280, 960), Vector2(1280, 720), Vector2(1600, 720), Vector2(1680, 720)] as Array[Vector2]:
		var view: Rect2 = Rect2(Vector2.ZERO, area)
		check(BootPicture.place(Rect2(Vector2.ZERO, BootPicture.FRAME), area).grow(0.01).encloses(view), "the picture covers %s" % area)
		check(view.encloses(BootPicture.place(BootPicture.LOGO, area)), "the logo fits in %s" % area)
		var left: float = (BootPicture.FRAME.x - BootBar.LENGTH) * 0.5
		check(view.encloses(BootPicture.place(Rect2(left, BootProgress.BAR_TOP, BootBar.LENGTH, BootBar.HEIGHT), area)), "the bar fits in %s" % area)

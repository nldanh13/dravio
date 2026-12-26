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

extends TestCase
## Ảnh giao diện nạp một lần rồi giữ lại.


func test_pictures_stay_loaded() -> void:
	var path: String = Art.SKIN + "portrait.species.DRG_001.png"
	check(Art.species("DRG_001") != null, "the portrait exists")
	# Không nơi nào khác giữ ảnh này; ảnh bị bỏ thì ResourceLoader không còn nhớ nó.
	check(ResourceLoader.has_cached(path), "nobody shows it, yet it is still in memory")
	check(Art.species("DRG_001") == Art.species("DRG_001"), "the same picture every time")
	equal(Art.species("NOBODY"), null)


func test_early_pictures_exist() -> void:
	for path: String in Art._early():
		check(ResourceLoader.exists(path), path)

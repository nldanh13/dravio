extends TestCase
## Khi nào dùng vệt bóng mờ thay cho bóng nắng.


func test_weak_phones_always_and_middling_ones_with_a_big_herd() -> void:
	check(SoftShades.needed("low", 1, false), "The low level draws no sun shadows, so dragons need a soft one")
	check(not SoftShades.needed("medium", SoftShades.FEW, false), "A small herd keeps its real shadows")
	check(SoftShades.needed("medium", SoftShades.FEW + 1, false), "A big herd is too heavy for real shadows")
	check(not SoftShades.needed("high", 40, false), "A strong phone always draws real shadows")
	check(SoftShades.needed("high", 1, true), "A software renderer draws no sun shadows")


func test_shade_is_as_long_as_the_dragon() -> void:
	var small: DragonModel = DragonModel.new("DRG_001", DragonState.Age.BABY)
	var big: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT)
	check(SoftShades.footprint(small).y < SoftShades.footprint(big).y, "A baby should have a smaller shade")
	check(SoftShades.footprint(big).x < SoftShades.footprint(big).y, "A dragon is longer than it is wide")
	small.free()
	big.free()

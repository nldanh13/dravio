extends RefCounted
## Hình dáng và màu của 30 loài, theo ảnh chân dung trong assets/skins và anatomy của dragon_profiles.json.
## Thêm loài hoặc đổi màu chỉ sửa bảng này rồi chạy tools/build_models.gd.

enum Rig { FOREST, WINGED, HEAVY, SERPENT, FEATHERED, AQUATIC }
enum Horn { ANTLER, BULL, CURL, MUSHROOM, CRYSTAL, NONE }
enum Tail { LEAF, MOSS, FERN, BULB, ROOTS, FLAME, TUFT, BOLT, FAN, FORK, ROCK, GEMS, LAVA, FLAT, ICE, FIN, CURL, STAR, MOON, FEATHERS, TWIN_FIN }
## Dọc sống lưng: vảy lá, gai, phiến đá, tinh thể, vây.
enum Back { LEAVES, SPIKES, PLATES, GEMS, FIN }
enum Mark { NONE, SPOTS, BOLT, GEMS, LAVA, STARS, SWIRL }

class Spec extends RefCounted:
	var rig: Rig
	var skin: Color
	var belly: Color
	var horn: Horn
	var horn_color: Color
	var tail: Tail
	var accent: Color
	var back: Back
	var mark: Mark
	var mark_color: Color
	## Màng cánh, lông cánh hoặc vây.
	var wing: Color
	## Độ mập thân, độ dày chân, cỡ đầu.
	var girth: float = 1.0
	var leg: float = 1.0
	var head: float = 1.0
	var beak: bool = false
	var leafy: bool = false

	func _init(p_rig: Rig, colors: String, p_horn: Horn, p_tail: Tail, p_back: Back, p_mark: Mark = Mark.NONE, shape: Vector3 = Vector3.ONE) -> void:
		var list: PackedStringArray = colors.split(" ")
		rig = p_rig
		skin = Color(list[0])
		belly = Color(list[1])
		horn_color = Color(list[2])
		accent = Color(list[3])
		mark_color = Color(list[4])
		wing = Color(list[5])
		horn = p_horn
		tail = p_tail
		back = p_back
		mark = p_mark
		girth = shape.x
		leg = shape.y
		head = shape.z


## Thứ tự màu: da, bụng, sừng, điểm nhấn, hoa văn, cánh hoặc tai.
static func of(id: String) -> Spec:
	var spec: Spec
	match id:
		"DRG_001":
			spec = Spec.new(Rig.FOREST, "7db653 e3e6a2 a9744a 9bd455 c9e58d f0c8a0", Horn.ANTLER, Tail.LEAF, Back.LEAVES, Mark.SPOTS)
			spec.leafy = true
		"DRG_002": spec = Spec.new(Rig.FOREST, "6b9a4e d9dca0 9c7350 88b04a a8c878 e0c49c", Horn.ANTLER, Tail.MOSS, Back.LEAVES, Mark.SPOTS, Vector3(1.08, 1.05, 1.0))
		"DRG_003": spec = Spec.new(Rig.FOREST, "45ae7c c8eebc 86824a 7fdca0 92e0b2 e2d9a4", Horn.CURL, Tail.FERN, Back.LEAVES, Mark.SPOTS, Vector3(0.92, 0.88, 1.0))
		"DRG_004": spec = Spec.new(Rig.FOREST, "a07cc4 ecd0e2 ee7f9c f0a3bf d9b6e8 f3bfd4", Horn.MUSHROOM, Tail.BULB, Back.SPIKES, Mark.SPOTS, Vector3(1.05, 1.05, 1.06))
		"DRG_005":
			spec = Spec.new(Rig.FOREST, "93704c b3cc74 7d5b3a 80b34c 7aa648 a5c768", Horn.ANTLER, Tail.ROOTS, Back.LEAVES, Mark.NONE, Vector3(1.12, 1.15, 1.0))
			spec.leafy = true
		"DRG_006": spec = Spec.new(Rig.WINGED, "e2523b f9ca80 a96c45 b93a2d f08a55 f29a62", Horn.BULL, Tail.FLAME, Back.SPIKES, Mark.SPOTS, Vector3(1.06, 1, 1))
		"DRG_007": spec = Spec.new(Rig.WINGED, "93c1ea f8f0dc f5ebd4 f3ead6 d8ecf8 ebebdf", Horn.BULL, Tail.TUFT, Back.SPIKES, Mark.SPOTS)
		"DRG_008": spec = Spec.new(Rig.WINGED, "4c62b0 f3d25c f4d04a 35468a ffd94a f3cf55", Horn.ANTLER, Tail.BOLT, Back.SPIKES, Mark.BOLT, Vector3(0.95, 0.95, 1))
		"DRG_009": spec = Spec.new(Rig.WINGED, "f2a34c fce4b4 f5cb70 f8bb4c fcd595 f6b377", Horn.BULL, Tail.FAN, Back.SPIKES, Mark.SPOTS)
		"DRG_010": spec = Spec.new(Rig.WINGED, "634c7e cfa2cc d6a8d2 b27fb4 b995c8 bd8bbc", Horn.ANTLER, Tail.FORK, Back.SPIKES, Mark.SWIRL)
		"DRG_011": spec = Spec.new(Rig.HEAVY, "989083 dfd2b0 b3a897 b7ac9b c8bca4 d0ab8d", Horn.BULL, Tail.ROCK, Back.PLATES)
		"DRG_012": spec = Spec.new(Rig.HEAVY, "8a7764 b0cfa4 a58c6e 9a866f 62d6b0 c9a486", Horn.BULL, Tail.GEMS, Back.GEMS, Mark.GEMS)
		"DRG_013": spec = Spec.new(Rig.HEAVY, "554848 f27a3e 6a5a56 66544f ff8a3c b5553a", Horn.ANTLER, Tail.LAVA, Back.PLATES, Mark.LAVA)
		"DRG_014": spec = Spec.new(Rig.HEAVY, "daae63 f4e0b0 c49355 e9c98a f0d69c e8b98a", Horn.BULL, Tail.FLAT, Back.PLATES, Mark.NONE, Vector3(1.04, 0.95, 1))
		"DRG_015": spec = Spec.new(Rig.HEAVY, "80b3d6 e8f5fb c9edfb c4e8f8 dff4fc b8d6ea", Horn.CRYSTAL, Tail.ICE, Back.GEMS)
		"DRG_016": spec = Spec.new(Rig.SERPENT, "2fa6b8 c6ecdd f2ead2 7fd4d2 a4e2dc 8fe0d8", Horn.ANTLER, Tail.FIN, Back.FIN)
		"DRG_017": spec = Spec.new(Rig.SERPENT, "7cc2b8 daf2e9 e9eedb a9dfd6 c9ece4 b9e4dc", Horn.BULL, Tail.CURL, Back.FIN, Mark.SWIRL)
		"DRG_018": spec = Spec.new(Rig.SERPENT, "6a5fb8 c3b0ec d6b9f2 a78fe6 ffe08a c0a4ea", Horn.ANTLER, Tail.STAR, Back.SPIKES, Mark.STARS)
		"DRG_019": spec = Spec.new(Rig.SERPENT, "adb6de f7eaca e8cc79 ecd690 f4e6c0 d9dcf0", Horn.ANTLER, Tail.MOON, Back.SPIKES)
		"DRG_020": spec = Spec.new(Rig.SERPENT, "54475f bb77a5 bb6f9e a8598c c886b4 c07aa6", Horn.ANTLER, Tail.LEAF, Back.SPIKES, Mark.SWIRL)
		"DRG_021": spec = Spec.new(Rig.FEATHERED, "62bd92 e1f0be f3ead0 8bd6ac a7dfbd 4fa583", Horn.BULL, Tail.FEATHERS, Back.LEAVES)
		"DRG_022":
			spec = Spec.new(Rig.FEATHERED, "eef4fa ffffff 8fbbe0 ffffff a9cbe8 a8cbe8", Horn.BULL, Tail.TUFT, Back.LEAVES, Mark.SPOTS, Vector3(1.12, 1, 1.02))
			spec.beak = true
		"DRG_023":
			spec = Spec.new(Rig.FEATHERED, "eecd66 f9eab6 e3ad3e 8f8bbf 8f8bbf 625f9c", Horn.ANTLER, Tail.FORK, Back.LEAVES, Mark.NONE, Vector3(0.94, 1.1, 1))
			spec.beak = true
		"DRG_024":
			spec = Spec.new(Rig.FEATHERED, "f3b84a fde5a2 f6c94e fad05c fde08a f6cf70", Horn.NONE, Tail.FAN, Back.LEAVES, Mark.NONE, Vector3(1.1, 1, 1))
			spec.beak = true
		"DRG_025": spec = Spec.new(Rig.FEATHERED, "adbcd0 edf2f7 cdd8e4 d8e1ec e4ebf3 90a3bc", Horn.BULL, Tail.TUFT, Back.LEAVES, Mark.SWIRL, Vector3(0.94, 0.95, 1))
		"DRG_026": spec = Spec.new(Rig.AQUATIC, "4b8acd a2e4ec 4bc5c9 3fb0c4 8fd6ea 79d6e2", Horn.BULL, Tail.FIN, Back.FIN)
		"DRG_027": spec = Spec.new(Rig.AQUATIC, "ef8277 8fd6c4 f4a98f 5fc4ae 6cc9b5 6fcab6", Horn.ANTLER, Tail.FAN, Back.FIN, Mark.SPOTS, Vector3(1.06, 1, 1))
		"DRG_028": spec = Spec.new(Rig.AQUATIC, "318cb0 ddf3f1 cdeeec 8cd3dd a5dfe6 98d9e2", Horn.ANTLER, Tail.TWIN_FIN, Back.FIN)
		"DRG_029": spec = Spec.new(Rig.AQUATIC, "88c3e4 f0fafd c4e9f6 bfe5f4 e6f6fc c6e8f6", Horn.CRYSTAL, Tail.FIN, Back.FIN, Mark.NONE, Vector3(1.06, 1, 1))
		"DRG_030": spec = Spec.new(Rig.AQUATIC, "354d7c 5fd0dc 43ccda 3a9fc0 4fd6e4 45b8d0", Horn.BULL, Tail.FORK, Back.FIN, Mark.SWIRL, Vector3(1, 0.95, 1))
	return spec

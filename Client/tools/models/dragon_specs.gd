extends RefCounted
## Nét riêng của 30 loài: màu theo dragon_profiles.json, hình khối theo anatomy ở đó và bảng "chống một khuôn" trong AI-ART-GUIDE.md §4.
## Thêm loài, đổi màu hoặc đổi nét chỉ sửa bảng này rồi chạy tools/build_models.gd. Nét mới thì vẽ trong dragon_features.gd.

enum Rig { FOREST, WINGED, HEAVY, SERPENT, FEATHERED, AQUATIC }
enum Horn { NONE, ANTLER, NUB, CURL, MUSHROOM, GREAT, SWEPT, BOLT, TALL, DOWN, NOSE, SHARD, STUB, FLAT, CRYSTAL, CREST, SWIRL, MOON, CROWN, PLUMES, BRISTLES, VEIL, FIN, CORAL, BACK }
enum Tail { LEAF, MOSS, FERN, BULB, ROOTS, FLAME, TUFT, BOLT, FAN, FORK, ROCK, GEMS, LAVA, FLAT, ICE, FIN, CURL, RIBBON, MOON, SPEAR, FEATHERS, PUFF, SWALLOW, PEACOCK, VEIL, PADDLE, ROUND_FIN, TWIN_FIN, ICE_FIN }
enum Back { NONE, LEAVES, FRONDS, SPIKES, COBBLES, STRATA, FIN, RIBBON }
enum Ear { NONE, LEAF, DROOP, SWEPT, LONG, TUFT, FAN, DROP }
enum Mark { NONE, SPOTS, BOLT, LAVA, STARS, RINGS, GLOW }
enum Wing { RAGGED, CLOUD, NARROW, GRACE, BAT, FEATHER, DROOP }
## Khối chỉ một loài có.
enum Extra { MANE, GILLS, BARK, BEARD, FLAME_CREST, CLOUD, PAULDRONS, HALO, MOSS, SHARDS, CALDERA, PEAKS, WHISKERS, TASSELS, HOOD, RUFF, OWL, SUN, CORAL, SURF, TUSKS, LANTERN }

class Spec extends RefCounted:
	var rig: Rig
	var skin: Color
	var belly: Color
	var horn_color: Color
	var accent: Color
	var mark_color: Color
	## Màng cánh, lông cánh, vây hoặc lòng tai.
	var wing: Color
	var eye: Color
	var horn: Horn
	var tail: Tail
	var back: Back
	var ear: Ear
	var mark: Mark = Mark.NONE
	var wings: Wing = Wing.FEATHER
	var extras: Array[Extra] = []
	## Độ mập thân, độ dày chân, cỡ đầu.
	var girth: float = 1.0
	var leg: float = 1.0
	var head: float = 1.0
	## Mí trên che bao nhiêu phần mắt, và xếch bao nhiêu.
	var brow: float = 0.0
	var slant: float = 0.0
	var beak: bool = false
	## Má hồng chỉ hợp loài màu ấm.
	var blush: bool = false
	## Ô lưới da thưa hơn để nhường tam giác cho nét riêng.
	var cell: float = 1.0

	func _init(p_rig: Rig, colors: String, p_horn: Horn, p_tail: Tail, p_back: Back, p_ear: Ear, shape: Vector3 = Vector3.ONE, p_extras: Array[Extra] = []) -> void:
		var list: PackedStringArray = colors.split(" ")
		rig = p_rig
		skin = Color(list[0])
		belly = Color(list[1])
		horn_color = Color(list[2])
		accent = Color(list[3])
		mark_color = Color(list[4])
		wing = Color(list[5])
		eye = Color(list[6])
		horn = p_horn
		tail = p_tail
		back = p_back
		ear = p_ear
		girth = shape.x
		leg = shape.y
		head = shape.z
		extras = p_extras


## Thứ tự màu: da, bụng, sừng, điểm nhấn, hoa văn, cánh hoặc tai, mắt.
static func of(id: String) -> Spec:
	var spec: Spec
	match id:
		"DRG_001":
			spec = Spec.new(Rig.FOREST, "6b9e52 abc76e 8a5f3c 7fb455 b7d488 c9a06e c4822c", Horn.ANTLER, Tail.LEAF, Back.LEAVES, Ear.LEAF, Vector3(1, 1, 1), [])
			spec.mark = Mark.SPOTS
			spec.blush = true
		"DRG_002":
			spec = Spec.new(Rig.FOREST, "4b7444 b7c990 6f8a4c 7f9f56 dfe6bd 5f8650 7f8f3a", Horn.NUB, Tail.MOSS, Back.NONE, Ear.DROOP, Vector3(1.1, 1.05, 1), [Extra.MANE])
			spec.cell = 1.06
			spec.blush = true
			spec.brow = 0.3
		"DRG_003":
			spec = Spec.new(Rig.FOREST, "3c8b65 9ed6ae 5f8f4a 6fbf88 86cda0 9ed6ae a9b83a", Horn.CURL, Tail.FERN, Back.FRONDS, Ear.LEAF, Vector3(0.86, 0.80, 0.96), [])
			spec.blush = true
		"DRG_004":
			spec = Spec.new(Rig.FOREST, "856b9e e3b6cc d58fae e3b6cc d9b6e8 e3b6cc 7d5fb0", Horn.MUSHROOM, Tail.BULB, Back.NONE, Ear.NONE, Vector3(1.06, 1.05, 1.05), [Extra.GILLS])
			spec.mark = Mark.SPOTS
			spec.blush = true
			spec.brow = 0.3
			spec.cell = 1.08
		"DRG_005":
			spec = Spec.new(Rig.FOREST, "6d6040 a08f62 5b4a30 7ea65c 7ea65c 7ea65c b98a2e", Horn.GREAT, Tail.ROOTS, Back.NONE, Ear.LEAF, Vector3(1.14, 1.2, 1.0), [Extra.BARK, Extra.BEARD])
			spec.blush = true
			spec.brow = 0.3
			spec.cell = 1.08
		"DRG_006":
			spec = Spec.new(Rig.WINGED, "c84e38 f8b060 6e3b2c a83a2a f08a45 f0984e e07818", Horn.SWEPT, Tail.FLAME, Back.SPIKES, Ear.LEAF, Vector3(1.08, 1, 1), [Extra.FLAME_CREST])
			spec.blush = true
			spec.wings = Wing.RAGGED
			spec.slant = 0.5
			spec.brow = 0.26
		"DRG_007":
			spec = Spec.new(Rig.WINGED, "b6cadf f3f0df e9e2cc f3f0df f3f0df e4ebf0 3f7fae", Horn.NUB, Tail.TUFT, Back.NONE, Ear.LEAF, Vector3(1.05, 1, 1.02), [Extra.CLOUD])
			spec.wings = Wing.CLOUD
			spec.brow = 0.15
		"DRG_008":
			spec = Spec.new(Rig.WINGED, "4f649c f0d04b f0d04b 3b4d80 f0d04b f0d04b e3b21e", Horn.BOLT, Tail.BOLT, Back.SPIKES, Ear.SWEPT, Vector3(0.9, 0.88, 0.94), [Extra.PAULDRONS])
			spec.mark = Mark.BOLT
			spec.wings = Wing.NARROW
			spec.slant = 0.5
			spec.brow = 0.24
		"DRG_009":
			spec = Spec.new(Rig.WINGED, "d8a46d f7d6ad f3cf7e eebd62 fbe0a8 f3c48c d9b24a", Horn.TALL, Tail.FAN, Back.NONE, Ear.LEAF, Vector3(0.98, 1.02, 0.98), [Extra.HALO])
			spec.blush = true
			spec.wings = Wing.GRACE
		"DRG_010":
			spec = Spec.new(Rig.WINGED, "514668 b58cb5 8d6f9c 7a5f90 a98ac0 b58cb5 a9b3c2", Horn.DOWN, Tail.FORK, Back.NONE, Ear.LONG, Vector3(0.98, 1, 1), [])
			spec.wings = Wing.BAT
			spec.brow = 0.34
		"DRG_011":
			spec = Spec.new(Rig.HEAVY, "817c73 c8bca4 a79c88 9b958a 7f9158 b4aa96 7a5230", Horn.NOSE, Tail.ROCK, Back.COBBLES, Ear.LEAF, Vector3(1.04, 1.08, 1), [Extra.MOSS])
			spec.blush = true
		"DRG_012":
			spec = Spec.new(Rig.HEAVY, "74675a b3a68e 9ebca0 9ebca0 9ebca0 8f8070 4f9f86", Horn.SHARD, Tail.GEMS, Back.NONE, Ear.LEAF, Vector3(1, 1.05, 1), [Extra.SHARDS])
		"DRG_013":
			spec = Spec.new(Rig.HEAVY, "453b3b 6b5751 5a4d4a 5a4e4c e26838 7a4a3c d9582c", Horn.STUB, Tail.LAVA, Back.NONE, Ear.LEAF, Vector3(1.1, 1.05, 1), [Extra.CALDERA])
			spec.mark = Mark.LAVA
			spec.brow = 0.2
		"DRG_014":
			spec = Spec.new(Rig.HEAVY, "c8a374 e4ceaa b08a5c dcc198 e4ceaa dcb98c a07838", Horn.FLAT, Tail.FLAT, Back.STRATA, Ear.LEAF, Vector3(1.02, 0.8, 0.98), [])
			spec.blush = true
			spec.brow = 0.15
		"DRG_015":
			spec = Spec.new(Rig.HEAVY, "7ea9c4 e2eff7 d2e8f3 cfe4f0 e2eff7 a9cadd 5fa8d8", Horn.CRYSTAL, Tail.ICE, Back.NONE, Ear.LEAF, Vector3(1, 1.05, 0.98), [Extra.PEAKS])
		"DRG_016":
			spec = Spec.new(Rig.SERPENT, "3b91a2 a6d4cb 8fcfc8 6fbfc0 a6d4cb 8fd0c8 2f9f8f", Horn.CREST, Tail.FIN, Back.RIBBON, Ear.LEAF, Vector3(1, 1, 1), [Extra.WHISKERS])
		"DRG_017":
			spec = Spec.new(Rig.SERPENT, "739c98 c2dedc a9ccc8 a9ccc8 c2dedc b4d5d2 8fb8c4", Horn.SWIRL, Tail.CURL, Back.NONE, Ear.NONE, Vector3(0.9, 1, 0.96), [])
			spec.mark = Mark.RINGS
			spec.brow = 0.15
		"DRG_018":
			spec = Spec.new(Rig.SERPENT, "524f89 b4a5e2 b4a5e2 8f7fce f3dd9a b4a5e2 7a6fd0", Horn.NONE, Tail.RIBBON, Back.NONE, Ear.NONE, Vector3(1, 1, 1), [Extra.TASSELS])
			spec.mark = Mark.STARS
		"DRG_019":
			spec = Spec.new(Rig.SERPENT, "a4a9c0 f1e8d0 f1e0a8 c9cddd f1e8d0 d5d8e6 8fb6dc", Horn.MOON, Tail.MOON, Back.NONE, Ear.LEAF, Vector3(0.88, 1, 0.95), [])
			spec.brow = 0.2
		"DRG_020":
			spec = Spec.new(Rig.SERPENT, "393444 9e688f 7d5474 5d4a68 9e688f 9e688f b85fa0", Horn.CROWN, Tail.SPEAR, Back.SPIKES, Ear.NONE, Vector3(1.12, 1, 1), [Extra.HOOD])
			spec.brow = 0.24
			spec.slant = 0.35
		"DRG_021":
			spec = Spec.new(Rig.FEATHERED, "78af9b d8e4c5 a7cfb2 5f9a88 a7cfb2 5b9886 7a5030", Horn.PLUMES, Tail.FEATHERS, Back.NONE, Ear.TUFT, Vector3(0.98, 1, 0.98), [Extra.RUFF])
			spec.blush = true
		"DRG_022":
			spec = Spec.new(Rig.FEATHERED, "e3eaf0 ffffff b9d0e4 c7dcec 91b4d3 91b4d3 4a86c0", Horn.NONE, Tail.PUFF, Back.NONE, Ear.TUFT, Vector3(1.2, 1.15, 1.06), [Extra.OWL])
			spec.mark = Mark.SPOTS
			spec.blush = true
			spec.beak = true
		"DRG_023":
			spec = Spec.new(Rig.FEATHERED, "d8be5c f3e6b0 e6c94e 666b99 666b99 666b99 e07a28", Horn.BRISTLES, Tail.SWALLOW, Back.NONE, Ear.TUFT, Vector3(0.80, 1.0, 0.96), [])
			spec.beak = true
			spec.slant = 0.35
			spec.brow = 0.2
		"DRG_024":
			spec = Spec.new(Rig.FEATHERED, "dba445 f6de8d f0bf4a f6de8d f6de8d eec262 9c4a2c", Horn.NONE, Tail.PEACOCK, Back.NONE, Ear.NONE, Vector3(1.12, 1, 1), [Extra.SUN])
			spec.blush = true
			spec.beak = true
		"DRG_025":
			spec = Spec.new(Rig.FEATHERED, "a6afbd dce4ea c3ccd8 dce4ea c9d2de c4cedb 7f9aab", Horn.VEIL, Tail.VEIL, Back.NONE, Ear.TUFT, Vector3(0.84, 0.92, 0.92), [])
			spec.brow = 0.3
			spec.wings = Wing.DROOP
		"DRG_026":
			spec = Spec.new(Rig.AQUATIC, "4779a9 89d3e2 6fbcd6 6fbcd6 89d3e2 89d3e2 2a5fae", Horn.FIN, Tail.PADDLE, Back.FIN, Ear.DROP, Vector3(0.98, 1, 1), [])
		"DRG_027":
			spec = Spec.new(Rig.AQUATIC, "ce887d f0cdb8 d9705f 69b9ab 69b9ab 69b9ab 3fa594", Horn.CORAL, Tail.ROUND_FIN, Back.NONE, Ear.FAN, Vector3(1.08, 1.05, 1), [Extra.CORAL])
			spec.cell = 1.07
			spec.mark = Mark.SPOTS
			spec.blush = true
		"DRG_028":
			spec = Spec.new(Rig.AQUATIC, "367e9b d0e9e9 d0e9e9 9fd0d8 d0e9e9 9fd0d8 3a86cc", Horn.NONE, Tail.TWIN_FIN, Back.NONE, Ear.FAN, Vector3(0.96, 1, 1), [Extra.SURF])
			spec.slant = 0.2
		"DRG_029":
			spec = Spec.new(Rig.AQUATIC, "80afc7 e3f2f4 e3f2f4 d0e8ef e3f2f4 b9d9e4 9fb0bd", Horn.FLAT, Tail.ICE_FIN, Back.NONE, Ear.DROP, Vector3(1.24, 1.06, 1.02), [Extra.TUSKS])
		"DRG_030":
			spec = Spec.new(Rig.AQUATIC, "37465e 77b5c3 55708a 5f98ab 77d5d8 6fa9b8 58d0d8", Horn.BACK, Tail.FORK, Back.FIN, Ear.FAN, Vector3(0.98, 0.9, 1), [Extra.LANTERN])
			spec.mark = Mark.GLOW
			spec.brow = 0.25
	return spec

extends TestCase
## battle_reply.bin là IslandReply.Write của C# trên FakeIsland.CreateGrowth sau một trận PVE_001 (đảo mẫu, không phải dữ liệu người chơi).

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"


func test_decodes_a_full_island_and_battle_receipt() -> void:
	var reply: IslandReply = IslandCodec.decode_reply(_bytes(), 0)
	check(reply != null and reply.error.is_empty(), "fixture decodes")
	if reply == null:
		return
	equal(reply.sequence, 42, "sequence")
	equal(reply.now, 1800000000, "now")
	equal(reply.receipt.request_id, "0123456789abcdef0123456789abcdef", "request id")
	check(reply.receipt.accepted, "accepted")
	equal(reply.receipt.battle.stage_id, "PVE_001", "stage")
	check(not reply.receipt.battle.events.is_empty(), "battle events")
	equal(reply.state.pve.history.size(), 1, "history")
	check(reply.state.dragon("DRG_A4") != null, "dragon by id")
	check(reply.state.building_of_type(IslandState.HQ) != null, "main hall")


func test_every_damaged_reply_is_refused() -> void:
	var bytes: PackedByteArray = _bytes()
	for cut: int in [0, 1, 7, 40, bytes.size() / 2, bytes.size() - 1]:
		equal(IslandCodec.decode_reply(bytes.slice(0, cut), 0), null, "cut at %d" % cut)
	for at: int in [0, 60, 200, bytes.size() / 2, bytes.size() - 1]:
		var damaged: PackedByteArray = bytes.duplicate()
		damaged[at] = damaged[at] ^ 0x55
		var reply: IslandReply = IslandCodec.decode_reply(damaged, 0)
		check(reply == null, "flipped byte %d" % at)
	bytes.append(0)
	equal(IslandCodec.decode_reply(bytes, 0), null, "trailing byte")


func _bytes() -> PackedByteArray:
	return FileAccess.get_file_as_bytes(FIXTURE)

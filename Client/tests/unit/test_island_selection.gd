extends TestCase

## Thu hoạch nhanh không đổi thẻ. Kể cả khi lệnh bị từ chối, viền vàng vẫn chỉ đúng công trình.
func test_quick_harvest_keeps_the_open_building_selected() -> void:
	var before := Session.state
	var screens := Router._factories.duplicate()
	var host := Router._host
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	Session.state = state
	var farm := state.building_of_type("BLD_004")
	var hall := state.building_of_type(IslandState.HQ)
	farm.buffer_cap = 100
	farm.carry_milli = 49000
	farm.rate_per_hour_milli = 1000
	farm.last_settled_at = Session.server_now()
	var island: IslandScene = (load("res://scenes/IslandScene.tscn") as PackedScene).instantiate()
	Settings.add_child(island)
	var field := WorldTarget.new(WorldTarget.Kind.BUILDING, farm.id, Vector3.ONE)
	var main := WorldTarget.new(WorldTarget.Kind.BUILDING, hall.id, Vector3.ONE)
	var rejected: PackedStringArray = []
	var record := func(code: String) -> void: rejected.append(code)
	Session.command_rejected.connect(record)

	island._on_target(field)
	check(island._card.visible and island._buildings[farm.id]._halo != null, "open farm just below half")
	farm.carry_milli = 50000
	island._on_target(field)
	check(island._card.visible and island._buildings[farm.id]._halo != null, "collect from the selected farm")
	equal(island._notice._label.text, I18n.t("ui.reason.offline"), "a harvest without network says why")
	check(Settings.reduced_motion or island._buildings[farm.id]._shaking.is_running(), "its bubble shakes")
	island._on_target(main)
	check(island._buildings[farm.id]._halo == null and island._buildings[hall.id]._halo != null, "switch to hall")
	island._on_target(field)
	check(island._card.visible and island._buildings[hall.id]._halo != null, "collect elsewhere while reading the hall card")
	equal(rejected, PackedStringArray(["DISCONNECTED", "DISCONNECTED"]), "both harvest taps sent a command offline")
	island._on_ground(Vector2i.ZERO)
	check(not island._card.visible and island._buildings[hall.id]._halo == null, "closing the card removes the ring")

	# Trang trại vừa đủ thu hoạch nhưng đang sáng để đổi rồng. Chọn việc trước.
	var worker: DragonState = state.dragons[0]
	worker.task = null
	worker.satiety = 100
	worker.energy = 100
	var post := WorkPost.new()
	post.dragon_id = state.dragons[1].id
	state.work_posts[farm.id] = post
	Router.register("job_sites", Control.new)
	island._card.show_sending(worker.id)
	check(island._lit.has(farm.id), "the occupied farm can take a replacement")
	island._on_target(field)
	equal(Router.current(), "job_sites", "pick the replacement before harvesting")
	equal(rejected.size(), 2, "the highlighted farm did not send a third harvest")
	Router.clear()

	# Rời đảo lúc trời vừa đổi buổi: đàn rồng không dựng lại nữa vì camera đã ra khỏi cây.
	var clock: int = DayLight.fixed
	var turns: Array[int] = [0]
	DayLight.fixed = _time_of(SkyRules.Phase.DAY)
	island._light.refresh()
	island._light.turned.connect(func(_phase: SkyRules.Phase) -> void: turns[0] += 1)
	island.remove_child(island._light)
	DayLight.fixed = _time_of(SkyRules.Phase.NIGHT)
	island._light.refresh()
	equal(turns[0], 0, "a light outside the tree stays quiet")
	island.add_child(island._light)
	island._light.refresh()
	equal(turns[0], 1, "and turns once back")
	DayLight.fixed = clock

	Session.command_rejected.disconnect(record)
	field.free()
	main.free()
	# Không ghi lần ghé thăm đảo mẫu vào máy.
	Session.state = null
	island.free()
	Session.state = before
	Router._factories.assign(screens)
	Router.setup(host if is_instance_valid(host) else null)
	# Cảnh đảo tự khởi động âm nền và xếp tiếng chạm vào cuối khung hình.
	AudioManager._wanted.clear()
	AudioManager._clock.stop()
	AudioManager._sea.stop()
	AudioManager._fade.kill()
	for player: AudioStreamPlayer in AudioManager._players:
		player.stop()
	AudioManager._track = ""


static func _time_of(phase: SkyRules.Phase) -> int:
	for minute: int in 24 * 60:
		if SkyRules.phase(minute * 60) == phase:
			return minute * 60
	return 0

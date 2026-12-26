class_name IslandScene
extends Node3D
## Đảo đang chơi: dựng công trình và rồng theo ảnh chụp của máy chủ, biến cú chạm thành lệnh.
## Không có _process: mọi thay đổi đến từ signal của Session, camera hoặc một Timer.

const LABEL_DISTANCE: float = 64.0
const LABEL_POSITIONS: Array[Vector2] = [Vector2.ZERO, Vector2.UP, Vector2.LEFT, Vector2.RIGHT]
## Bán kính chạm nhỏ nhất quanh một công trình đang sáng, px.
const TOUCH_REACH: float = 40.0
## Để người chơi thấy đảo trước khi hộp chào hiện lên.
const WELCOME_DELAY: float = 0.8

@onready var _camera: IslandCamera = %Camera
@onready var _terrain: IslandTerrain = %Terrain
@onready var _objects: Node3D = %Objects
@onready var _marker: TutorialMarker = %Marker
@onready var _sun: DirectionalLight3D = $Sun
@onready var _screens: Control = %Screens
@onready var _hud_host: Control = %HudHost

var _buildings: Dictionary[String, BuildingView] = {}
var _dragons: Dictionary[String, DragonView] = {}
var _paths: IslandPaths = IslandPaths.new()
var _tutorial_spot: Node3D
var _step: TutorialFlow.Step
var _veil: StormVeil = StormVeil.new()
var _storm_timer: Timer = Timer.new()
var _core_phase: CoreRules.Phase = CoreRules.Phase.CLOSED
var _light: DayLight
var _people: IslandPeople = IslandPeople.new(_paths, _dragons)
var _nursery: NestScenes = NestScenes.new(_paths, _dragons)
var _signs: DragonSigns = DragonSigns.new(_dragons)
var _cocoons: Cocoons = Cocoons.new(_dragons)
var _needs: HerdNeeds
var _flights: TripFlights = TripFlights.new(_dragons)
var _shades: SoftShades = SoftShades.new(_dragons, _people)
## Lựa chọn và trần của [HerdShow] lúc dựng đàn gần nhất.
var _show_stamp: String = ""
var _near: NearSounds
var _pranks: DragonPranks
var _menu: DragonMenu
var _guest: StoryGuest = StoryGuest.new(_paths, _people)
var _hud: Hud = Hud.new()
var _card: BottomCard = BottomCard.new()
var _card_motion: CardMotion
var _card_target: WorldTarget:
	set(value):
		if value == _card_target:
			return
		if is_instance_valid(_card_motion):
			_card_motion.queue_free()
		_card_motion = null
		_card_target = value
		if value != null and value.kind == WorldTarget.Kind.DRAGON:
			_card_motion = CardMotion.new()
			_card_motion.moved.connect(_follow_card, CONNECT_DEFERRED)
			value.add_child(_card_motion, false, Node.INTERNAL_MODE_BACK)
var _card_seen: bool = false
var _tutorial: TutorialPanel = TutorialPanel.new()
var _notice: Notice = Notice.new()
var _gains: GainCards = GainCards.new()
var _levels: LevelBanner = LevelBanner.new()
var _bubble_timer: Timer = Timer.new()
## Chỗ trên màn hình của từng bong bóng thu hoạch, sau khi đã tách khỏi nhau.
var _bubbles: Dictionary[String, Vector2] = {}
var _path: RoadView = RoadView.new()
var _edge: LandEdge = LandEdge.new()
## Đang lát hoặc gỡ đường; null khi không.
var _painter: RoadPainter
## Công trình đang sáng để nhận con rồng đang được giao việc; rỗng khi không chọn.
var _lit: Dictionary[String, WorkRules.Site] = {}
var _decor: DecorView = DecorView.new()
var _wild: ObstacleView = ObstacleView.new()
## Đang chọn chỗ cho một vật; null khi không.
var _placing: Site
## Ô của Tổ rồng lúc xếp chỗ cho đàn.
var _nest_cell: Vector2i = Vector2i(-1, -1)
var _ghost: Node3D
## Hình đứng trên khung chọn chỗ; null khi dời công trình đang có.
var _shape: Node3D
## Tấm lót dưới vật đang xếp chỗ: đặt được và không đặt được.
var _mats: Dictionary[bool, MeshInstance3D] = {}
var _ghost_cell: Vector2i
var _hatched: CommandReceipt
## Rồng vừa thả về tự nhiên, cho cảnh tiễn.
var _leaving: DragonState
## Số trứng đã nở ở lần xem trước, âm khi vừa mở đảo.
var _hatched_before: int = -1
## Đọc trước khi lần mở này ghi đè.
var _last_visit: VisitLog
var _previous: IslandState
## Điểm xuất phát của từng biểu tượng, chờ biên nhận xác nhận là do thu hoạch.
var _drained_from: Dictionary[String, Vector2] = {}


## Rồng có thể tự đi khỏi màn khi camera đứng yên. Chỉ theo dõi con đang mở thẻ.
class CardMotion extends Node3D:
	signal moved

	func _init() -> void:
		set_notify_transform(true)

	func _notification(what: int) -> void:
		if what == NOTIFICATION_TRANSFORM_CHANGED:
			moved.emit()


## Vật đang chọn chỗ.
class Site extends RefCounted:
	## Số ô mỗi cạnh.
	var size: int = 1
	## Công trình hoặc trang trí đang dời; rỗng khi đặt mới.
	var moving: String = ""
	## Góc xoay theo chiều kim đồng hồ: 0, 90, 180 hoặc 270.
	var turn: int = 0
	## Nhận ô và góc xoay đã chọn, gửi lệnh và trả về đã gửi được chưa.
	var send: Callable
	## Đặt xong thì chọn chỗ tiếp thay vì đóng thẻ.
	var again: bool = false

	func _init(p_size: int, p_send: Callable) -> void:
		size = p_size
		send = p_send


## Các lớp nổi dùng chung lề an toàn. Phần trống vẫn cho chạm xuống đảo.
static func _alert_layer(notice: Notice, gains: GainCards) -> SafeArea:
	var alerts := SafeArea.new()
	UiKit.fill(alerts)
	alerts.mouse_filter = Control.MOUSE_FILTER_IGNORE
	alerts.add_child(notice)
	alerts.add_child(gains)
	notice.share_lane(gains)
	alerts.add_child(ConceptTip.new())
	return alerts


func _ready() -> void:
	add_child(PaceKeeper.new(_sun))
	_light = DayLight.new(_sun, ($Environment as WorldEnvironment).environment, _terrain.sea())
	add_child(_light)
	var hours: HerdHours = HerdHours.new(_dragons)
	add_child(hours)
	_light.turned.connect(func(phase: SkyRules.Phase) -> void:
		# Con nào buồn ngủ thì đi nằm ngay khi trời tối, không chờ lệnh kế tiếp.
		_sync_dragons(Session.state)
		hours.greet(phase))
	for part: Control in [_veil, _hud, _card, _tutorial, _levels] as Array[Control]:
		_hud_host.add_child(part)
	# Dòng báo nằm trên cả màn con để kết quả lệnh gửi từ đó vẫn thấy được.
	_screens.get_parent().add_child(_alert_layer(_notice, _gains))
	_levels.visibility_changed.connect(_gains.step_aside)
	_bubble_timer.one_shot = true
	_bubble_timer.timeout.connect(_on_bubble_due)
	add_child(_bubble_timer)
	_storm_timer.one_shot = true
	_storm_timer.timeout.connect(_follow_storm)
	add_child(_storm_timer)
	_tutorial.act.connect(_send_step)
	_card.closed.connect(_on_card_closed)
	_card.move_wanted.connect(_start_moving)
	_card.turn_wanted.connect(_turn_ghost)
	_card.sending_changed.connect(_on_sending_changed)
	_camera.target_tapped.connect(_on_target)
	_camera.ground_tapped.connect(_on_ground)
	_camera.moved.connect(_on_camera_moved)
	_hud.controls_arranged.connect(_fit_labels)
	_card.visibility_changed.connect(_fit_labels)
	# Nút đóng chỉ về đúng góc sau khi thẻ xếp lại nội dung.
	_card.sort_children.connect(_fit_labels)
	_camera.floating = _bubble_at
	_camera.hold = _on_hold
	_camera.grab = _is_on_ghost
	_camera.carried.connect(_on_carried)
	get_viewport().size_changed.connect(_on_camera_moved)
	_camera.painted.connect(func(cell: Vector2i, started: bool) -> void: _painter.stroke(cell, started))
	_objects.add_child(_path)
	_objects.add_child(_edge)
	_objects.add_child(_decor)
	_objects.add_child(_wild)
	_objects.add_child(_people)
	_objects.add_child(_nursery)
	_objects.add_child(_flights)
	_objects.add_child(_shades)
	_objects.add_child(_guest)
	_objects.add_child(HerdBreath.new(_camera, _dragons))
	_nursery.egg_changed.connect(_refresh_buildings)
	Router.changed.connect(_follow_choice)
	Settings.changed.connect(_follow_choice)
	_needs = HerdNeeds.new(_camera, _dragons)
	add_child(_needs)
	_near = NearSounds.new(_camera, _dragons, _people)
	add_child(_near)
	_pranks = DragonPranks.new(_camera, _terrain, _paths, _dragons, _edge, _near)
	_objects.add_child(_pranks)
	_menu = DragonMenu.new(_camera, _pranks, _card)
	_hud_host.add_child(_menu)
	_hud_host.move_child(_menu, _card.get_index())
	add_child(StillIsland.new(_camera, _objects, _dragons, _people))
	Router.setup(_screens)
	Router.register("build", _make_build_screen)
	Router.register("dragons", DragonListScreen.new)
	Router.register("herd_show", HerdShowScreen.new)
	Router.register("quests", _make_quest_screen)
	Router.register("story", _make_story_screen)
	Router.register("progress", _make_progress_screen)
	Router.register("pve", PveScreen.new)
	Router.register("pve_prep", PvePrepScreen.new)
	Router.register("pve_history", PveHistoryScreen.new)
	Router.register("battle", BattleScreen.new)
	Router.register("settings", SettingsScreen.new)
	Router.register("licenses", LicenseScreen.new)
	Router.register("faq", FaqScreen.new)
	Router.register("dragon", DragonScreen.new)
	Router.register("hatch", HatchScreen.new)
	Router.register("breed", BreedScreen.new)
	Router.register("craft", CraftScreen.new)
	Router.register("research", ResearchScreen.new)
	Router.register("world", WorldScreen.new)
	Router.register("queue", BuildQueueScreen.new)
	Router.register("specialize", SpecScreen.new)
	Router.register("cancel_build", CancelBuildScreen.new)
	Router.register("helper", HelperScreen.new)
	Router.register("job_sites", JobSitesScreen.new)
	Router.register("rename_dragon", RenameDragonScreen.new)
	Router.register("expand", ExpandScreen.new)
	Router.register("auto_feed", AutoFeedScreen.new)
	Router.register("core", CoreScreen.new)
	Router.register("expedition", ExpeditionScreen.new)
	Router.register("bag", BagScreen.new)
	Router.register("mail", MailScreen.new)
	Router.register("codex", CodexScreen.new)
	Router.register("reveal", _make_reveal)
	Router.register("evolved", func() -> Control: return EvolveReveal.new())
	Router.register("farewell", func() -> Control: return Farewell.new(_leaving))
	Router.register("layouts", LayoutScreen.new)
	Router.register("layout_edit", LayoutEditScreen.new)
	Router.register("leader", LeaderScreen.new)
	Router.register("ledger", _make_ledger)
	Router.register("shortage", ShortageScreen.new)
	Router.register("welcome", _make_welcome)
	Router.register("event", _make_event)
	Router.register("scroll", ScrollScreen.new)
	Router.register("reward", RewardScreen.new)
	Router.opened.connect(_on_screen_opened)
	Router.emptied.connect(_hud.show)
	Session.state_changed.connect(_on_state)
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	I18n.language_changed.connect(_on_language)
	Settings.text_scaled.connect(_on_language.bind(""))
	_last_visit = VisitLog.read(Session.state.account.uid)
	var seen: Vector3 = _last_visit.view if _last_visit != null else Vector3.ZERO
	_on_state(Session.state)
	if seen.z > 0 and Session.state.account.tutorial_done:
		_camera.restore(seen)
	AudioManager.play_island()
	get_tree().create_timer(WELCOME_DELAY).timeout.connect(_welcome)
	# Timer của SceneTree còn chạy khi đảo đã đóng. Nối vào chính cảnh để
	# Godot gỡ kết nối khi hủy cảnh, kể cả khi đã mở một phiên khác.
	get_tree().create_timer(2.0).timeout.connect(_prepare_portraits)
	get_tree().create_timer(3.0).timeout.connect(_warm_art)


func _can_preload() -> bool:
	return is_inside_tree() and not is_queued_for_deletion() and Session.state != null


func _prepare_portraits() -> void:
	if _can_preload():
		Portraits.prepare(Session.state.dragons, _can_preload)


func _warm_art() -> void:
	if _can_preload():
		Art.warm(get_tree(), _can_preload)


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_PAUSED:
		_note_visit()


func _exit_tree() -> void:
	_note_visit()
	Router.clear()


func _on_state(state: IslandState) -> void:
	# Lưu tâm sau khi tách các bong bóng, trước khi bản đảo mới ẩn hoặc xếp lại chúng.
	_drained_from.clear()
	if _previous != null:
		for id: String in BuildRules.drained(_previous, state, Session.server_now()):
			_drained_from[id] = _bubbles[id] if _bubbles.has(id) else _camera.unproject_position(_buildings[id].bubble_anchor())
	BattleWatch.open(state)
	_terrain.grow(LandRules.grid(state))
	_camera.fit(LandRules.grid(state))
	_edge.refresh(state)
	_sync_buildings(state)
	_path.refresh(state)
	_wild.refresh(state)
	_decor.refresh(state)
	_light.light(state)
	_find_next_site()
	_check_site()
	if _previous != null:
		_flights.note(_previous, state)
	_sync_dragons(state)
	_flights.play()
	_hud.refresh(state)
	UiKit.when_released(self, _refresh_card)
	_sync_tutorial(state)
	_tell_finished(state)
	_follow_storm()
	_note_visit()


## Đổi cảnh theo giai đoạn bão, rồi hẹn đúng lúc giai đoạn kế tiếp bắt đầu.
func _follow_storm() -> void:
	var now: int = Session.server_now()
	var phase: CoreRules.Phase = CoreRules.phase(Session.state, now)
	_veil.show_phase(phase)
	AudioManager.set_storm(phase == CoreRules.Phase.STORM)
	if phase == CoreRules.Phase.STORM and _core_phase == CoreRules.Phase.WARNING:
		_notice.say(I18n.t("ui.core.arrived"))
		AudioManager.play(AudioManager.Cue.BATTLE_START)
	if phase != _core_phase:
		_core_phase = phase
		_hud.refresh_goal(Session.state)
	_storm_timer.stop()
	var ends: int = CoreRules.phase_ends_at(Session.state, now)
	if ends > now:
		_storm_timer.start(ends - now + 0.1)


func _refresh_card() -> void:
	if _card.visible:
		_card.redraw()
		_hud.set_bottom_visible(not _card.visible)


## Việc xong khi đang chơi thì báo một dòng; xong lúc vắng mặt thì màn của nó đã hiện sẵn.
func _tell_finished(state: IslandState) -> void:
	var done: PackedStringArray = ResearchRules.finished(_previous, state) if _previous != null else PackedStringArray()
	var trip: WorldState.Flight = state.world.last_return
	var landed: bool = _previous != null and trip != null and _previous.world.mission(trip.id) != null
	var changed: String = SpecRules.finished(_previous, state) if _previous != null else ""
	var steps: Array[Catalog.JourneyStep] = []
	var gathered: Dictionary[String, int] = {}
	if _previous != null:
		gathered = ObstacleRules.collected(_previous, state)
		steps = JourneyRules.finished(_previous, state)
	var news: PackedStringArray = HerdRules.news(_previous, state) if _previous != null and state.account.tutorial_done else PackedStringArray()
	var grown: bool = _previous != null and state.land_step > _previous.land_step
	var built: PackedStringArray = BuildRules.finished(_previous, state) if _previous != null else PackedStringArray()
	if _previous != null and state.account.tutorial_done:
		_levels.follow(_previous, state)
	if _previous != null:
		_leaving = HerdRules.departed(_previous, state)
		if _leaving != null:
			Router.clear()
			Router.open("farewell")
	_previous = state
	if not built.is_empty() and state.account.tutorial_done:
		for id: String in built:
			_buildings[id].finish()
			_people.cheer(_buildings[id].position)
		# Nhà chính đã có bảng mừng riêng.
		built = PackedStringArray(Array(built).filter(func(id: String) -> bool: return state.building(id).type_id != IslandState.HQ))
	if not built.is_empty() and state.account.tutorial_done:
		var last: BuildingState = state.building(built[-1])
		_notice.add(I18n.t("ui.wb.job_done", {"job": I18n.t("ui.wb.job.upgrade", {"building": I18n.name_of(Catalog.p1().building(last.type_id).name), "n": str(last.level)})})
				if built.size() == 1 else I18n.t("ui.wb.jobs_done", {"n": str(built.size())}))
	for line: String in news:
		_notice.add(line)
	if not news.is_empty():
		AudioManager.play(AudioManager.Cue.CHIRP)
	if grown:
		_notice.add(I18n.t("ui.land.done", {"n": str(LandRules.grid(state))}))
		AudioManager.play(AudioManager.Cue.BUILD_DONE)
	if not gathered.is_empty():
		_notice.add("  ".join(gathered.keys().map(func(id: String) -> String: return "+%s %s" % [I18n.number(gathered[id]), I18n.t("res." + id)])))
		AudioManager.play(AudioManager.Cue.HARVEST)
	if not steps.is_empty():
		_notice.add(I18n.t("ui.journey.done", {"goal": JourneyRules.goal(steps[-1])}))
		AudioManager.play(AudioManager.Cue.BUILD_DONE)
	if landed:
		_notice.add(ExpeditionRules.result_text(trip, state))
		AudioManager.play(AudioManager.Cue.HARVEST if trip.cargo > 0 else AudioManager.Cue.BUILD_DONE)
	if not changed.is_empty():
		_notice.add(I18n.t("ui.spec.done", {"name": SpecRules.name_of(changed)}))
		AudioManager.play(AudioManager.Cue.BUILD_DONE)
	if not done.is_empty():
		var academy: BuildingState = state.building_of_type(ResearchCatalog.ACADEMY)
		if academy != null:
			_buildings[academy.id].finish()
		_notice.add(I18n.t("ui.research.finished", {"name": ResearchRules.name_of(done[-1])}))
		AudioManager.play(AudioManager.Cue.RESEARCH_DONE)


func _note_visit() -> void:
	if Session.state != null:
		VisitLog.write(Session.state, Session.server_now(), _camera.view())


func _sync_buildings(state: IslandState) -> void:
	var landed: Array[BuildingView] = []
	for id: String in _buildings.keys():
		if state.building(id) == null:
			_buildings[id].queue_free()
			_buildings.erase(id)
	for building: BuildingState in state.buildings:
		if not _buildings.has(building.id):
			var view: BuildingView = BuildingView.new(building)
			_buildings[building.id] = view
			_objects.add_child(view)
			if _previous != null:
				landed.append(view)
		elif _placing == null or building.id != _placing.moving:
			_buildings[building.id].place(Vector2i(building.x, building.y), building.rotation)
		if building.type_id == IslandState.HQ:
			_buildings[building.id].celebrate(state.festival.holiday.get_slice(".", 0) if FestivalRules.is_open(state) else "")
	_refresh_buildings()
	for view: BuildingView in landed:
		view.land()


## Hệ của quả trứng đang nằm trong ổ, rỗng khi ổ trống.
func _egg_in_nest(state: IslandState) -> String:
	var job: JobState = state.hatch_job()
	if job == null:
		return BuildingView.EGG_UNKNOWN if _nursery.showing_egg else ""
	var species: Catalog.Species = Catalog.p1().species(job.species_id)
	return species.element if species != null else BuildingView.EGG_UNKNOWN


## Bong bóng thu hoạch hiện khi đệm đạt nửa sức chứa; Timer chỉ đánh thức đúng lúc kế tiếp có gì đổi.
func _refresh_buildings() -> void:
	var state: IslandState = Session.state
	var now: int = Session.server_now()
	var next: int = 0
	var worker: DragonState = state.dragon(_card.sending)
	_lit = WorkRules.lit(worker, state, now)
	for building: BuildingState in state.buildings:
		var view: BuildingView = _buildings[building.id]
		var def: Catalog.Building = Catalog.p1().building(building.type_id)
		var label: String = I18n.name_of(def.name) if def != null else ""
		var waits: bool = BuildRules.is_waiting_new(building, state)
		if waits or state.work_pauses.has(building.id):
			label = "%s · %s" % [label, I18n.t("ui.queue.waiting" if waits else "ui.crew.pause")]
		if _lit.has(building.id):
			var helper: DragonState = state.dragon(_lit[building.id].helper)
			label = "%s · %s" % [label, WorkRules.percent_text(WorkRules.gain(_lit[building.id], worker, state)) if helper == null else helper.display_name(I18n.locale)]
		if worker != null:
			view.set_selected(_lit.has(building.id))
		view.set_label(label)
		view.set_building(waits or state.construction_job(building.id) != null)
		view.set_egg(_egg_in_nest(state) if building.type_id == IslandState.NEST else "")
		var ready_at: int = building.reaches_at((building.buffer_cap + 1) / 2, now)
		var ready: bool = state.account.tutorial_done and ready_at >= 0 and ready_at <= now
		view.set_bubble(def.produces if def != null and ready else "")
		if building.type_id == IslandState.NEST and state.account.tutorial_done:
			var hatched: int = HatchRules.ready_count(state, now)
			view.set_bubble(BuildingView.EGG_READY if hatched > 0 else "")
			if _hatched_before >= 0 and hatched > _hatched_before:
				_notice.add(I18n.t("ui.hatch.waiting"))
				AudioManager.play(AudioManager.Cue.CHIRP)
			_hatched_before = hatched
			for job: JobState in state.jobs_of(JobState.Kind.INCUBATE):
				if job.end_at > now and (next == 0 or job.end_at < next):
					next = job.end_at
		if building.type_id == ResearchCatalog.ACADEMY:
			view.set_sign("research" if worker == null and state.account.tutorial_done and ResearchRules.is_waiting(state) else "")
		if ready_at > now and (next == 0 or ready_at < next):
			next = ready_at
	if worker != null:
		# Bong bóng thu hoạch che tên và phần thêm, nên tạm cất.
		for id: String in _buildings:
			_buildings[id].set_bubble("")
	_on_camera_moved()
	_bubble_timer.stop()
	if next > 0:
		_bubble_timer.start(next - now + 1)


func _on_bubble_due() -> void:
	_refresh_buildings()
	_hud.refresh_goal(Session.state)


## Người chơi vừa đổi con nào hiện trên đảo, hoặc đổi mức chất lượng nên trần số con khác đi.
func _follow_choice() -> void:
	if _show_stamp != HerdShow.stamp() and Session.state != null and _camera.is_inside_tree():
		_sync_dragons(Session.state)


func _sync_dragons(state: IslandState) -> void:
	_show_stamp = HerdShow.stamp()
	var shown: PackedStringArray = HerdShow.shown(state)
	var moved: bool = _paths.refresh(state)
	if moved:
		for id: String in _dragons:
			_dragons[id].reroute()
	for id: String in _dragons.keys():
		if state.dragon(id) == null or ExpeditionRules.is_away(state.dragon(id)) or not shown.has(id):
			_dragons[id].queue_free()
			_dragons.erase(id)
	var nest: BuildingState = state.building_of_type(IslandState.NEST)
	var cell: Vector2i = Vector2i(nest.x, nest.y) if nest != null else _nest_cell
	if cell != _nest_cell:
		# Tổ dời chỗ thì cả đàn về quanh tổ mới.
		for id: String in _dragons:
			_dragons[id].queue_free()
		_dragons.clear()
		_nest_cell = cell
	# Số rồng đã có chỗ ở mỗi công trình.
	var crews: Dictionary[String, int] = {}
	var circles: Dictionary[String, PackedStringArray] = KinRules.circles(state)
	var corner := Vector2i(nest.x, nest.y) if nest != null else Vector2i(31, 39)
	for i: int in state.dragons.size():
		var dragon: DragonState = state.dragons[i]
		# Rồng đi xa thì không còn trên đảo; rồng được ẩn vẫn sống bình thường, chỉ không vẽ.
		if ExpeditionRules.is_away(dragon) or not shown.has(dragon.id):
			continue
		var mood: MoodRules.Mood = MoodRules.of(dragon, Session.server_now()) if state.account.tutorial_done else MoodRules.Mood.FREE
		var job: String = dragon.task.building_id if state.account.tutorial_done and MoodRules.is_posted(dragon) else ""
		var post: Vector3 = Vector3.INF
		if not job.is_empty():
			post = _paths.post(job, crews.get(job, 0), true)
			crews[job] = crews.get(job, 0) + 1
		if post == Vector3.INF:
			job = ""
			post = Vector3.ZERO
		if _dragons.has(dragon.id):
			_dragons[dragon.id].roaming = state.account.tutorial_done
			_dragons[dragon.id].kin = circles[dragon.id]
			_dragons[dragon.id].refresh(dragon, mood, job, post)
			continue
		var view: DragonView = DragonView.new(dragon, IslandPaths.home_slot(corner, i), _paths, _dragons)
		view.roaming = state.account.tutorial_done
		view.kin = circles[dragon.id]
		view.parents = dragon.parent_ids
		view.refresh(dragon, mood, job, post)
		_dragons[dragon.id] = view
		_objects.add_child(view)
	# Khi lớn lên, rồng được thay vùng chạm.
	if is_instance_valid(_card_target) and _card_target.kind == WorldTarget.Kind.DRAGON and _dragons.has(_card_target.id):
		_card_target = _dragons[_card_target.id].target()
	_people.refresh(state, moved)
	if state.account.tutorial_done:
		_nursery.refresh(state)
		_signs.refresh(state)
		_cocoons.refresh(state)
		_signs.fit(_camera)
		_guest.refresh(state, moved)
	_shades.refresh()


func _fit_labels() -> void:
	var near: bool = _camera.distance() <= LABEL_DISTANCE
	# Label3D.fixed_size giữ cỡ theo góc nhìn, không theo khoảng cách tới nhà.
	var unit := _camera.pixel_unit()
	var labels: Dictionary[BuildingView, Rect2] = {}
	for id: String in _buildings:
		var view := _buildings[id]
		if (near or _lit.has(id)) and not view.has_bubble():
			var point := _camera.unproject_position(view.label_anchor())
			var half := view.label_half_size / unit
			var bounds := Rect2(point - half, half * 2.0)
			if not _hud.covers(point, half) and not _card.covers_label(bounds):
				labels[view] = bounds
				continue
		view.set_label_visible(false)

	if labels.is_empty():
		return
	# Xếp từ dưới lên. Tên nhà phía trên có thể nhích lên một dòng, vẫn ở ngay trên mái.
	var order := labels.keys()
	order.sort_custom(func(a: BuildingView, b: BuildingView) -> bool: return labels[a].position.y > labels[b].position.y)
	var taken: Array[Rect2] = []
	var radius := BubbleLayout.diameter(_camera.distance()) * 0.5
	for view: BuildingView in order:
		var base := labels[view]
		# Dịch ngang tối đa một phần tư chiều rộng để tên vẫn nằm trên mái nhà mình.
		var step := Vector2(minf(base.size.x * 0.25, base.size.y), base.size.y)
		var placed := false
		for direction: Vector2 in LABEL_POSITIONS:
			var shift := direction * step
			var box := Rect2(base.position + shift, base.size)
			if taken.any(box.intersects) or _over_bubble(box, radius):
				continue
			if direction != Vector2.ZERO and (_hud.covers(box.get_center(), box.size / 2.0) or _card.covers_label(box)):
				continue
			view.set_label_visible(true, shift * unit)
			taken.append(box)
			placed = true
			break
		if not placed:
			view.set_label_visible(false)


func _over_bubble(box: Rect2, radius: float) -> bool:
	for id: String in _bubbles:
		var center := _bubbles[id]
		if center.distance_squared_to(center.clamp(box.position, box.end)) < radius * radius:
			return true
	return false


## S20 §6. Khi đến từ Nhiệm vụ, thẻ có thể mở trước khi camera tới công trình.
func _track_card(target: WorldTarget) -> void:
	if not _card.visible:
		return
	# Đợi cả hai ngón cập nhật xong để không đóng thẻ theo một góc nhìn trung gian.
	if not _camera.moved.is_connected(_follow_card):
		_camera.moved.connect(_follow_card, CONNECT_DEFERRED)
		# Khung hẹp lại có thể che cả vật dù camera vẫn đứng yên.
		get_viewport().size_changed.connect(_follow_card, CONNECT_DEFERRED)
	_card_target = target
	_card_seen = _target_in_frame()


func _target_in_frame() -> bool:
	if _camera.is_position_in_frustum(_card_target.global_position):
		return true
	# Tâm đã qua mép nhưng vẫn có thể thấy một phần vật. Dùng cầu bao vùng chạm.
	var shape := _card_target.get_child(0) as CollisionShape3D
	var radius := (shape.shape as BoxShape3D).size.length() * 0.5
	for plane: Plane in _camera.get_frustum():
		if plane.distance_to(shape.global_position) > radius:
			return false
	return true


func _follow_card() -> void:
	if not _card.visible or not is_instance_valid(_card_target) or not _card.sending.is_empty():
		return
	if _target_in_frame():
		_card_seen = true
	elif _card_seen:
		_card.close()


func _on_camera_moved() -> void:
	_signs.fit(_camera)
	_bubbles.clear()
	var points: PackedVector2Array = []
	for id: String in _buildings:
		if _buildings[id].has_bubble():
			_bubbles[id] = _camera.unproject_position(_buildings[id].bubble_anchor())
			points.append(_bubbles[id])
	var side: float = BubbleLayout.diameter(_camera.distance())
	var places: PackedVector2Array = BubbleLayout.spread(points, side + BubbleLayout.GAP)
	var unit: float = _camera.pixel_unit()
	for id: String in _buildings:
		_buildings[id].fit_sign(side, unit, _camera.is_overview())
	for i: int in places.size():
		var id: String = _bubbles.keys()[i]
		_buildings[id].fit_bubble(side, places[i] - points[i], unit)
		_bubbles[id] = places[i]
	_fit_labels()


## Công trình có bong bóng dưới ngón tay, null nếu không có.
func _bubble_at(screen: Vector2) -> WorldTarget:
	# Đang giao việc thì công trình sáng nhận cú chạm trước rồng và người đứng quanh nó.
	var nearest: String = ""
	var closest: float = INF
	for id: String in _lit:
		var half: float = _buildings[id].height / 2
		var away: float = _camera.unproject_position(_buildings[id].position + Vector3(0, half, 0)).distance_to(screen)
		if away < closest and away <= maxf(TOUCH_REACH, half / _camera.pixel_unit() / _camera.distance()):
			nearest = id
			closest = away
	if not nearest.is_empty():
		return _buildings[nearest].target
	var reach: float = BubbleLayout.diameter(_camera.distance()) / 2
	for id: String in _bubbles:
		if _bubbles[id].distance_to(screen) <= reach:
			return _buildings[id].target
	for id: String in _buildings:
		if _buildings[id].hits_done(_camera, screen):
			return _buildings[id].target
		var mark: Vector3 = _buildings[id].sign_anchor()
		if mark != Vector3.INF and _camera.unproject_position(mark).distance_to(screen) <= reach * BuildingView.SIGN_SHARE:
			return _buildings[id].target
	return _signs.at(screen, _camera)


# ── Hướng dẫn ───────────────────────────────────────────────────────────────

func _sync_tutorial(state: IslandState) -> void:
	var step: TutorialFlow.Step = TutorialFlow.current(state)
	_tutorial.refresh(step)
	if (step.id if step != null else "") == (_step.id if _step != null else ""):
		return
	_step = step
	if _tutorial_spot != null:
		_tutorial_spot.queue_free()
		_tutorial_spot = null
	_marker.stop()
	if step == null:
		_camera.focus_on(_buildings[state.building_of_type(IslandState.HQ).id].position, IslandCamera.START_DISTANCE)
		return
	match step.anchor:
		TutorialFlow.Anchor.CELL:
			var cell: Vector2i = TutorialFlow.target_cell(step, state)
			var side: float = 3.0 if step.id == "TUT_008" else 1.0
			var place: Vector3 = Vector3(cell.x + side / 2, 0, -(cell.y + side / 2))
			_tutorial_spot = Node3D.new()
			_tutorial_spot.position = place
			_objects.add_child(_tutorial_spot)
			_tutorial_spot.add_child(WorldTarget.new(WorldTarget.Kind.SPOT, step.id, Vector3(maxf(side, 2.0), 1.5, maxf(side, 2.0))))
			if step.id == "TUT_004":
				_bush(_tutorial_spot)
			else:
				MeshKit.box(_tutorial_spot, Color(Palette.HONEY, 0.45), Vector3(side, 0.06, side), Vector3.ZERO)
			_marker.point_at(place, 1.2 if step.id == "TUT_004" else 2.0, 1.2)
			_camera.focus_on(place)
		TutorialFlow.Anchor.BUILDING:
			var view: BuildingView = _buildings.get(TutorialFlow.target_id(step, state))
			if view == null:
				return
			if step.id != "TUT_006":
				_marker.point_at(view.position, 2.1, view.height)
			_camera.focus_on(view.position)
		TutorialFlow.Anchor.DRAGON:
			var dragon: DragonView = _dragons.get(TutorialFlow.target_id(step, state))
			if dragon == null:
				return
			_marker.point_at(dragon.home, 1.1, 0.1)
			_camera.focus_on(dragon.home, 36.0)


static func _bush(parent: Node3D) -> void:
	for spot: Vector3 in [Vector3(-0.4, 0.4, 0), Vector3(0.4, 0.38, 0.1), Vector3(0, 0.5, -0.35)]:
		MeshKit.ball(parent, Color("6f9a4a"), Vector3(0.95, 0.85, 0.95), spot)
	MeshKit.ball(parent, Color("f4ead0"), Vector3(0.45, 0.6, 0.45), Vector3(-0.05, 0.42, 0.55), Vector3(0, 0, 12))


func _send_step(payload: String) -> void:
	if _step == null:
		return
	var body: String = payload if not payload.is_empty() else TutorialFlow.payload(_step, Session.state)
	Session.send(_step.endpoint, TutorialFlow.command_target(_step), body)


# ── Chạm ────────────────────────────────────────────────────────────────────

func _on_target(target: WorldTarget) -> void:
	AudioManager.play(AudioManager.Cue.TAP)
	if _step != null:
		var wanted: String = _step.id if _step.anchor == TutorialFlow.Anchor.CELL else TutorialFlow.target_id(_step, Session.state)
		if target.id == wanted and _step.id != "TUT_006":
			_send_step("")
		return
	if _lit.has(target.id):
		_send_to(_lit[target.id])
		return
	_menu.shut()
	# Thu hoạch nhanh giữ nguyên thẻ và viền. Khi mở thẻ nhà khác, _show_building đổi viền.
	if target.kind != WorldTarget.Kind.BUILDING:
		_select("")
	match target.kind:
		WorldTarget.Kind.BUILDING:
			var building: BuildingState = Session.state.building(target.id)
			if building.buffer_at(Session.server_now()) * 2 >= building.buffer_cap and building.is_producer():
				# Mất mạng thì chưa thu được gì: bong bóng lắc đầu và nói ngắn "Chờ mạng" (S20 §9).
				if not Session.send(BuildRules.COLLECT, target.id) and Session.link != Session.Link.ONLINE:
					_buildings[target.id].refuse()
					_notice.say(I18n.t("ui.reason.offline"))
				return
			if building.type_id == IslandState.NEST and HatchRules.ready_count(Session.state, Session.server_now()) > 0:
				Router.open("hatch")
				return
			_show_building(target.id)
		WorldTarget.Kind.EDGE:
			Router.open("expand")
		WorldTarget.Kind.LEADER:
			if target.id == StoryGuest.TARGET:
				_guest.greet()
				Router.open("story")
				return
			_people.greet()
			Router.open("leader")
		WorldTarget.Kind.OBSTACLE:
			_hud.set_bottom_visible(false)
			_card.show_obstacle(target.id)
			_track_card(target)
		WorldTarget.Kind.DECOR:
			_hud.set_bottom_visible(false)
			_card.show_decoration(target.id)
			_track_card(target)
		WorldTarget.Kind.DRAGON:
			_hud.set_bottom_visible(false)
			var dragon: DragonState = Session.state.dragon(target.id)
			if MoodRules.is_weary(dragon):
				AudioManager.play_weary_dragon(dragon.species_id, dragon.age)
			else:
				AudioManager.play_dragon(dragon.species_id, dragon.age)
			_card.show_dragon(target.id)
			_track_card(target)
			_dragons[target.id].notice_player()
			if Session.state.account.tutorial_done:
				_menu.open(_dragons[target.id])


## Thắp sáng nơi nhận được con rồng đang giao việc, hoặc trả đảo về như cũ.
func _on_sending_changed() -> void:
	_menu.shut()
	_select("")
	_refresh_buildings()
	if _lit.is_empty():
		return
	var middle: Vector3 = Vector3.ZERO
	for id: String in _lit:
		middle += _buildings[id].position / _lit.size()
	_camera.focus_on(middle, _camera.distance())


## Chỗ trống thì giao ngay; chỗ đã có rồng thì mở danh sách để thấy đang đổi con nào.
func _send_to(site: WorkRules.Site) -> void:
	if site.helper.is_empty():
		WorkRules.send(site, _card.sending)
	else:
		Router.open("job_sites", {"id": _card.sending, "pick": site.key()})


func _show_building(id: String) -> void:
	_hud.set_bottom_visible(false)
	_card.show_building(id)
	_track_card(_buildings[id].target)
	_buildings[id].seen()
	_on_camera_moved()
	_select(id)


## Viền vàng dưới chân công trình đang mở thẻ; mã rỗng thì bỏ viền.
func _select(id: String) -> void:
	for other: String in _buildings:
		_buildings[other].set_selected(other == id)


func _on_ground(cell: Vector2i) -> void:
	if _painter != null:
		_painter.tap(cell)
		return
	if _placing == null:
		if _card.visible:
			_card.close()
		elif _camera.is_overview() and _step == null:
			_camera.focus_on(RoadView.middle(cell), IslandCamera.START_DISTANCE)
		return
	var origin: Vector2i = cell - Vector2i.ONE * (_placing.size / 2)
	_move_ghost(origin)


## Giữ công trình hoặc trang trí nửa giây thì nhấc nó lên, ngón tay kéo tiếp được ngay.
func _on_hold(target: WorldTarget) -> bool:
	if target.kind == WorldTarget.Kind.DRAGON:
		return _lift_dragon(target.id)
	if not Session.state.account.tutorial_done or not _card.sending.is_empty() or target.kind != WorldTarget.Kind.BUILDING and target.kind != WorldTarget.Kind.DECOR:
		return false
	Juice.buzz(20)
	_start_moving(target.id, false)
	return true


## Nhấc rồng lên theo ngón tay. Thả trên đất thì nó đứng xuống, thả ngoài biển thì nó bơi vào.
func _lift_dragon(id: String) -> bool:
	var dragon: DragonState = Session.state.dragon(id)
	# Đang nằm trong kén tiến hóa thì để yên.
	if not Session.state.account.tutorial_done or not _card.sending.is_empty() or dragon == null or dragon.evolving or not _dragons.has(id):
		return false
	_card.close()
	Juice.buzz(20)
	AudioManager.play_dragon(dragon.species_id, dragon.age)
	var view: DragonView = _dragons[id]
	var dip: DragonDip = DragonDip.of(view)
	if dip == null:
		dip = DragonDip.new(view, _terrain, _paths, _edge)
		dip.sounded.connect(_near.play_dip.bind(view))
		dip.landed.connect(_pranks.provoke.bind(view))
		view.add_child(dip)
	dip.lift(_camera)
	return true


func _is_on_ghost(screen: Vector2) -> bool:
	if _ghost == null:
		return false
	var spot: Vector3 = _camera.ground_at(screen)
	return Rect2i(_ghost_cell, Vector2i.ONE * _placing.size).grow(1).has_point(Vector2i(floori(spot.x), floori(-spot.z)))


func _on_carried(cell: Vector2i) -> void:
	var origin: Vector2i = cell - Vector2i.ONE * (_placing.size / 2) if _placing != null else _ghost_cell
	if _placing != null and origin != _ghost_cell:
		Juice.buzz(10)
		_move_ghost(origin)


# ── Xây ─────────────────────────────────────────────────────────────────────

func _make_build_screen() -> Control:
	var screen: BuildScreen = BuildScreen.new()
	screen.chosen.connect(_start_placing)
	screen.roads_wanted.connect(_start_paving)
	screen.decoration_chosen.connect(_start_decorating)
	return screen


func _make_quest_screen() -> Control:
	var screen: QuestScreen = QuestScreen.new()
	screen.building_wanted.connect(_go_to_building)
	return screen


func _make_story_screen() -> Control:
	var screen: StoryScreen = StoryScreen.new()
	screen.building_wanted.connect(_go_to_building)
	return screen


func _make_progress_screen() -> Control:
	var screen: ProgressScreen = ProgressScreen.new()
	screen.building_wanted.connect(_go_to_building)
	return screen


func _make_ledger() -> Control:
	var screen: LedgerScreen = LedgerScreen.new()
	screen.storage_wanted.connect(_go_to_building)
	return screen


func _go_to_building(id: String) -> void:
	Router.clear()
	_camera.focus_on(_buildings[id].position)
	_show_building(id)


## Một lần cho mỗi lần mở đảo, và nhường nếu người chơi đã mở thứ khác.
func _welcome() -> void:
	if Session.state == null or Router.depth() > 0 or _card.visible:
		return
	if not WelcomeRules.lines(Session.state, _last_visit, Session.server_now()).is_empty():
		Router.open("welcome")
	elif WelcomeRules.is_new_event(Session.state, _last_visit, Session.server_now()):
		Router.open("event", {"pick": FestivalScreen.WEEKEND})


## Máy chủ mở sự kiện tuần thì có cả danh sách và lịch, không thì chỉ có cuối tuần nghiên cứu.
func _make_event() -> Control:
	return FestivalScreen.new() if FestivalRules.is_open(Session.state) else EventScreen.new() as Control


func _make_welcome() -> Control:
	return WelcomeScreen.new(WelcomeRules.lines(Session.state, _last_visit, Session.server_now()))


func _start_placing(def: Catalog.Building) -> void:
	Router.clear()
	var hq: BuildingState = Session.state.building_of_type(IslandState.HQ)
	var cell: Vector2i = BuildRules.nearest_free(def.footprint, Vector2i(hq.x, hq.y), Session.state)
	if cell.x < 0:
		_notice.say(I18n.t("ui.godot.no_room"))
		return
	# Thợ có thể rảnh hoặc bận trong lúc chọn chỗ, nên chọn lệnh lúc bấm.
	_begin_placing(Site.new(def.footprint, func(at: Vector2i, turn: int) -> bool:
		var endpoint: String = BuildRules.QUEUE if BuildRules.can_queue_new(def, Session.state) else BuildRules.BUILD
		return Session.send(endpoint, "", BuildRules.build_payload(def, at, turn))), cell, BuildingView.model(def.id))
	_card.show_placement(Art.building(def.id), I18n.name_of(def.name), _confirm_placing)


func _start_decorating(kind: Catalog.DecorKind) -> void:
	Router.clear()
	var middle: Vector3 = _camera.ground_at(get_viewport().get_visible_rect().size / 2)
	var cell: Vector2i = BuildRules.nearest_free(kind.size, Vector2i(floori(middle.x), floori(-middle.z)), Session.state)
	if cell.x < 0:
		_notice.say(I18n.t("ui.godot.no_room"))
		return
	var site: Site = Site.new(kind.size, func(at: Vector2i, turn: int) -> bool: return Session.send(DecorRules.PLACE, kind.id, BuildRules.move_payload(at, turn)))
	site.again = true
	_begin_placing(site, cell, DecorModel.instance(kind.id))
	_card.show_decorating(kind, _confirm_placing)


## [param look] false khi ngón tay còn giữ trên vật, để cảnh không trôi khỏi tay.
func _start_moving(id: String, look: bool = true) -> void:
	_card.close()
	var piece: Decoration = Session.state.decor.get(id)
	if piece != null:
		var site: Site = Site.new(Catalog.p1().decoration(piece.type_id).size, func(at: Vector2i, turn: int) -> bool: return Session.send(DecorRules.MOVE, id, BuildRules.move_payload(at, turn)))
		site.moving = id
		site.turn = piece.turn
		_decor.lifted = id
		_begin_placing(site, piece.cell, DecorModel.instance(piece.type_id), look)
		_card.show_placement(DecorModel.icon(piece.type_id), DecorRules.name_of(piece.type_id), _confirm_placing, true)
		return
	var building: BuildingState = Session.state.building(id)
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var spot: Site = Site.new(def.footprint, func(at: Vector2i, turn: int) -> bool: return Session.send(BuildRules.MOVE, id, BuildRules.move_payload(at, turn)))
	spot.moving = id
	spot.turn = building.rotation
	_begin_placing(spot, Vector2i(building.x, building.y), null, look)
	_card.show_placement(Art.building(def.id), I18n.name_of(def.name), _confirm_placing, true)


func _start_paving() -> void:
	Router.clear()
	_painter = RoadPainter.new()
	_objects.add_child(_painter)
	_painter.changed.connect(_card.redraw)
	_painter.refused.connect(func(code: String) -> void: _notice.say(I18n.error_text(code)))
	_camera.painting = true
	_terrain.set_placing(true)
	_hud.set_bottom_visible(false)
	_card.show_roads(_painter)


## [param shape] đứng trên khung chọn chỗ; công trình đang dời thì chính nó đi theo khung.
func _begin_placing(site: Site, cell: Vector2i, shape: Node3D = null, look: bool = true) -> void:
	_placing = site
	_camera.placing = true
	_terrain.set_placing(true)
	_ghost = Node3D.new()
	_mats[true] = _mat(Palette.HONEY, 0.5)
	_mats[false] = _mat(Palette.DANGER, 0.6)
	# Chỗ vướng thường nằm sau hoặc trong một ngôi nhà, nên khung đỏ hiện xuyên qua nó.
	(_mats[false].material_override as StandardMaterial3D).no_depth_test = true
	_shape = shape
	if shape != null:
		_ghost.add_child(shape)
	_objects.add_child(_ghost)
	_move_ghost(cell)
	if look:
		_camera.focus_on(_ghost.position)
	_hud.set_bottom_visible(false)


## Tấm lót rộng hơn chân công trình một chút để còn thấy quanh nó.
func _mat(color: Color, strength: float) -> MeshInstance3D:
	var side: float = _placing.size + 0.5
	var mat: MeshInstance3D = MeshKit.box(_ghost, color, Vector3(side, 0.1, side), Vector3.ZERO)
	var paint: StandardMaterial3D = StandardMaterial3D.new()
	paint.albedo_color = Color(color, strength)
	paint.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	paint.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.material_override = paint
	mat.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return mat


func _move_ghost(cell: Vector2i) -> void:
	_ghost_cell = cell
	_ghost.position = DecorView.middle(cell, _placing.size) + Vector3(0, 0.05, 0)
	_face_ghost()
	_check_site()


func _face_ghost() -> void:
	if _shape != null:
		_shape.basis = DecorView.facing(_placing.turn)
	if _buildings.has(_placing.moving):
		var view := _buildings[_placing.moving]
		var before := view.position
		view.place(_ghost_cell, _placing.turn)
		if view.position != before:
			_on_camera_moved()


func _turn_ghost() -> void:
	_placing.turn = (_placing.turn + 90) % 360
	Juice.buzz(10)
	_face_ghost()


## Khung đỏ và lý do bằng chữ khi chỗ đang chọn không đặt được.
func _check_site() -> void:
	if _placing == null:
		return
	var reason: String = BuildRules.blocked_text(Rect2i(_ghost_cell, Vector2i.ONE * _placing.size), Session.state, _placing.moving)
	for free: bool in _mats:
		_mats[free].visible = free == reason.is_empty()
	_card.blocked = reason


func _fits(cell: Vector2i) -> bool:
	return BuildRules.is_free(Rect2i(cell, Vector2i.ONE * _placing.size), Session.state, _placing.moving)


## Món vừa đặt đã đứng ở ô đang chọn thì khung chuyển sang ô trống kế bên để đặt tiếp.
func _find_next_site() -> void:
	if _placing == null or not _placing.again or not _card.blocked.is_empty() or _fits(_ghost_cell):
		return
	AudioManager.play(AudioManager.Cue.TAP)
	var cell: Vector2i = BuildRules.nearest_free(_placing.size, _ghost_cell, Session.state)
	if cell.x < 0:
		_card.close()
	else:
		_move_ghost(cell)
		_camera.focus_on(_ghost.position)


func _confirm_placing() -> void:
	if _placing.send.call(_ghost_cell, _placing.turn) and not _placing.again:
		# Giữ hình ở chỗ mới trong lúc chờ; bản đảo kế tiếp của máy chủ quyết định.
		_placing.moving = ""
		_card.close()


func _on_card_closed() -> void:
	if _camera.moved.is_connected(_follow_card):
		_camera.moved.disconnect(_follow_card)
		get_viewport().size_changed.disconnect(_follow_card)
	_card_target = null
	_menu.shut()
	_select("")
	if _painter != null:
		_painter.queue_free()
		_painter = null
		_camera.painting = false
		_terrain.set_placing(false)
	if _placing != null:
		var building: BuildingState = Session.state.building(_placing.moving)
		if building != null:
			_buildings[building.id].place(Vector2i(building.x, building.y), building.rotation)
		_placing = null
		_mats.clear()
		_card.blocked = ""
		_decor.lifted = ""
		_camera.placing = false
		_ghost.queue_free()
		_ghost = null
		_shape = null
		_terrain.set_placing(false)
		# Sau khi hủy hoặc gửi lệnh dời, bong bóng có thể đổi chỗ dù camera đứng yên.
		_on_camera_moved()
	_hud.set_bottom_visible(true)


func _on_screen_opened(screen: Control) -> void:
	_card.close()
	# HUD lộ ra quanh mép cửa sổ làm rối mắt và không chạm được.
	_hud.hide()
	# Trận đấu chiếm cả màn hình, nên HUD đảo nghỉ tới khi trận đóng.
	if screen is BattleScreen:
		_hud_host.hide()
		screen.tree_exited.connect(_on_battle_closed)


func _on_battle_closed() -> void:
	# Trận mới có thể đã thay trận cũ trước khi trận cũ rời cây.
	if is_inside_tree() and Router.current() != "battle":
		BattleWatch.close(Session.state)
		_hud.refresh(Session.state)
		_hud_host.show()
		_camera.make_current()
		AudioManager.play_island()


# ── Phản hồi sau biên nhận ──────────────────────────────────────────────────

func _on_receipt(receipt: CommandReceipt) -> void:
	if _painter != null:
		_painter.reset()
	if receipt.battle != null:
		BattleScreen.play(receipt.battle)
		return
	for id: String in receipt.satiety_after:
		if _dragons.has(id):
			_dragons[id].eat()
			_needs.fed(id)
	if receipt.buildings_collected > 0 and Router.depth() == 0:
		var order: int = 0
		for id: String in _drained_from:
			_hud.fly(Catalog.p1().building(_buildings[id].type_id).produces, _drained_from[id], order)
			order += 1
	var text: String = ReceiptText.of(receipt, Session.state)
	if not text.is_empty():
		_notice.say(text)
	elif Session.state.account.tutorial_done or receipt.started_job == null:
		_show_gains(receipt)
	if receipt.new_dragon != null and receipt.tutorial_event.is_empty():
		_hatched = receipt
		Router.clear()
		Router.open("reveal")
	if receipt.tutorial_event == "egg_hatched" and TutorialFlow.first_dragon(Session.state) != null:
		_meet_first_dragon()
	if receipt.tutorial_event == "dragon_1_id":
		for id: String in _dragons:
			_dragons[id].cheer()


## Trứng hiếm thì mở bảng mừng, còn lại thì bật thẻ ngay chỗ vừa chạm.
func _show_gains(receipt: CommandReceipt) -> void:
	# Quà của hình tiến hóa mới đã nằm sẵn trong cảnh nhận hình, cảnh đó mở ở cuối khung hình này.
	if not receipt.dragon_xp.is_empty() and not receipt.item_delta.is_empty():
		await get_tree().process_frame
		if not is_inside_tree() or Router.is_open("evolved"):
			return
	var list: Array[Reward] = ReceiptText.gains(receipt)
	var egg: EggState = ReceiptText.rare_egg(receipt)
	if egg != null:
		Router.open("reward", {"egg": egg, "rewards": list})
	elif not list.is_empty():
		var at: Vector2 = get_viewport().get_mouse_position()
		# Quà của rồng ra đi đợi tiễn xong mới hiện.
		if Router.is_open("farewell"):
			await Router.changed
			# Đảo đóng trong lúc còn tiễn rồng.
			if not _gains.is_inside_tree():
				return
		_gains.pop(list, at, Router.depth() > 0 or _levels.visible)


func _make_reveal() -> Control:
	var reveal: HatchReveal = HatchReveal.new(_hatched, _step != null)
	if _step != null:
		# Lời chào đợi cảnh nở xong mới hiện.
		_tutorial.modulate.a = 0.0
		reveal.tree_exited.connect(_tutorial.set_modulate.bind(Color.WHITE))
	return reveal


## Rồng Mộc đầu tiên nở: hoạt cảnh rút gọn rồi rồng mới chào (S04 bước 6).
func _meet_first_dragon() -> void:
	_hatched = CommandReceipt.new()
	_hatched.new_dragon = TutorialFlow.first_dragon(Session.state)
	_hatched.codex_first = true
	Router.open("reveal")


func _on_rejected(code: String) -> void:
	_sync_buildings(Session.state)
	var target: String = NextStep.screen(code, Router.current())
	# Đang vẽ đường thì mở màn khác là mất các ô vừa vẽ.
	if target.is_empty() or _painter != null:
		_notice.say(I18n.error_text(code), 3.0)
	else:
		_notice.offer(I18n.error_text(code), I18n.t(NextStep.TITLES[target]), Router.open.bind(target))


func _on_language(_locale: String) -> void:
	UiKit.clear(_hud)
	_hud.rebuild()
	_on_state(Session.state)

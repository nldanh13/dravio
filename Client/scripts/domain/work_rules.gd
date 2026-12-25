class_name WorkRules
extends RefCounted
## Rồng giúp sản xuất (D11.19–24) và giúp thợ xây (D04.20–23) theo D05-Detail §5, để hiển thị trước. Máy chủ quyết định cuối cùng.

const ASSIGN: String = "dragon.assign_task"
const HELP: String = "building.assign_dragon"
const CREW: String = "building.assign_builder"
const REST: String = "dragon.rest"
const RENAME: String = "dragon.rename"
const KIND: String = "production"
const BUILD_KIND: String = "build"
## Mốc hết giờ của ca làm khi kho công trình đầy: rồng nghỉ tại chỗ, không tốn năng lượng.
const WAITING: int = 9223372036854775807
const MIN_ENERGY: int = 40
const MIN_SATIETY: int = 25
const TIRED: int = 20
const MAX_BONUS: int = 10000
## Trần phần một con rồng thêm được (D24.07, D11-Detail §5).
const MAX_HELP: int = 5000
const MAX_BUILD_HELP: int = 3000


static func is_open(building: BuildingState, state: IslandState) -> bool:
	return state.account.tutorial_done and building.is_producer() and not Catalog.p1().building(building.type_id).produces.is_empty()


## Đang giúp ở một công trình trên đảo thì gọi về được ngay.
static func can_recall(dragon: DragonState) -> bool:
	return dragon.task != null and (dragon.task.kind == KIND or dragon.task.kind == BUILD_KIND)


static func is_waiting(task: DragonState.Task) -> bool:
	return task.kind == KIND and task.end_at == WAITING


## Phần thêm nếu con rồng này làm ngay bây giờ: 10% mỗi sao, rồng nhỏ và rồng đói giúp ít hơn, kỹ năng lao động và bùa giúp thêm.
static func bonus(dragon: DragonState, state: IslandState) -> int:
	var full: int = 1000 * GeneRules.work_stars(dragon, "production")
	match dragon.age:
		DragonState.Age.BABY: full = full * 50 / 100
		DragonState.Age.JUVENILE: full = full * 75 / 100
	full = mini(MAX_HELP, full + SkillRules.work_bonus(dragon, "production_bonus_pct") + GearRules.work_bonus(dragon, "production_pct", state))
	if dragon.satiety < 10:
		return 0
	return full * 50 / 100 if dragon.satiety < MIN_SATIETY else full


## Phần tốc độ xây thêm: 10% tới 30% theo sao, rồng nhỏ chưa giúp được. [param fresh] là việc xây mới.
static func build_bonus(dragon: DragonState, state: IslandState, fresh: bool = false) -> int:
	if dragon.age == DragonState.Age.BABY or dragon.satiety < 10:
		return 0
	var full: int = 500 + 500 * GeneRules.work_stars(dragon, "build")
	if dragon.age == DragonState.Age.JUVENILE:
		full = full * 75 / 100
	full = mini(MAX_BUILD_HELP, full + SkillRules.work_bonus(dragon, "build_bonus_pct", fresh) + GearRules.work_bonus(dragon, "build_pct", state))
	return full * 50 / 100 if dragon.satiety < MIN_SATIETY else full


## Giờ xong mới nếu con rồng này giúp từ bây giờ; nó mệt giữa chừng thì phần còn lại thợ tự làm.
static func end_with(job: JobState, dragon: DragonState, now: int, state: IslandState) -> int:
	var basis: int = 10000 + 100 * ResearchRules.total("build_speed", state)
	var gain: int = build_bonus(dragon, state, job.kind == JobState.Kind.BUILD)
	var left: int = maxi(0, job.end_at - now)
	var shift: int = (dragon.energy - TIRED) * 3600 / 6
	var done: int = shift * (basis + gain) / basis
	return now + ((left * basis + basis + gain - 1) / (basis + gain) if done >= left else shift + left - done)


## Tốc độ của chừng này thợ trên một việc so với một thợ, phần trăm (D04-Detail §2.2).
static func crew_speed(builders: int) -> int:
	var speeds: Array = Catalog.p1().rules["crew_speed"]
	return int(speeds[builders - 1])


static func can_join(building_id: String, state: IslandState) -> bool:
	var speeds: Array = Catalog.p1().rules["crew_speed"]
	return state.free_builders() > 0 and state.work_crews.get(building_id, 1) < speeds.size()


## Lệnh gọi một thợ rảnh trở lại việc đang tạm dừng.
static func resume(building_id: String) -> Callable:
	return Session.send.bind(CREW, building_id, "count=1")


static func percent_text(value: int) -> String:
	return "+%s%%" % (str(value / 100) if value % 100 == 0 else I18n.decimal(value / 100.0))


## Khóa chữ nói vì sao rồng chưa nhận việc được, rỗng nếu được.
static func block(dragon: DragonState, project: bool = false) -> String:
	if dragon.task != null or dragon.evolving:
		return "ui.reason.busy"
	if project and dragon.age == DragonState.Age.BABY:
		return "ui.work.young"
	if dragon.satiety < MIN_SATIETY:
		return "ui.work.hungry"
	return "ui.work.tired" if dragon.energy < MIN_ENERGY else ""


static func is_fresh(building_id: String, state: IslandState) -> bool:
	var job: JobState = state.construction_job(building_id)
	return job != null and job.kind == JobState.Kind.BUILD


## Rồng trên đảo trừ con đang làm ở đây: con nhận việc được trước, giúp nhiều trước.
static func candidates(building_id: String, state: IslandState, project: bool = false) -> Array[DragonState]:
	var posts: Dictionary[String, WorkPost] = state.work_projects if project else state.work_posts
	var here: String = posts[building_id].dragon_id if posts.has(building_id) else ""
	var out: Array[DragonState] = state.dragons.filter(func(dragon: DragonState) -> bool: return dragon.id != here)
	var fresh: bool = project and is_fresh(building_id, state)
	out.sort_custom(func(a: DragonState, b: DragonState) -> bool:
		var free_a: bool = block(a, project).is_empty()
		if free_a != block(b, project).is_empty():
			return free_a
		var gain_a: int = build_bonus(a, state, fresh) if project else bonus(a, state)
		var gain_b: int = build_bonus(b, state, fresh) if project else bonus(b, state)
		if gain_a != gain_b:
			return gain_a > gain_b
		return a.energy > b.energy if a.energy != b.energy else a.id < b.id)
	return out


## Một chỗ rồng có thể nhận việc: việc đang xây ([member job]) hoặc công trình sản xuất.
class Site extends RefCounted:
	var building: BuildingState
	var job: JobState
	## Con đang giữ chỗ; rỗng nếu còn trống.
	var helper: String = ""
	## Khóa chữ nói vì sao con này chưa vào đây được.
	var block: String = ""

	func key() -> String:
		return building.id + ("/build" if job != null else "")


## Mọi chỗ làm trên đảo cho một con rồng: vào được trước, còn trống trước, việc đang xây trước.
static func sites(dragon: DragonState, state: IslandState, now: int) -> Array[Site]:
	var out: Array[Site] = []
	for building: BuildingState in state.buildings:
		var job: JobState = state.construction_job(building.id)
		if job != null and state.account.tutorial_done and not job.is_paused() and job.seconds_left(now) > SpecRules.free_seconds(state):
			out.append(_site(building, job, state.work_projects.get(building.id), dragon))
		if building.level > 0 and is_open(building, state):
			out.append(_site(building, null, state.work_posts.get(building.id), dragon))
	var order: Array[Site] = out.duplicate()
	out.sort_custom(func(a: Site, b: Site) -> bool:
		if a.block.is_empty() != b.block.is_empty():
			return a.block.is_empty()
		if a.helper.is_empty() != b.helper.is_empty():
			return a.helper.is_empty()
		if (a.job != null) != (b.job != null):
			return a.job != null
		return order.find(a) < order.find(b))
	return out


## Nơi con rồng này nhận việc được ngay, mỗi công trình một chỗ tốt nhất, để thắp sáng trên đảo.
static func lit(dragon: DragonState, state: IslandState, now: int) -> Dictionary[String, Site]:
	var out: Dictionary[String, Site] = {}
	if dragon != null:
		for site: Site in sites(dragon, state, now):
			if site.block.is_empty() and not out.has(site.building.id):
				out[site.building.id] = site
	return out


## Phần con rồng này thêm được ở một chỗ.
static func gain(site: Site, dragon: DragonState, state: IslandState) -> int:
	return bonus(dragon, state) if site.job == null else build_bonus(dragon, state, site.job.kind == JobState.Kind.BUILD)


static func send(site: Site, dragon_id: String) -> void:
	if site.job != null:
		Session.send(HELP, site.building.id, "dragon=" + dragon_id)
	else:
		Session.send(ASSIGN, dragon_id, payload(site.building.id))


static func _site(building: BuildingState, job: JobState, post: WorkPost, dragon: DragonState) -> Site:
	var site: Site = Site.new()
	site.building = building
	site.job = job
	site.helper = post.dragon_id if post != null else ""
	site.block = block(dragon, job != null)
	return site


## Sản lượng mỗi giờ của công trình khi có phần thêm này từ rồng.
static func rate(building: BuildingState, extra: int, state: IslandState) -> int:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var others: int = 100 * (ResearchRules.total(def.produces + "_production", state) + SpecRules.value(building.id, "production_pct", state))
	return roundi(def.level(building.level).rate * 1000) * (MAX_BONUS + mini(MAX_BONUS, others + extra)) / MAX_BONUS / 1000


static func payload(building_id: String) -> String:
	return "building=" + building_id

class_name WorkRules
extends RefCounted
## Rồng giúp sản xuất (D11.19–24, D05-Detail §5) để hiển thị trước. Máy chủ quyết định cuối cùng.

const ASSIGN: String = "dragon.assign_task"
const REST: String = "dragon.rest"
const RENAME: String = "dragon.rename"
const KIND: String = "production"
## Mốc hết giờ của ca làm khi kho công trình đầy: rồng nghỉ tại chỗ, không tốn năng lượng.
const WAITING: int = 9223372036854775807
const MIN_ENERGY: int = 40
const MIN_SATIETY: int = 25
const MAX_BONUS: int = 10000


static func is_open(building: BuildingState, state: IslandState) -> bool:
	return state.account.tutorial_done and building.is_producer() and not Catalog.p1().building(building.type_id).produces.is_empty()


static func is_waiting(task: DragonState.Task) -> bool:
	return task.kind == KIND and task.end_at == WAITING


## Phần thêm nếu con rồng này làm ngay bây giờ: 10% mỗi sao, rồng nhỏ và rồng đói giúp ít hơn.
static func bonus(dragon: DragonState) -> int:
	var full: int = 1000 * Catalog.p1().species(dragon.species_id).work
	match dragon.age:
		DragonState.Age.BABY: full = full * 50 / 100
		DragonState.Age.JUVENILE: full = full * 75 / 100
	if dragon.satiety < 10:
		return 0
	return full * 50 / 100 if dragon.satiety < MIN_SATIETY else full


static func percent_text(value: int) -> String:
	return "+%s%%" % (str(value / 100) if value % 100 == 0 else I18n.decimal(value / 100.0))


## Khóa chữ nói vì sao rồng chưa nhận việc được, rỗng nếu được.
static func block(dragon: DragonState) -> String:
	if dragon.task != null or dragon.evolving:
		return "ui.reason.busy"
	if dragon.satiety < MIN_SATIETY:
		return "ui.work.hungry"
	return "ui.work.tired" if dragon.energy < MIN_ENERGY else ""


## Rồng trên đảo trừ con đang làm ở đây: con nhận việc được trước, giúp nhiều trước.
static func candidates(building_id: String, state: IslandState) -> Array[DragonState]:
	var here: String = state.work_posts[building_id].dragon_id if state.work_posts.has(building_id) else ""
	var out: Array[DragonState] = state.dragons.filter(func(dragon: DragonState) -> bool: return dragon.id != here)
	out.sort_custom(func(a: DragonState, b: DragonState) -> bool:
		var free_a: bool = block(a).is_empty()
		if free_a != block(b).is_empty():
			return free_a
		var gain_a: int = bonus(a)
		var gain_b: int = bonus(b)
		if gain_a != gain_b:
			return gain_a > gain_b
		return a.energy > b.energy if a.energy != b.energy else a.id < b.id)
	return out


## Sản lượng mỗi giờ của công trình khi có phần thêm này từ rồng.
static func rate(building: BuildingState, extra: int, state: IslandState) -> int:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var others: int = 100 * (ResearchRules.total(def.produces + "_production", state) + SpecRules.value(building.id, "production_pct", state))
	return roundi(def.level(building.level).rate * 1000) * (MAX_BONUS + mini(MAX_BONUS, others + extra)) / MAX_BONUS / 1000


static func payload(building_id: String) -> String:
	return "building=" + building_id

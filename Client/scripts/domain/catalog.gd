class_name Catalog
extends RefCounted
## Bảng P1 và công trình Học viện, chỉ đọc, sinh từ GameData bằng tools/generate-catalog.mjs. Máy chủ vẫn kiểm lại mọi điều kiện.

const PATH: String = "res://data/catalog.json"
## Cạnh lưới đảo. Vùng mở nằm giữa đảo; 32 ô ở Nhà chính 1–4.
const ISLAND_SIZE: int = 64
const UNLOCKED_GRID: int = 32

class BuildingLevel extends RefCounted:
	var min_hq: int = 1
	var cost: Dictionary[String, int] = {}
	var seconds: int = 0
	var rate: int = 0
	var capacity: int = 0
	## Phần mỗi tài nguyên cơ bản được Kho giữ an toàn.
	var protection: int = 0

class Building extends RefCounted:
	var id: String = ""
	var name: Text2
	var footprint: int = 3
	var unlock_hq: int = 1
	var produces: String = ""
	var prebuilt: bool = false
	var first_build_free: bool = false
	var max_instances: int = 1
	var second_hq: int = 0
	var second_cost: Dictionary[String, int] = {}
	var levels: Array[BuildingLevel] = []

	func level(number: int) -> BuildingLevel:
		return levels[number - 1] if number >= 1 and number <= levels.size() else null

	func max_at(hq: int) -> int:
		return max_instances if second_hq == 0 or hq >= second_hq else 1

	func build_cost(existing: int) -> Dictionary[String, int]:
		if existing > 0:
			return second_cost
		var free: Dictionary[String, int] = {}
		return free if first_build_free else levels[0].cost

class Species extends RefCounted:
	var id: String = ""
	var name: Text2
	var element: String = ""
	var size: String = ""
	var color: Color = Color.WHITE
	var accent: Color = Color.WHITE
	var family: String = ""
	var rarity: String = "Common"
	## Thời gian ấp ở độ hiếm Phổ thông.
	var hatch_seconds: int = 0
	var niche: Text2
	## Nguồn trứng: tutorial, PVE_00n hoặc QST_00n.
	var source: String = ""
	var source_hq: int = 0
	var source_previous: String = ""
	## Sao hỗ trợ sản xuất, 1–5.
	var work: int = 0
	## Sao hỗ trợ xây, 1–5.
	var build: int = 0

class Family extends RefCounted:
	var id: String = ""
	var name: Text2
	var compatible: PackedStringArray = []

class ItemSource extends RefCounted:
	var kind: String = ""
	## Số màn PvE, 0 với nguồn khác.
	var stage: int = 0

class Item extends RefCounted:
	var id: String = ""
	var name: Text2
	var category: String = ""
	var action: String = ""
	## Giây rút ngắn của vật phẩm tăng tốc.
	var seconds: int = 0
	## Ngọc: chỉ số và phần trăm cộng cho rồng đang mặc.
	var stat: String = ""
	var percent: int = 0
	var sources: Array[ItemSource] = []

class Skill extends RefCounted:
	var id: String = ""
	var name: Text2
	var description: Text2
	var kind: String = ""
	var effect: String = ""
	var values: PackedFloat64Array = []
	var cooldowns: PackedFloat64Array = []
	var scroll: String = ""
	## Chỉ có tác dụng với tài nguyên này, rỗng là mọi loại.
	var only: String = ""

class Gear extends RefCounted:
	var id: String = ""
	var name: Text2
	var slot: String = ""
	var rarity: String = "Common"
	var min_level: int = 1
	var stat: String = ""
	var value: int = 0
	var percent: bool = false
	var steps: PackedInt32Array = []
	var families: PackedStringArray = []
	## Món bậc trên mà ba món cùng loại ghép thành được.
	var upgrades: PackedStringArray = []
	## Ô ngọc, số chỉ số phụ và các chỉ số có thể ra; món P1 không có.
	var sockets: int = 0
	var lines: int = 0
	var options: PackedStringArray = []

class Recipe extends RefCounted:
	var id: String = ""
	var station: String = ""
	var inputs: Dictionary[String, int] = {}
	var gold: int = 0
	## Đầu ra là vật phẩm hoặc trang bị, trường còn lại rỗng.
	var item: String = ""
	var gear: String = ""
	var qty: int = 1
	var batch_max: int = 1
	var min_hq: int = 1
	## Chỉ hiện khi máy chủ mở trang bị bậc cao; [member blueprint] cần thêm bản vẽ.
	var forge: bool = false
	var blueprint: bool = false

class Quest extends RefCounted:
	var id: String = ""
	var tab: String = "main"
	var event: String = ""
	var threshold: int = 1
	## Chỉ có khi máy chủ mở quà tuần thêm.
	var extra: bool = false
	var previous: String = ""
	var name: Text2
	var rewards: Array[Reward] = []

## Một loại chướng ngại trên đảo.
class ObstacleKind extends RefCounted:
	var id: String = ""
	var size: int = 1
	var gold: int = 0
	var seconds: int = 0
	var resource: String = ""
	var amount: int = 0
	## Nhân cả giá và phần nhận, theo thời đại I–V.
	var era_factors: Array[float] = []

## Một món trang trí mua được.
class DecorKind extends RefCounted:
	var id: String = ""
	var size: int = 1
	var gold: int = 0
	var hq: int = 1

## Một nhánh tiến hóa bậc đầu của một loài.
class Evolution extends RefCounted:
	var id: String = ""
	var name: Text2
	var species_id: String = ""
	var branch: String = ""
	## Bậc, từ 1. [member from] là hình phải có trước, rỗng với bậc một.
	var tier: int = 1
	var from: String = ""
	## Tiềm năng cần có và mức tối thiểu, rỗng nếu bậc này không đòi; [member base] là mức sẵn có của loài.
	var gene: String = ""
	var least: int = 0
	var base: int = 0
	## Phần trăm cộng vào từng chỉ số.
	var gains: Dictionary[String, int] = {}
	var tint: Color
	var accent: Color

## Một cỡ của đảo và giá để mở tới đó.
class LandStep extends RefCounted:
	var grid: int = 0
	var hq: int = 1
	var seconds: int = 0
	var cost: Dictionary[String, int] = {}

## Một bước của Hành trình đầu tiên.
class JourneyStep extends RefCounted:
	var id: String = ""
	var number: int = 0
	var event: String = ""
	var rewards: Array[Reward] = []
	## Thợ xây thứ mấy được mở, 0 nếu không.
	var builder: int = 0

## Một chuỗi thành tựu cùng loại; mỗi mốc là một bậc.
class Achievement extends RefCounted:
	var event: String = ""
	var steps: Array[Milestone] = []

class Milestone extends RefCounted:
	var id: String = ""
	var goal: int = 0
	var rewards: Array[Reward] = []

static var _instance: Catalog

var buildings: Array[Building] = []
var quests: Array[Quest] = []
var species_list: Array[Species] = []
var families: Array[Family] = []
var items: Array[Item] = []
var recipes: Array[Recipe] = []
var achievements: Array[Achievement] = []
var journey: Array[JourneyStep] = []
var obstacles: Array[ObstacleKind] = []
## Các cỡ đảo từ nhỏ tới lớn, cỡ đầu có sẵn.
var land_steps: Array[LandStep] = []
## Cấp Nhà chính mở từng ô bố cục đảo, và giờ chờ giữa hai lần đổi.
var layout_hq: Array[int] = []
var layout_cooldown: int = 0
## Bảng thành thạo và hiệp đồng nguyên tố; xem MasteryRules.
var mastery: Dictionary = {}
## Trạng thái và phản ứng nguyên tố mà trận đấu áp dụng, đọc bằng [StatusRules].
var battle_statuses: Array = []
var battle_reactions: Array = []
## Vàng cho một ô đường mới, theo thời đại I–V.
var road_prices: Array[int] = []
var decorations: Array[DecorKind] = []
## Lịch bốn sự kiện tuần; xem FestivalRules.
var festivals: Dictionary = {}
var evolutions: Array[Evolution] = []
var _evolutions: Dictionary[String, Evolution] = {}
## Hình của từng kiểu gen ngoại hình theo loài, [GeneLook] đọc.
var phenotypes: Dictionary = {}
## Hằng số luật ấp, lai, kỹ năng, trang bị. Các lớp *Rules đọc, màn hình không đọc thẳng.
var rules: Dictionary = {}
## Quà tuần và bản vẽ của trang bị bậc cao.
var forge: Dictionary = {}
## Cuộn tặng theo màn và cuộn chọn mỗi tuần, [ScrollRules] đọc.
var scrolls: Dictionary = {}
var _species: Dictionary[String, Species] = {}
var _items: Dictionary[String, Item] = {}
var skills: Array[Skill] = []
var _skills: Dictionary[String, Skill] = {}
var _scrolls: Dictionary[String, Skill] = {}
var _gear: Dictionary[String, Gear] = {}
## "loài A|loài B" (theo thứ tự chữ) → loài con và phần vạn.
var _breeding: Dictionary[String, Dictionary] = {}


static func p1() -> Catalog:
	if _instance == null:
		_instance = Catalog.new()
	return _instance


func _init() -> void:
	var source: JSON = load(PATH)
	var root: Dictionary = source.data
	for row: Dictionary in root["buildings"]:
		buildings.append(_read_building(row))
	buildings.append(_read_building(ResearchCatalog.academy_row()))
	for row: Dictionary in root["species"]:
		var species: Species = Species.new()
		species.id = str(row["id"])
		species.name = _name(row)
		species.element = str(row["element"])
		species.size = str(row["size"])
		var colors: Array = row["colors"]
		species.color = Color(str(colors[0]))
		species.accent = Color(str(colors[1]))
		species.family = str(row["family"])
		species.rarity = str(row["rarity"])
		species.hatch_seconds = to_int(row["hatch_seconds"])
		species.niche = _text(row["niche"])
		species.source = str(row["source"])
		species.source_hq = to_int(row["source_hq"])
		species.source_previous = str(row["source_previous"])
		species.work = to_int(row["work"])
		species.build = to_int(row["build"])
		_species[species.id] = species
		species_list.append(species)
	for row: Dictionary in root["families"]:
		var family: Family = Family.new()
		family.id = str(row["id"])
		family.name = _name(row)
		family.compatible = _strings(row["compatible"])
		families.append(family)
	for row: Dictionary in root["items"]:
		var item: Item = _read_item(row)
		items.append(item)
		_items[item.id] = item
	for row: Dictionary in root["skills"]:
		var skill: Skill = _read_skill(row)
		skills.append(skill)
		_skills[skill.id] = skill
		_scrolls[skill.scroll] = skill
	for row: Dictionary in root["gear"]:
		var gear_def: Gear = _read_gear(row)
		_gear[gear_def.id] = gear_def
	for row: Dictionary in root["recipes"]:
		recipes.append(_read_recipe(row))
	for row: Dictionary in root["breeding"]:
		var parents: PackedStringArray = _strings(row["parents"])
		_breeding[_pair(parents[0], parents[1])] = amounts(row["children"])
	for row: Dictionary in root["achievements"]:
		var series: Achievement = Achievement.new()
		series.event = str(row["event"])
		for item: Dictionary in row["steps"]:
			var step: Milestone = Milestone.new()
			step.id = str(item["id"])
			step.goal = to_int(item["goal"])
			step.rewards = read_rewards(item["reward"])
			series.steps.append(step)
		achievements.append(series)
	forge = root["forge"]
	festivals = root["festivals"]
	scrolls = root["scrolls"]
	rules = root["rules"]
	phenotypes = root["phenotypes"]
	for row: Dictionary in root["quests"]:
		var quest: Quest = Quest.new()
		quest.id = str(row["id"])
		quest.tab = str(row["tab"])
		quest.event = str(row["event"])
		quest.threshold = to_int(row["threshold"])
		quest.previous = str(row["previous"])
		quest.extra = row.get("extra", false) == true
		quest.name = _name(row)
		quest.rewards = read_rewards(row["reward"])
		quests.append(quest)
	for row: Dictionary in root["journey"]:
		var step: JourneyStep = JourneyStep.new()
		step.id = str(row["id"])
		step.number = journey.size() + 1
		step.event = str(row["event"])
		step.rewards = read_rewards(row["reward"])
		step.builder = to_int(row["builder"])
		journey.append(step)
	for row: Dictionary in root["obstacles"]:
		var kind: ObstacleKind = ObstacleKind.new()
		kind.id = str(row["id"])
		kind.size = to_int(row["size"])
		kind.gold = to_int(row["gold"])
		kind.seconds = to_int(row["seconds"])
		kind.resource = str(row["resource"])
		kind.amount = to_int(row["amount"])
		kind.era_factors.assign(row["era_factors"] as Array)
		obstacles.append(kind)
	for row: Dictionary in root["land"]:
		var step: LandStep = LandStep.new()
		step.grid = to_int(row["grid"])
		step.hq = to_int(row["hq"])
		step.seconds = to_int(row["seconds"])
		step.cost = amounts(row["cost"])
		land_steps.append(step)
	for level: float in root["layouts"]["hq"]:
		layout_hq.append(int(level))
	layout_cooldown = to_int(root["layouts"]["cooldown"])
	mastery = root["mastery"]
	battle_statuses = root["battle_statuses"]
	battle_reactions = root["battle_reactions"]
	for price: float in root["road_prices"]:
		road_prices.append(int(price))
	for row: Dictionary in root["decorations"]:
		var piece: DecorKind = DecorKind.new()
		piece.id = str(row["id"])
		piece.size = to_int(row["size"])
		piece.gold = to_int(row["gold"])
		piece.hq = to_int(row["hq"])
		decorations.append(piece)
	for row: Dictionary in root["evolutions"]:
		var node: Evolution = Evolution.new()
		node.id = str(row["id"])
		node.name = Text2.new(str(row["name"][0]), str(row["name"][1]))
		node.species_id = str(row["species"])
		node.branch = str(row["branch"])
		node.tier = to_int(row["tier"])
		node.from = str(row["from"])
		if row.has("gene"):
			node.gene = str(row["gene"])
			node.least = to_int(row["least"])
			node.base = to_int(row["base"])
		var gains: Dictionary = row["gains"]
		for stat: String in gains:
			node.gains[stat] = to_int(gains[stat])
		node.tint = Color(str(row["tint"]))
		node.accent = Color(str(row["accent"]))
		evolutions.append(node)
		_evolutions[node.id] = node


func building(type_id: String) -> Building:
	for item: Building in buildings:
		if item.id == type_id:
			return item
	return null


func obstacle(type_id: String) -> ObstacleKind:
	for kind: ObstacleKind in obstacles:
		if kind.id == type_id:
			return kind
	return null


func decoration(type_id: String) -> DecorKind:
	for kind: DecorKind in decorations:
		if kind.id == type_id:
			return kind
	return null


## Nhánh tiến hóa theo mã; null với hình gốc.
func evolution(id: String) -> Evolution:
	return _evolutions.get(id)


func species(id: String) -> Species:
	return _species.get(id)


func family(id: String) -> Family:
	for item: Family in families:
		if item.id == id:
			return item
	return null


func item(id: String) -> Item:
	return _items.get(id)


func item_name(id: String) -> Text2:
	return _items[id].name if _items.has(id) else Text2.new(id)


func skill(id: String) -> Skill:
	return _skills.get(id)


func skill_of_scroll(item_id: String) -> Skill:
	return _scrolls.get(item_id)


func gear(id: String) -> Gear:
	return _gear.get(id)


func recipe(id: String) -> Recipe:
	for item: Recipe in recipes:
		if item.id == id:
			return item
	return null


## Loài con → phần vạn; rỗng nếu cặp loài không lai được.
func offspring(a: String, b: String) -> Dictionary[String, int]:
	var none: Dictionary[String, int] = {}
	return _breeding.get(_pair(a, b), none)


static func _pair(a: String, b: String) -> String:
	return a + "|" + b if a <= b else b + "|" + a


static func _read_item(row: Dictionary) -> Item:
	var item: Item = Item.new()
	item.id = str(row["id"])
	item.name = _name(row)
	item.category = str(row["category"])
	item.action = str(row["action"])
	item.seconds = to_int(row["seconds"])
	item.stat = str(row.get("stat", ""))
	item.percent = to_int(row.get("percent", 0))
	for entry: Array in row["sources"]:
		var source: ItemSource = ItemSource.new()
		source.kind = str(entry[0])
		source.stage = to_int(entry[1])
		item.sources.append(source)
	return item


static func _read_skill(row: Dictionary) -> Skill:
	var skill: Skill = Skill.new()
	skill.id = str(row["id"])
	skill.name = _name(row)
	skill.description = _text(row["description"])
	skill.kind = str(row["kind"])
	skill.effect = str(row["effect"])
	skill.values = PackedFloat64Array(row["values"] as Array)
	skill.cooldowns = PackedFloat64Array(row["cooldowns"] as Array)
	skill.scroll = str(row["scroll"])
	skill.only = str(row.get("only", ""))
	return skill


static func _read_gear(row: Dictionary) -> Gear:
	var gear: Gear = Gear.new()
	gear.id = str(row["id"])
	gear.name = _name(row)
	gear.slot = str(row["slot"])
	gear.rarity = str(row["rarity"])
	gear.min_level = to_int(row["min_level"])
	gear.stat = str(row["stat"])
	gear.value = to_int(row["value"])
	gear.percent = row["percent"] == true
	gear.steps = PackedInt32Array(row["steps"] as Array)
	gear.families = _strings(row["families"])
	gear.upgrades = _strings(row["upgrades"])
	gear.sockets = to_int(row.get("sockets", 0))
	gear.lines = to_int(row.get("lines", 0))
	gear.options = _strings(row.get("options", []))
	return gear


static func _read_recipe(row: Dictionary) -> Recipe:
	var recipe: Recipe = Recipe.new()
	recipe.id = str(row["id"])
	recipe.station = str(row["station"])
	recipe.inputs = amounts(row["inputs"])
	recipe.gold = to_int(row["gold"])
	recipe.item = str(row["item"])
	recipe.gear = str(row["gear"])
	recipe.qty = to_int(row["qty"])
	recipe.batch_max = to_int(row["batch_max"])
	recipe.min_hq = to_int(row["min_hq"])
	recipe.forge = row.get("forge", false) == true
	recipe.blueprint = row.get("blueprint", false) == true
	return recipe


static func _read_building(row: Dictionary) -> Building:
	var b: Building = Building.new()
	b.id = str(row["id"])
	b.name = _name(row)
	b.footprint = to_int(row["footprint"])
	b.unlock_hq = to_int(row["unlock_hq"])
	b.produces = str(row["produces"])
	b.prebuilt = row["prebuilt"] == true
	b.first_build_free = row["first_build_free"] == true
	b.max_instances = to_int(row["max_instances"])
	b.second_hq = to_int(row["second_hq"])
	b.second_cost = amounts(row["second_cost"])
	for entry: Dictionary in row["levels"]:
		var level: BuildingLevel = BuildingLevel.new()
		level.min_hq = to_int(entry["min_hq"])
		level.cost = amounts(entry["cost"])
		level.seconds = to_int(entry["seconds"])
		level.rate = to_int(entry["rate"])
		level.capacity = to_int(entry["capacity"])
		level.protection = to_int(entry.get("protection", 0))
		b.levels.append(level)
	return b


## Đọc một gói thưởng do generate-catalog.mjs ghi.
static func read_rewards(source: Dictionary) -> Array[Reward]:
	var out: Array[Reward] = []
	var resources: Dictionary[String, int] = amounts(source["resources"])
	for id: String in resources:
		out.append(_reward(Reward.Kind.RESOURCE, id, resources[id]))
	var items: Dictionary[String, int] = amounts(source["items"])
	for id: String in items:
		out.append(_reward(Reward.Kind.ITEM, id, items[id]))
	if not str(source["egg"]).is_empty():
		out.append(_reward(Reward.Kind.EGG, str(source["egg"]), 1))
	return out


static func _reward(kind: Reward.Kind, id: String, qty: int) -> Reward:
	var reward: Reward = Reward.new()
	reward.kind = kind
	reward.id = id
	reward.qty = qty
	return reward


static func _name(row: Dictionary) -> Text2:
	return _text(row["name"])


static func _text(pair: Array) -> Text2:
	return Text2.new(str(pair[0]), str(pair[1]))


static func _strings(source: Array) -> PackedStringArray:
	return PackedStringArray(source)


static func amounts(source: Dictionary) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for key: String in source:
		out[key] = to_int(source[key])
	return out


## JSON của Godot trả số dạng float.
static func to_int(value: float) -> int:
	return int(value)

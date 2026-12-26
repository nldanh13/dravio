class_name FxLibrary
extends RefCounted
## Đọc data/battle_fx.json: phong cách nguyên tố và công thức từng chiêu. Không vẽ gì.

const PATH: String = "res://data/battle_fx.json"
const SHADERS: String = "res://shaders/fx/"
## Những thứ vẽ được ngoài các hình trong "figures".
const SPECIAL: PackedStringArray = ["signature", "mark", "gather", "dust", "rise", "bolt"]
const PLACES: PackedStringArray = ["caster", "target", "each", "middle", "mouth"]
const KEYS: PackedStringArray = ["draw", "at", "size", "reach", "seconds", "delay", "stagger", "extra"]

## Nét riêng của từng nguyên tố trong shaders/fx/comet và residue; số thứ tự ở đây là uniform form.
const FORMS: PackedStringArray = ["fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark"]

## Nguyên tố sáng từ mức này trở lên thì cú trúng văng tia lửa kéo vệt.
const HOT: float = 0.8

## PLUS trở đi phải đứng thẳng để đọc được, các dạng trước đó xoay tùy ý.
enum Bit { DOT, SHARD, DROP, LEAF, PUFF, BUBBLE, PLUS, ARROW }

class Style extends RefCounted:
	var color: Color
	var core: Color
	## Màu khói khi đã nguội.
	var smoke: Color
	## Phần tự sáng của khói lửa, 0–1. Từ [constant HOT] trở lên thì văng tia lửa kéo vệt.
	var heat: float
	## Khói đặc (1) hay loãng (0).
	var thick: float
	var bit: Bit
	## Lực kéo hạt theo trục đứng, âm là rơi.
	var pull: float
	var rough: float
	## 0 thì hơi thở cuộn như khói, 1 thì kéo thành sợi như nước.
	var streak: float
	## Vị trí trong [constant FORMS]; phong cách không phải nguyên tố thì dùng hình của ánh sáng.
	var form: int
	var signature: String
	var mark: String

class Layer extends RefCounted:
	var draw: String
	var at: String = "caster"
	var size: float = 1.0
	var reach: bool = false
	var seconds: float = 1.0
	var delay: float = 0.0
	var stagger: float = 0.0
	var extra: bool = false

class Recipe extends RefCounted:
	var charge: Array[Layer] = []
	var hit: Array[Layer] = []

	func has(draw: String) -> bool:
		return (charge + hit).any(func(layer: Layer) -> bool: return layer.draw == draw)

static var _instance: FxLibrary

## Tên hình → cách đặt: ground, standing, floating, line.
var figures: Dictionary[String, String] = {}
var styles: Dictionary[String, Style] = {}
var recipes: Dictionary[String, Recipe] = {}
var _by_skill: Dictionary[String, String] = {}


static func main() -> FxLibrary:
	if _instance == null:
		_instance = FxLibrary.new()
	return _instance


func _init() -> void:
	var root: Dictionary = (load(PATH) as JSON).data
	figures.assign(root["figures"])
	_by_skill.assign(root["skills"])
	var rows: Dictionary = root["styles"]
	for id: String in rows:
		var row: Dictionary = rows[id]
		var made: Style = Style.new()
		made.color = Color(str(row["color"]))
		made.core = Color(str(row["core"]))
		made.smoke = Color(str(row.get("smoke", row["core"])))
		made.heat = row.get("heat", 0.5)
		made.thick = row.get("thick", 0.6)
		made.bit = Bit[str(row["bit"]).to_upper()]
		made.pull = row["pull"]
		made.rough = row["rough"]
		made.streak = row["streak"]
		made.form = FORMS.find(str(row.get("form", "light")))
		made.signature = str(row["signature"])
		made.mark = str(row["mark"])
		styles[id] = made
	var plans: Dictionary = root["recipes"]
	for id: String in plans:
		var recipe: Recipe = Recipe.new()
		recipe.charge = _layers(plans[id]["charge"])
		recipe.hit = _layers(plans[id]["hit"])
		recipes[id] = recipe


## Chiêu phun từ miệng: người đánh giữ thế và người trúng bị ép suốt lúc luồng còn phun.
func is_breath(skill_id: String) -> bool:
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(skill_id)
	if skill == null:
		return false
	var plan: Recipe = recipes.get(_by_skill.get(skill_id, skill.shape))
	return plan != null and plan.has("breath")


func style(id: String) -> Style:
	return styles.get(id, styles["light"])


## Công thức của một lượt ra đòn: riêng cho kỹ năng nếu có, không thì theo kiểu ra đòn.
func recipe(move: BattleReplay.Move, ranged: bool) -> Recipe:
	if move.phase != null:
		return recipes["phase"]
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
	if skill == null:
		return recipes["shot" if ranged else "basic"]
	return recipes[_by_skill.get(move.skill_id, skill.shape)]


## Kỹ năng hỗ trợ có màu theo tác dụng, đòn đánh theo nguyên tố của người ra đòn.
func style_for(move: BattleReplay.Move, element: String) -> Style:
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(move.skill_id)
	var effect: String = move.phase.action if move.phase != null else skill.effect if skill != null else ""
	if effect.contains("heal"):
		return style("heal")
	if effect.contains("shield"):
		return style("shield")
	if effect.contains("atk_buff"):
		return style("power")
	if effect.contains("def_buff"):
		return style("guard")
	return style(element)


static func _layers(rows: Array) -> Array[Layer]:
	var out: Array[Layer] = []
	for row: Dictionary in rows:
		var layer: Layer = Layer.new()
		for key: String in row:
			if KEYS.has(key):
				layer.set(key, row[key])
			else:
				push_error("Unknown effect key: " + key)
		out.append(layer)
	return out

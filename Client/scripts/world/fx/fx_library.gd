class_name FxLibrary
extends RefCounted
## Đọc data/battle_fx.json: phong cách nguyên tố và công thức từng chiêu. Không vẽ gì.

const PATH: String = "res://data/battle_fx.json"
const SHADERS: String = "res://shaders/fx/"
## Những thứ vẽ được ngoài các hình trong "figures".
const SPECIAL: PackedStringArray = ["signature", "mark", "gather", "dust", "rise", "bolt", "march", "roll"]
const PLACES: PackedStringArray = ["caster", "target", "each", "middle", "mouth"]
const KEYS: PackedStringArray = ["draw", "at", "size", "reach", "seconds", "delay", "stagger", "extra"]

## Núm chỉnh của một phong cách: [nhỏ nhất, lớn nhất, mặc định]. Không ghi trong styles thì lấy mặc định.
## Mỗi núm được đưa thẳng vào uniform cùng tên của mọi shader. Thêm núm mới: thêm một dòng ở đây và một uniform trong shader,
## phòng thử tự hiện thanh kéo.
const KNOBS: Dictionary[String, Array] = {
	# Cỡ chung của mọi hình và cỡ hạt.
	"scale": [0.5, 1.6, 1.0],
	"bits": [0.3, 2.0, 1.0],
	# Luồng phun: bề hẹp ở miệng, độ bung ở đích, tốc độ chảy.
	"mouth": [0.02, 0.25, 0.05],
	"spread": [0.15, 0.8, 0.46],
	"flow": [0.3, 2.0, 1.0],
	# Chất đất sét: viền sẫm dày hay mỏng, phần sáng nhiều hay ít.
	"outline": [0.0, 0.15, 0.045],
	"shine": [-0.3, 0.3, 0.0],
}
const STYLE_KEYS: PackedStringArray = ["color", "core", "heat", "bit", "pull", "rough", "form", "signature", "mark"]

## Nét riêng của từng nguyên tố trong shaders/fx/comet và residue; số thứ tự ở đây là uniform form.
const FORMS: PackedStringArray = ["fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark"]

## Nguyên tố sáng từ mức này trở lên thì cú trúng văng tia lửa kéo vệt.
const HOT: float = 0.8

## PLUS trở đi phải đứng thẳng để đọc được, các dạng trước đó xoay tùy ý.
enum Bit { DOT, SHARD, DROP, LEAF, PUFF, BUBBLE, PLUS, ARROW }

class Style extends RefCounted:
	var color: Color
	var core: Color
	## Phần tự sáng, 0–1. Từ [constant HOT] trở lên thì văng tia lửa kéo vệt.
	var heat: float
	var bit: Bit
	## Lực kéo hạt theo trục đứng, âm là rơi.
	var pull: float
	var rough: float
	## Vị trí trong [constant FORMS]; phong cách không phải nguyên tố thì dùng hình của ánh sáng.
	var form: int
	var signature: String
	var mark: String
	var knobs: Dictionary[String, float] = {}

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
		_instance = FxLibrary.new((load(PATH) as JSON).data)
	return _instance


## Dùng bộ công thức khác thay cho tệp, cho phòng thử hiệu ứng.
static func use(root: Dictionary) -> void:
	_instance = FxLibrary.new(root)


func _init(root: Dictionary) -> void:
	figures.assign(root["figures"])
	_by_skill.assign(root["skills"])
	var rows: Dictionary = root["styles"]
	for id: String in rows:
		var row: Dictionary = rows[id]
		var made: Style = Style.new()
		for key: String in row:
			if not STYLE_KEYS.has(key) and not KNOBS.has(key):
				push_error("Unknown style key: " + key)
		for knob: String in KNOBS:
			made.knobs[knob] = clampf(row.get(knob, KNOBS[knob][2]), KNOBS[knob][0], KNOBS[knob][1])
		made.color = Color(str(row["color"]))
		made.core = Color(str(row["core"]))
		made.heat = row.get("heat", 0.5)
		made.bit = Bit[str(row["bit"]).to_upper()]
		made.pull = row["pull"]
		made.rough = row["rough"]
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


## Tên công thức mà một kỹ năng dùng.
func recipe_id(skill_id: String) -> String:
	return _by_skill.get(skill_id, PveCatalog.p1().skill(skill_id).shape)


## Chiêu phun từ miệng: người đánh giữ thế và người trúng bị ép suốt lúc luồng còn phun.
func is_breath(skill_id: String) -> bool:
	var skill: PveCatalog.Skill = PveCatalog.p1().skill(skill_id)
	if skill == null:
		return false
	var plan: Recipe = recipes.get(recipe_id(skill_id))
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
	return recipes[recipe_id(move.skill_id)]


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

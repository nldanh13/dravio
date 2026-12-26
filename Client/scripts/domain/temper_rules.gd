class_name TemperRules
extends RefCounted
## Tính cách bẩm sinh của rồng (D07.18, AN12 §4). Chỉ đổi cách cư xử trên đảo, không đổi con số nào.
## Hai gen, mỗi gen có ba mức: 0 điềm tĩnh hoặc nhút nhát, 1 vừa phải, 2 hiếu động hoặc thân thiện.

const GENES: Array[String] = ["activity", "sociability"]
const LEVELS: Array[String] = ["calm_calm", "calm_active", "active_active"]
const MIDDLE: int = 1
## Theo mức hiếu động: tốc độ đi, tốc độ thở và khoảng chờ giữa hai việc (giây).
const WALK: PackedFloat32Array = [0.9, 1.0, 1.1]
const IDLE: PackedFloat32Array = [0.85, 1.0, 1.15]
const PAUSE: Array[Vector2] = [Vector2(12, 20), Vector2(8, 14), Vector2(5, 9)]
## Các dáng nghỉ của mỗi mức và phần của từng dáng: đứng, ngồi, nằm ườn, nhấp nhổm.
const STANCES: Array[Dictionary] = [
	{&"idle_sit": 0.3, &"idle_lazy": 0.5, &"idle": 0.2},
	{&"idle_sit": 0.3, &"idle": 0.4, &"idle_lazy": 0.15, &"idle_restless": 0.15},
	{&"idle_sit": 0.15, &"idle_restless": 0.55, &"idle": 0.3},
]

## Rồng rảnh làm gì: đi dạo, nằm nghỉ, đứng ngó quanh, hay nhảy múa.
enum Act { WALK, REST, OBSERVE, SIGNATURE }


## Mức của gen [param gene]; máy chủ chưa gửi (P1) thì coi là vừa phải.
static func level(dragon: DragonState, gene: String) -> int:
	var found: int = LEVELS.find(dragon.known_genes.get(gene, ""))
	return found if found >= 0 else MIDDLE


static func is_known(dragon: DragonState) -> bool:
	return GENES.all(func(gene: String) -> bool: return LEVELS.has(dragon.known_genes.get(gene, "")))


static func text(dragon: DragonState, gene: String) -> String:
	return I18n.t("ui.gene.temper.%s.%d" % [gene, level(dragon, gene)])


## Việc ứng với [param roll] từ 0 tới 1.
static func act(activity: int, roll: float) -> Act:
	var weights: Array = Catalog.p1().rules["personality"]["idle"][activity]
	var left: float = roll * 100.0
	for i: int in weights.size():
		left -= float(weights[i])
		if left < 0.0:
			return i as Act
	return Act.SIGNATURE


## Dáng đứng lúc rảnh ứng với [param roll] từ 0 tới 1 (AN12 §4).
static func stance(activity: int, roll: float) -> StringName:
	var left: float = roll
	for pose: StringName in STANCES[activity]:
		left -= STANCES[activity][pose]
		if left < 0.0:
			return pose
	return &"idle"


## Khả năng muốn giao lưu trong mỗi lần rảnh.
static func social(sociability: int) -> float:
	return Catalog.p1().rules["personality"]["social"][sociability]

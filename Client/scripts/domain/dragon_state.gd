class_name DragonState
extends RefCounted

enum Age { BABY, JUVENILE, ADULT }

class Task extends RefCounted:
	var kind: String = ""
	var building_id: String = ""
	var building_name: Text2 = Text2.new()
	var end_at: int = 0

class Stats extends RefCounted:
	var hp: int = 0
	var atk: int = 0
	var def: int = 0
	var spd: int = 0
	var crit: float = 0.0
	var res: float = 0.0
	## Phần của chính con rồng và phần cộng thẳng từ trang bị, theo từng chỉ số trong [constant StatRules.SPLIT].
	var body: Dictionary[String, int] = {}
	var gear: Dictionary[String, int] = {}

class Skill extends RefCounted:
	var id: String = ""
	var level: int = 1
	var slot: int = 0
	var innate: bool = false

class ElementStat extends RefCounted:
	var element: String = ""
	var affinity: int = 0
	var mastery: int = 0

var id: String = ""
var species_id: String = ""
var species_name: Text2 = Text2.new()
var nickname: String = ""
var rarity: String = "Common"
var level: int = 1
var xp: int = 0
var next_xp: int = -1
var age: Age = Age.BABY
var element: String = ""
var secondary_elements: PackedStringArray = []
var satiety: int = 0
var energy: int = 0
var health: int = 0
var task: Task = null
var evolving: bool = false
## Mã hình đã tiến hóa, rỗng với hình lúc nở.
var form: String = ""
## Lượt tiến hóa đã mở thêm bằng Tinh hoa, số lần đã đổi nhánh và lúc được đổi lại.
var extra_tries: int = 0
var switches: int = 0
var next_switch_at: int = 0
## Lúc lớn sang tuổi kế tiếp, 0 khi đã trưởng thành hoặc đồng hồ đang dừng.
var grows_at: int = 0
## Số giây một Xúc tác tăng trưởng rút được lúc này, 0 nếu dùng cũng vô ích.
var catalyst_cut: int = 0
var stats: Stats = null
var born_at: int = 0
var parent_ids: PackedStringArray = []
var breed_ready_at: int = 0
var skills: Array[Skill] = []
var known_genes: Dictionary[String, String] = {}
var element_stats: Array[ElementStat] = []
## Ba bộ, mỗi bộ ba ô (tấn công, phòng thủ, hỗ trợ); ô trống là chuỗi rỗng.
var gear_presets: Array[PackedStringArray] = []
var active_preset: int = 0
var last_roster_move_at: int = 0


func display_name(locale: String) -> String:
	if not nickname.is_empty():
		return nickname
	var evolved: Catalog.Evolution = Catalog.p1().evolution(form)
	return (evolved.name if evolved != null else species_name).for_locale(locale)


func age_key() -> String:
	match age:
		Age.BABY: return "age.baby"
		Age.JUVENILE: return "age.juvenile"
		_: return "age.adult"


func next_age_key() -> String:
	return "age.juvenile" if age == Age.BABY else "age.adult"


## Thức ăn để no hẳn: 1, 2 hoặc 3 mỗi điểm no theo tuổi.
func feed_cost() -> int:
	return (100 - satiety) * (age + 1)

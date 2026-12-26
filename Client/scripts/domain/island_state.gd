class_name IslandState
extends RefCounted
## Ảnh chụp đảo do máy chủ gửi. Client thay nguyên cả đối tượng mỗi lần đồng bộ, không tự sửa số.

const HQ: String = "BLD_001"
const NEST: String = "BLD_003"
const FARM: String = "BLD_004"

var revision: int = 0
var session_epoch: int = 1
var active_cap: int = 0
var hatch_slots: int = 1
var codex_claimable: int = 0
var next_event_at: int = 0
var recommended_update: bool = false
var has_tutorial_bush: bool = false
var tutorial_bush: Vector2i = Vector2i.ZERO
var account: AccountState = AccountState.new()
var balances: Dictionary[String, int] = {}
var inventory: Dictionary[String, int] = {}
var lineage: Dictionary[String, LineageNode] = {}
var jobs: Array[JobState] = []
var buildings: Array[BuildingState] = []
var eggs: Array[EggState] = []
var dragons: Array[DragonState] = []
var preserved: Array[DragonState] = []
var mail: Array[MailState] = []
var gear: Array[GearState] = []
var codex_species: Dictionary[String, bool] = {}
var codex_seen: Dictionary[String, bool] = {}
var seen_items: Dictionary[String, bool] = {}
var quests: QuestProgress = QuestProgress.new()
var pve: PveProgress = PveProgress.new()
var research: ResearchState = ResearchState.new()
var world: WorldState = WorldState.new()
var core: CoreState = CoreState.new()
var build_orders: Array[BuildOrder] = []
## Theo mã công trình; công trình chưa chọn thì không có.
var specs: Dictionary[String, BuildingSpec] = {}
## Công trình đang có rồng giúp, theo mã công trình.
var work_posts: Dictionary[String, WorkPost] = {}
## Việc xây đang có rồng giúp, theo mã công trình.
var work_projects: Dictionary[String, WorkPost] = {}
## Số thợ ở việc xây có hơn một thợ, theo mã công trình.
var work_crews: Dictionary[String, int] = {}
## Việc xây đang tạm dừng vì không còn thợ, theo mã công trình.
var work_pauses: Dictionary[String, WorkPause] = {}
## Bụi cây, cây đổ và đá trên đảo, theo mã.
var wild: Dictionary[String, ObstacleState] = {}
## Số lần đảo đã mở rộng, và lúc lần đang làm xong (0 khi không).
var land_step: int = 0
var land_ends_at: int = 0
## Đường người chơi tự lát: thời đại của vật liệu theo ô.
var roads: Dictionary[Vector2i, int] = {}
## Số ô đã gỡ, lát lại không tốn vàng.
var roads_kept: int = 0
## Máy chủ có đang bán trang trí không.
var decor_enabled: bool = false
## Trang trí trên đảo, theo mã.
var decor: Dictionary[String, Decoration] = {}
## Số món đã cất, theo loại.
var decor_kept: Dictionary[String, int] = {}
## Bố cục đảo: ô đang dùng, lần đổi gần nhất, và bản vẽ của các ô khác.
var layouts_enabled: bool = false
var layout_active: int = 1
var layout_switched_at: int = 0
var layout_plans: Dictionary[int, LayoutRules.Plan] = {}
## Rồng đã học được bao nhiêu về nguyên tố của mình, theo mã rồng; và máy chủ có đang tính thành thạo không.
var mastery_enabled: bool = false
var statuses_enabled: bool = false
## Tiến hóa bậc hai có cờ riêng trên máy chủ.
var second_forms_enabled: bool = false
var third_forms_enabled: bool = false
## Mỗi hình đạt lần đầu trên đảo có quà.
var form_gifts_enabled: bool = false
var branches_enabled: bool = false
## Rồng có huyết thống để tiến hóa bậc ba; chỉ máy chủ biết tổ tiên đã đạt hình nào.
var heirs: Dictionary[String, bool] = {}
## Các khoản hoàn trả trong 30 ngày, cũ trước mới sau.
var history_enabled: bool = false
var history: Array[RefundRecord] = []
var memories_enabled: bool = false
## Kỷ niệm của cả đàn, cũ nhất trước.
var memories: Array[DragonMoment] = []
## Mã rồng → số trận đã thắng.
var battles_won: Dictionary[String, int] = {}
var skill_sets_enabled: bool = false
## "combat/mã rồng" hoặc "work/mã rồng" → kỹ năng ở từng ô, rỗng là ô trống.
var skill_sets: Dictionary[String, PackedStringArray] = {}
var mastery: Dictionary[String, int] = {}
## Máy chủ có đang cho phân tích gen không.
var genome_enabled: bool = false
## Máy chủ có nhận thưởng cốt truyện hay không.
var story_enabled: bool = false
## Máy chủ cho nhận thưởng thành tựu và đeo danh hiệu.
var achievements_enabled: bool = false
## Máy chủ có chạy sự kiện theo lịch hay không.
var events_enabled: bool = false
## Máy chủ có phát cuộn thám hiểm và cuộn chọn mỗi tuần hay không.
var scrolls_enabled: bool = false
## Máy chủ có phát hai quà tuần thêm hay không.
var more_weekly: bool = false
## Sự kiện tuần này và đồ trưng bày đã có.
var festival: FestivalRules.Book = FestivalRules.Book.new()
## Máy chủ có mở trang bị bậc cao không, và chỉ số phụ cùng ngọc của từng món theo mã trang bị.
var forge_enabled: bool = false
var gear_makes: Dictionary[String, ForgeRules.Make] = {}
## Máy chủ có nhận bắt đầu tiến hóa hay không, và rồng đang đổi hình (null khi không có).
var evolution_enabled: bool = false
var evolution: EvolutionRules.Running = null
## Hình tiến hóa từng có mà nay không còn con nào mang; hình đang có thì đọc từ đàn.
## Rồng người chơi đánh dấu yêu thích.
var favorites: Dictionary[String, bool] = {}
var codex_forms: Dictionary[String, bool] = {}
## Chờ tới lượt tiến hóa, và đã xong nhưng chưa nhận vì phải nhường chỗ.
var evolution_queue: Array[EvolutionRules.Running] = []
var evolution_ready: Array[EvolutionRules.Running] = []
## Gen đang phân tích, theo mã rồng.
var gene_studies: Dictionary[String, GeneRules.Study] = {}
## Cài đặt tự cho ăn. Máy chủ chỉ gửi khi khác mặc định trong GameData.
var feed_enabled: bool = true
var feed_below: int = int(Catalog.p1().rules["auto_feed"]["below"])
var feed_to: int = int(Catalog.p1().rules["auto_feed"]["to"])


func balance(resource: String) -> int:
	return balances.get(resource, 0)


func building(id: String) -> BuildingState:
	for item: BuildingState in buildings:
		if item.id == id:
			return item
	return null


func building_of_type(type_id: String) -> BuildingState:
	for item: BuildingState in buildings:
		if item.type_id == type_id:
			return item
	return null


func count_of_type(type_id: String) -> int:
	var count: int = 0
	for item: BuildingState in buildings:
		if item.type_id == type_id:
			count += 1
	return count


func dragon(id: String) -> DragonState:
	for item: DragonState in dragons:
		if item.id == id:
			return item
	return null


func preserved_dragon(id: String) -> DragonState:
	for item: DragonState in preserved:
		if item.id == id:
			return item
	return null


## Rồng trên đảo hoặc trong Khu bảo tồn.
func any_dragon(id: String) -> DragonState:
	var found: DragonState = dragon(id)
	return found if found != null else preserved_dragon(id)


func owned_count() -> int:
	return dragons.size() + preserved.size()


func egg(id: String) -> EggState:
	for item: EggState in eggs:
		if item.id == id:
			return item
	return null


func gear_by_id(id: String) -> GearState:
	for item: GearState in gear:
		if item.id == id:
			return item
	return null


func item_count(id: String) -> int:
	return inventory.get(id, 0)


func nest_level() -> int:
	var nest: BuildingState = building_of_type(NEST)
	return nest.level if nest != null else 0


func jobs_of(kind: JobState.Kind) -> Array[JobState]:
	var out: Array[JobState] = []
	for job: JobState in jobs:
		if job.kind == kind:
			out.append(job)
	return out


func construction_job(building_id: String) -> JobState:
	for job: JobState in jobs:
		if job.is_construction() and job.target_id == building_id:
			return job
	return null


func busy_builders() -> int:
	var count: int = 1 if land_ends_at > 0 else 0
	for job: JobState in jobs:
		if job.is_construction() and not job.is_paused():
			count += work_crews.get(job.target_id, 1)
	return count


func free_builders() -> int:
	return maxi(0, account.builders_owned - busy_builders())


func hatch_job() -> JobState:
	for job: JobState in jobs:
		if job.kind == JobState.Kind.INCUBATE:
			return job
	return null

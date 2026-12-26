class_name BuildRules
extends RefCounted
## Điều kiện xây và nâng để hiển thị trước. Trả khóa lỗi `error.*`, rỗng nếu được. Máy chủ quyết định cuối cùng.

const BUILD: String = "UI_building_build"
const UPGRADE: String = "UI_building_upgrade"
const COLLECT: String = "UI_building_collect"
const CANCEL: String = "UI_building_cancel"
const MOVE: String = "building.move"
const QUEUE: String = "build.queue"
const UNQUEUE: String = "build.unqueue"
const RAISE: String = "build.raise"
const QUEUE_BASE: int = 2
const QUEUE_MAX: int = 5


static func build_error(def: Catalog.Building, state: IslandState) -> String:
	if not is_open(def, state):
		return "FEATURE_LOCKED"
	var hq: int = state.account.hq_level
	var owned: int = state.count_of_type(def.id)
	if hq < def.unlock_hq or (owned >= def.max_at(hq) and owned < def.max_instances):
		return "HQ_LOCKED"
	if def.prebuilt or owned >= def.max_instances:
		return "MAX_OWNED"
	return _affordable(def.build_cost(owned), state)


## Đủ mọi điều kiện, chỉ thiếu thợ rảnh: xếp hàng, thợ xong việc sẽ xây.
static func can_queue_new(def: Catalog.Building, state: IslandState) -> bool:
	return has_queue(state) and state.build_orders.size() < queue_capacity(state) and build_error(def, state) == "NO_BUILDER" and \
		_payable(def.build_cost(state.count_of_type(def.id)), state).is_empty()


## Học viện chỉ xây được khi máy chủ mở nghiên cứu.
static func is_open(def: Catalog.Building, state: IslandState) -> bool:
	return def.id != ResearchCatalog.ACADEMY or state.research.enabled


static func upgrade_error(building: BuildingState, state: IslandState) -> String:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var next: Catalog.BuildingLevel = def.level(building.level + 1) if def != null else null
	if next == null:
		return "MAX_LEVEL"
	if state.account.hq_level < next.min_hq:
		return "HQ_LOCKED"
	if state.construction_job(building.id) != null or waiting(building.id, state) > 0:
		return "BUSY"
	return _affordable(next.cost, state)


## Hàng chờ xây mở cùng nghiên cứu.
static func has_queue(state: IslandState) -> bool:
	return state.research.enabled and state.account.tutorial_done


## Đã giữ đất nhưng chưa có thợ nào bắt đầu xây.
static func is_waiting_new(building: BuildingState, state: IslandState) -> bool:
	return building.level == 0 and state.construction_job(building.id) == null and waiting(building.id, state) > 0


static func queue_capacity(state: IslandState) -> int:
	return mini(QUEUE_MAX, QUEUE_BASE + ResearchRules.total("build_queue_slots", state))


## Số cấp của công trình này đang chờ thợ.
static func waiting(building_id: String, state: IslandState) -> int:
	var count: int = 0
	for order: BuildOrder in state.build_orders:
		if order.building_id == building_id:
			count += 1
	return count


## Cấp sẽ xếp tiếp theo, sau việc đang làm và các cấp đã xếp.
static func queue_level(building: BuildingState, state: IslandState) -> int:
	return building.level + (1 if state.construction_job(building.id) != null else 0) + waiting(building.id, state) + 1


static func queue_error(building: BuildingState, state: IslandState) -> String:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var next: Catalog.BuildingLevel = def.level(queue_level(building, state)) if def != null else null
	if next == null:
		return "MAX_LEVEL"
	if state.account.hq_level < next.min_hq:
		return "HQ_LOCKED"
	if state.build_orders.size() >= queue_capacity(state):
		return "QUEUE_FULL"
	return _payable(next.cost, state)


## Lúc từng việc trong hàng chờ có thợ nhận nếu không ai đổi gì thêm, theo đúng cách máy chủ chia việc.
## 0 là chưa biết: công trình đó có việc đang tạm dừng.
static func queue_starts(state: IslandState, now: int) -> Array[int]:
	var starts: Array[int] = []
	starts.resize(state.build_orders.size())
	# Mỗi công trình đang làm: còn bao nhiêu giây, tính từ bây giờ, và số thợ.
	var running: Dictionary[String, Vector2i] = {}
	for job: JobState in state.jobs:
		if job.is_construction():
			running[job.target_id] = Vector2i(0, 0) if job.is_paused() else Vector2i(maxi(1, job.end_at - now), state.work_crews.get(job.target_id, 1))
	if state.land_ends_at > 0:
		running["land"] = Vector2i(maxi(1, state.land_ends_at - now), 1)
	var held: int = maxi(0, state.core.tend_ends_at - now)
	var after: int = 0
	while true:
		var ahead: Dictionary[String, bool] = {}
		for i: int in starts.size():
			var order: BuildOrder = state.build_orders[i]
			if starts[i] > 0 or ahead.has(order.building_id):
				continue
			ahead[order.building_id] = true
			var building: BuildingState = state.building(order.building_id)
			if building == null or running.has(order.building_id) or building.type_id == IslandState.HQ and held > after:
				continue
			var busy: int = 0
			for work: Vector2i in running.values():
				busy += work.y
			if busy < state.account.builders_owned:
				starts[i] = now + after
				var level: Catalog.BuildingLevel = Catalog.p1().building(building.type_id).level(order.level)
				running[order.building_id] = Vector2i(after + ResearchRules.build_seconds(level.seconds, state), 1)
		# Nhảy tới lúc có việc kế tiếp xong. Việc tạm dừng không có thợ nên không bao giờ xong.
		var next: int = held if held > after else 0
		for work: Vector2i in running.values():
			if work.y > 0 and (next == 0 or work.x < next):
				next = work.x
		if next == 0:
			break
		after = next
		for id: String in running.keys():
			if running[id].y > 0 and running[id].x <= after:
				running.erase(id)
	return starts


static func order_payload(index: int) -> String:
	return "index=%d" % index


static func build_payload(def: Catalog.Building, cell: Vector2i, turn: int = 0) -> String:
	return "type=%s&x=%d&y=%d&rot=%d" % [def.id, cell.x, cell.y, turn]


## [param moving] là công trình đang dời nên không tự vướng chính nó.
static func can_place(def: Catalog.Building, cell: Vector2i, state: IslandState, moving: String = "") -> bool:
	return is_free(Rect2i(cell, Vector2i.ONE * def.footprint), state, moving)


## Nằm trong phần đảo đã mở và không vướng công trình, đường, chướng ngại hay trang trí.
static func is_free(area: Rect2i, state: IslandState, moving: String = "") -> bool:
	if not LandRules.area(state).encloses(area):
		return false
	if ObstacleRules.covers(state, area) or DecorRules.covers(state, area, moving) or area.has_point(JourneyRules.tree_cell(state)) or JourneyRules.road_cells(state).any(area.has_point):
		return false
	for x: int in range(area.position.x, area.end.x):
		for y: int in range(area.position.y, area.end.y):
			if state.roads.has(Vector2i(x, y)):
				return false
	for other: BuildingState in state.buildings:
		if other.id == moving:
			continue
		var other_def: Catalog.Building = Catalog.p1().building(other.type_id)
		var size: int = other_def.footprint if other_def != null else 3
		if area.intersects(Rect2i(other.x, other.y, size, size)):
			return false
	return true


## Các loại công trình xây được ở cấp Nhà chính hiện tại, không kể thứ có sẵn từ đầu.
static func unlocked(state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for def: Catalog.Building in Catalog.p1().buildings:
		if not def.prebuilt and is_open(def, state) and state.account.hq_level >= def.unlock_hq:
			out.append(def.id)
	return out


## Lên [param level] thì được gì, mỗi ý một mẩu ngắn. Sản lượng và sức chứa tính cả phần thêm đang có.
static func gains(building: BuildingState, level: int, state: IslandState) -> PackedStringArray:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var before: Catalog.BuildingLevel = def.level(level - 1)
	var after: Catalog.BuildingLevel = def.level(level)
	var out: PackedStringArray = []
	if before == null or after == null:
		return out
	if building.type_id == IslandState.HQ:
		# Thẻ chỉ kể thứ lớn nhất, đủ danh sách thì ở màn Tiến trình.
		out.append(ProgressRules.unlocks(level, state)[0].text)
	elif building.type_id == IslandState.NEST:
		var eggs: int = HatchRules.egg_base_at(level - 1)
		if HatchRules.egg_base_at(level) > eggs:
			out.append(_gain("ui.bld.gain.eggs", eggs, HatchRules.egg_base_at(level)))
	elif after.rate > 0:
		var now: Catalog.BuildingLevel = def.level(building.level)
		# Tính bằng số nguyên: số thực làm 115/giờ của dòng trên thành 114 ở dòng này.
		var known: bool = now != null and now.rate > 0
		var base: int = now.rate if known else 1
		var milli: int = building.rate_per_hour_milli if known else 1000
		var extra: int = building.buffer_cap - now.capacity if known else 0
		out.append(_gain("ui.bld.gain.rate", before.rate * milli / base / 1000, after.rate * milli / base / 1000))
		out.append(_gain("ui.bld.gain.capacity", before.capacity + before.rate * extra / base, after.capacity + after.rate * extra / base))
	elif after.protection > 0:
		out.append(_gain("ui.bld.gain.protection", before.protection, after.protection))
	return out


static func _gain(key: String, before: int, after: int) -> String:
	return I18n.t(key, {"a": I18n.number(before), "b": I18n.number(after)})


## "Thiếu 120 gỗ, 30 đá", rỗng khi đủ.
static func missing_text(cost: Dictionary[String, int], state: IslandState) -> String:
	var parts: PackedStringArray = []
	for id: String in cost:
		if state.balance(id) < cost[id]:
			parts.append("%s %s" % [I18n.number(cost[id] - state.balance(id)), I18n.t("res." + id).to_lower()])
	return I18n.t("ui.bld.short", {"what": ", ".join(parts)}) if not parts.is_empty() else ""


## Vì sao không đặt được ở đây, nói bằng chữ (S24 §2.4); rỗng nếu đặt được.
static func blocked_text(area: Rect2i, state: IslandState, moving: String = "") -> String:
	if is_free(area, state, moving):
		return ""
	if not LandRules.area(state).encloses(area):
		return I18n.t("ui.place.outside")
	for other: BuildingState in state.buildings:
		var def: Catalog.Building = Catalog.p1().building(other.type_id)
		if other.id != moving and def != null and area.intersects(Rect2i(other.x, other.y, def.footprint, def.footprint)):
			return I18n.t("ui.place.overlap_building", {"name": I18n.name_of(def.name)})
	for obstacle: ObstacleState in state.wild.values():
		if area.intersects(ObstacleRules.footprint(obstacle)):
			return I18n.t("ui.place.obstacle", {"name": ObstacleRules.name_of(obstacle.type_id)})
	for item: Decoration in state.decor.values():
		if item.id != moving and area.intersects(DecorRules.area(item)):
			return I18n.t("ui.place.overlap_building", {"name": DecorRules.name_of(item.type_id)})
	if state.roads.keys().any(area.has_point):
		return I18n.t("ui.place.overlap_road")
	return I18n.error_text("CELL_OCCUPIED")


## Hủy hoàn một nửa, làm tròn xuống.
static func refund(job: JobState) -> Dictionary[String, int]:
	var back: Dictionary[String, int] = {}
	for resource: String in job.cost:
		if job.cost[resource] > 1:
			back[resource] = job.cost[resource] / 2
	return back


## Khi hủy cấp đang nâng, các cấp sau của cùng công trình không thể tiếp tục.
## Tách số đã giữ khỏi khoản hoàn một nửa của việc đang chạy.
static func released_orders(job: JobState, state: IslandState) -> Dictionary[String, int]:
	var held: Dictionary[String, int] = {}
	for order: BuildOrder in state.build_orders:
		if order.building_id != job.target_id:
			continue
		for resource: String in order.cost:
			held[resource] = held.get(resource, 0) + order.cost[resource]
	return held


## [param turn] là góc xoay theo chiều kim đồng hồ: 0, 90, 180 hoặc 270.
static func move_payload(cell: Vector2i, turn: int = 0) -> String:
	return "x=%d&y=%d&rot=%d" % [cell.x, cell.y, turn]


## Chỗ trống [param size] ô mỗi cạnh gần [param around] nhất, tìm theo vòng vuông nở dần; (-1, -1) nếu hết chỗ.
static func nearest_free(size: int, around: Vector2i, state: IslandState) -> Vector2i:
	for radius: int in LandRules.grid(state):
		for dy: int in range(-radius, radius + 1):
			for dx: int in range(-radius, radius + 1):
				if maxi(absi(dx), absi(dy)) == radius and is_free(Rect2i(around + Vector2i(dx, dy), Vector2i.ONE * size), state):
					return around + Vector2i(dx, dy)
	return Vector2i(-1, -1)


static func _affordable(cost: Dictionary[String, int], state: IslandState) -> String:
	if state.free_builders() < 1:
		return "NO_BUILDER"
	return _payable(cost, state)


static func _payable(cost: Dictionary[String, int], state: IslandState) -> String:
	for resource: String in cost:
		if state.balance(resource) < cost[resource]:
			return "INSUFFICIENT"
	return ""


## Mã các công trình vừa xây hoặc nâng xong giữa hai bản đảo. Hủy việc thì không tính.
static func finished(before: IslandState, after: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for job: JobState in before.jobs:
		if not job.is_construction() or job.target_id.is_empty():
			continue
		# Hàng chờ có thể đã cho nhà này xây tiếp cấp sau nữa, nên nhìn cấp chứ không nhìn việc.
		var old: BuildingState = before.building(job.target_id)
		var building: BuildingState = after.building(job.target_id)
		if building != null and building.level >= job.target_level and (old == null or old.level < job.target_level):
			out.append(building.id)
	return out


## Mã các công trình có đệm vơi đi giữa hai bản đảo, tức là vừa được thu.
static func drained(before: IslandState, after: IslandState, now: int) -> PackedStringArray:
	var out: PackedStringArray = []
	for building: BuildingState in after.buildings:
		var old: BuildingState = before.building(building.id)
		if old != null and building.is_producer() and old.buffer_at(now) > building.buffer_at(now):
			out.append(building.id)
	return out


## Thời gian xây mới, hoặc "Xong ngay" khi ngắn tới mức được xong miễn phí (S24 §1.3).
static func time_text(def: Catalog.Building, state: IslandState) -> String:
	var seconds: int = ResearchRules.build_seconds(def.level(1).seconds, state)
	return I18n.t("ui.research.instant") if seconds <= SpecRules.free_seconds(state) else I18n.t("ui.bld.time", {"t": I18n.countdown(seconds)})

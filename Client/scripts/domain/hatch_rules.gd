class_name HatchRules
extends RefCounted
## Kho trứng, ô ấp và điều kiện ấp để hiển thị trước. Máy chủ quyết định cuối cùng.

const START: String = "UI_hatch_start"
const CLAIM: String = "UI_hatch_claim"


static func owned_cap(hq: int) -> int:
	var caps: Array = Catalog.p1().rules["owned_cap"]
	return int(caps[clampi(hq, 1, caps.size()) - 1])


static func egg_cap(state: IslandState) -> int:
	return mini(int(Catalog.p1().rules["egg_max"]), egg_base(state) + SpecRules.value_of(IslandState.NEST, "egg_storage_add", state))


## Sức chứa theo cấp Tổ rồng, chưa kể chuyên môn.
static func egg_base(state: IslandState) -> int:
	return egg_base_at(state.nest_level())


static func egg_base_at(nest: int) -> int:
	var rules: Dictionary = Catalog.p1().rules
	return mini(int(rules["egg_max"]), int(rules["egg_base"]) + nest / 2 * int(rules["egg_per_two_nest_levels"]))


## Trứng trong kho và việc lai đang chạy, mỗi việc giữ một ô.
static func egg_used(state: IslandState) -> int:
	return state.eggs.size() + state.jobs_of(JobState.Kind.BREED).size()


static func owned_full(state: IslandState) -> bool:
	return state.owned_count() + state.jobs_of(JobState.Kind.INCUBATE).size() >= owned_cap(state.account.hq_level)


static func seconds(egg: EggState) -> int:
	if egg.hatch_seconds > 0:
		return egg.hatch_seconds
	var rules: Dictionary = Catalog.p1().rules
	var species: Catalog.Species = Catalog.p1().species(egg.species_id)
	var common: int = species.hatch_seconds if species != null else int(rules["hatch_min"])
	var factors: Array = rules["hatch_rarity"]
	return clampi(common * int(factors[Rarity.index(egg.rarity)]), int(rules["hatch_min"]), int(rules["hatch_max"]))


## Khóa chữ giải thích vì sao chưa ấp được, rỗng nếu được.
static func start_block(state: IslandState) -> String:
	if state.jobs_of(JobState.Kind.INCUBATE).size() >= state.hatch_slots:
		return "ui.hatch.no_slot"
	return "error.DRAGON_CAP_FULL" if owned_full(state) else ""


static func start_payload(egg: EggState) -> String:
	return "egg_id=%s&slot_id=1&preview_id=pv_%s" % [egg.id, egg.id]


## Cùng độ hiếm hoặc thời gian ấp thì ưu tiên trứng mới nhận. Cùng giây thì so ID như HatchPresenter.
static func sorted_eggs(state: IslandState, mode: String = "newest") -> Array[EggState]:
	var list: Array[EggState] = state.eggs.duplicate()
	list.sort_custom(func(a: EggState, b: EggState) -> bool:
		if mode == "rarity":
			var first: int = Rarity.index(a.rarity)
			var second: int = Rarity.index(b.rarity)
			if first != second:
				return first > second
		elif mode == "time":
			var first: int = seconds(a)
			var second: int = seconds(b)
			if first != second:
				return first < second
		return a.received_at > b.received_at if a.received_at != b.received_at else a.id < b.id)
	return list


## Số ổ có trứng đã nở chờ nhận.
static func ready_count(state: IslandState, now: int) -> int:
	var count: int = 0
	for job: JobState in state.jobs_of(JobState.Kind.INCUBATE):
		if job.end_at <= now:
			count += 1
	return count

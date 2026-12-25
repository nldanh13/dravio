class_name NextStep
extends RefCounted
## Lệnh bị từ chối thì mở màn nào để gỡ (UX06 §2). Mã nào không chắc chắn chỉ một chỗ thì không có ở đây.

const SCREENS: Dictionary[String, String] = {
	"EGG_CAP_FULL": "hatch",
	"HATCH_SLOT_FULL": "hatch",
	"NO_BUILDER": "queue",
	"HQ_LOCKED": "progress",
	"BIOLOGY_LOW": "dragons",
	"DRAGON_CAP_FULL": "dragons",
	"ACTIVE_ROSTER_FULL": "dragons",
	"STAGE_LOCKED": "pve",
}
const TITLES: Dictionary[String, String] = {
	"hatch": "ui.hatch.title",
	"queue": "ui.queue.title",
	"progress": "ui.progress.title",
	"dragons": "ui.hud.main.dragons",
	"pve": "ui.pve.title",
}
## Rời các màn này là mất phần đang làm dở.
const UNSAVED: Array[String] = ["layout_edit"]


## Rỗng khi không có chỗ nào để đi, hoặc người chơi đang ở đúng màn đó.
static func screen(code: String, current: String) -> String:
	var target: String = SCREENS.get(code, "")
	return "" if target == current or UNSAVED.has(current) else target

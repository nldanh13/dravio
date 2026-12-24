class_name BioRules
extends RefCounted
## Chữ trạng thái cạnh ba thanh sinh học (S32 §2.2). Cùng ngưỡng với máy chủ; không dự báo gì về sau.

const HUNGRY: int = 25
const STARVING: int = 10
const HUNGRY_PERCENT: int = 50
const TIRED: int = 20
## Vạch ngưỡng vẽ trên thanh, theo phần trăm.
const MARKS: Dictionary[String, Array] = {"satiety": [STARVING, HUNGRY], "energy": [TIRED], "health": [PveRules.MIN_HEALTH]}


## Rỗng khi mọi thứ bình thường.
static func note(id: String, dragon: DragonState) -> String:
	match id:
		"satiety":
			if dragon.satiety < STARVING:
				return I18n.t("ui.bio.note.starving")
			return I18n.t("ui.bio.note.hungry", {"p": str(HUNGRY_PERCENT)}) if dragon.satiety < HUNGRY else ""
		"energy":
			return I18n.t("ui.bio.note.tired") if dragon.energy < TIRED else ""
		"health":
			return I18n.t("ui.bio.note.sick") if dragon.health < PveRules.MIN_HEALTH else ""
	return ""


static func text(id: String, dragon: DragonState) -> String:
	var line: String = "%s %d%%" % [I18n.t("ui.godot.satiety" if id == "satiety" else "ui.bio." + id), value(id, dragon)]
	var why: String = note(id, dragon)
	return line if why.is_empty() else line + " · " + why


static func value(id: String, dragon: DragonState) -> int:
	return dragon.satiety if id == "satiety" else dragon.energy if id == "energy" else dragon.health

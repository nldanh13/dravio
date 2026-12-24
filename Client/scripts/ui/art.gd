class_name Art
extends RefCounted
## Đường tới ảnh trong skin dravio_v2. Ảnh thiếu trả về null, nơi dùng phải tự có phương án chữ.

const SKIN: String = "res://assets/skins/dravio_v2/"
## Sinh bằng tools/generate-icons.mjs.
const ICONS: String = "res://assets/icons/"


static func texture(slot: String) -> Texture2D:
	var path: String = SKIN + slot + ".png"
	return load(path) if ResourceLoader.exists(path) else null


static func resource_icon(id: String) -> Texture2D:
	return texture("icon.res." + id)


static func hud(id: String) -> Texture2D:
	return texture("icon.hud." + id)


static func element(id: String) -> Texture2D:
	return texture("icon.element." + id)


## Skin chưa có khung cho mọi bậc; bậc thiếu dùng khung Phổ thông.
static func rarity_frame(id: String) -> Texture2D:
	var frame: Texture2D = texture("frame.rarity." + id)
	return frame if frame != null else texture("frame.rarity.Common")


static func npc(chapter_id: String) -> Texture2D:
	return load("res://assets/npc/%s.svg" % chapter_id)


static func building(type_id: String) -> Texture2D:
	return texture("portrait.building." + type_id)


static func species(id: String) -> Texture2D:
	return texture("portrait.species." + id)


static func item(def: Catalog.Item) -> Texture2D:
	var skill: Catalog.Skill = Catalog.p1().skill_of_scroll(def.id)
	return _icon("item." + ("scroll." + SkillRules.group(skill) if skill != null else def.id))


## Hình cuộn theo nhóm kỹ năng.
static func scroll(group: String) -> Texture2D:
	return _icon("item.scroll." + group)


static func gear(id: String) -> Texture2D:
	return _icon("gear." + id)


static func egg(species_id: String) -> Texture2D:
	return _icon("egg." + species_id)


static func event(id: String) -> Texture2D:
	return _icon("event." + id)


## Hình của một huy hiệu, theo mã không kèm mùa.
static func cosmetic(id: String) -> Texture2D:
	return _icon("cosmetic." + id)


## Lớp vẽ chồng lên ảnh thủ lĩnh, cùng khung với ảnh.
static func outfit(id: String) -> Texture2D:
	return _icon(id)


static func holiday(id: String) -> Texture2D:
	return _icon("holiday." + id)


## Dấu của một trong mười ba mùa.
static func season(number: int) -> Texture2D:
	return _icon("season.%d" % number)


static func _icon(id: String) -> Texture2D:
	var path: String = ICONS + id + ".svg"
	return load(path) if ResourceLoader.exists(path) else null

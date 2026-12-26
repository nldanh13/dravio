class_name Art
extends RefCounted
## Đường tới ảnh trong skin wings_v2. Ảnh thiếu trả về null, nơi dùng phải tự có phương án chữ.

const SKIN: String = "res://assets/skins/wings_v2/"
## Sinh bằng tools/generate-icons.mjs.
const ICONS: String = "res://assets/icons/"

## Ảnh đã nạp thì giữ lại, kể cả câu trả lời "không có". Không giữ thì đóng màn là ảnh bị bỏ và lần mở sau phải đọc lại
## từng ảnh, làm khựng các màn nhiều chân dung. Đủ mọi ảnh giao diện là khoảng 30 MB.
static var _kept: Dictionary[String, Texture2D] = {}


static func texture(slot: String) -> Texture2D:
	return _keep(SKIN + slot + ".png")


static func _keep(path: String) -> Texture2D:
	if not _kept.has(path):
		_kept[path] = load(path) if ResourceLoader.exists(path) else null
	return _kept[path]


## Nạp trước chân dung, trứng và ảnh công trình ở luồng phụ, từng ảnh một, để lần đầu mở các màn đông ảnh cũng không khựng.
static func warm(tree: SceneTree, needed: Callable) -> void:
	for path: String in _early():
		# Lấy nốt ảnh đã yêu cầu, chỉ bắt đầu ảnh tiếp theo khi đảo cũ còn mở.
		if not needed.is_valid() or not needed.call():
			return
		if _kept.has(path) or not ResourceLoader.exists(path) or ResourceLoader.load_threaded_request(path) != OK:
			continue
		# Khi thoát game sẽ không có khung hình kế tiếp để nhận kết quả.
		var finish := func() -> void: ResourceLoader.load_threaded_get(path)
		tree.root.tree_exiting.connect(finish, CONNECT_ONE_SHOT)
		while ResourceLoader.load_threaded_get_status(path) == ResourceLoader.THREAD_LOAD_IN_PROGRESS:
			await tree.process_frame
		tree.root.tree_exiting.disconnect(finish)
		_kept[path] = ResourceLoader.load_threaded_get(path) as Texture2D


static func _early() -> PackedStringArray:
	var out: PackedStringArray = []
	for kind: Catalog.Species in Catalog.p1().species_list:
		out.append(SKIN + "portrait.species." + kind.id + ".png")
		out.append(ICONS + "egg." + kind.id + ".svg")
	for def: Catalog.Building in Catalog.p1().buildings:
		out.append(SKIN + "portrait.building." + def.id + ".png")
	return out


## Hình đất sét cho ô khóa và chỗ trống. Vật phẩm, trang bị, trứng thật có hình riêng ở [method _icon].
static func clay(kind: String) -> Texture2D:
	return texture("icon.clay." + kind)


static func resource_icon(id: String) -> Texture2D:
	return texture("icon.res." + id)


static func hud(id: String) -> Texture2D:
	return texture("icon.hud." + id)


## Dấu trên đầu rồng và trên nóc công trình.
static func sign_of(id: String) -> Texture2D:
	return _keep(ICONS + "sign.%s.svg" % id)


static func element(id: String) -> Texture2D:
	return texture("icon.element." + id)


## Skin chưa có khung cho mọi bậc; bậc thiếu dùng khung Phổ thông.
static func rarity_frame(id: String) -> Texture2D:
	var frame: Texture2D = texture("frame.rarity." + id)
	return frame if frame != null else texture("frame.rarity.Common")


static func npc(chapter_id: String) -> Texture2D:
	return _keep("res://assets/npc/%s.svg" % chapter_id)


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
	return _keep(ICONS + id + ".svg")

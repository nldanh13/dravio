class_name Showcase
extends Control
## Ảnh thủ lĩnh với khung, nền và huy hiệu đang đeo. Khung và nền vẽ bằng mã theo màu của mùa, nên mùa nào cũng có đủ bộ.

const BADGE_RATIO: float = 0.34

var _frame: String
var _card: String
## Giữ hình ở đây, vì lệnh vẽ không tự giữ.
var _frame_mark: Texture2D
var _card_mark: Texture2D


func _init(side: float, frame: String, card: String) -> void:
	_frame = frame
	_card = card
	var feast: String = FestivalRules.holiday_in(frame)
	_frame_mark = Art.season(FestivalRules.season_in(frame)) if feast.is_empty() else Art.holiday(feast)
	_card_mark = Art.season(FestivalRules.season_in(card))
	custom_minimum_size = Vector2.ONE * side
	size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	mouse_filter = Control.MOUSE_FILTER_IGNORE


static func leader(state: IslandState, side: float) -> Control:
	var worn: Dictionary[String, String] = state.festival.worn
	var node: Showcase = Showcase.new(side, worn.get("frame", ""), worn.get("card", ""))
	node.add_child(portrait(state, side))
	var badge: String = worn.get("badge", "")
	if not badge.is_empty():
		var medal: Control = _badge(badge, side * BADGE_RATIO)
		node.add_child(medal)
		medal.position = Vector2.ONE * side * (1.0 - BADGE_RATIO)
	return node


## Ảnh thủ lĩnh kèm trang phục đang mặc. Mọi màn vẽ thủ lĩnh dùng hàm này.
static func portrait(state: IslandState, side: float) -> TextureRect:
	var node: TextureRect = UiKit.image(null, side)
	dress(node, state)
	return node


## Mã trang phục đang mặc, rỗng khi mặc đồ thường.
static func outfit(state: IslandState) -> String:
	return state.festival.worn.get("outfit", "") if FestivalRules.is_open(state) else ""


## Cập nhật ảnh có sẵn cho khớp với thủ lĩnh và trang phục.
static func dress(node: TextureRect, state: IslandState) -> void:
	node.texture = _face(state.account.leader_model)
	var id: String = outfit(state)
	if node.get_child_count() == 0:
		if id.is_empty():
			return
		node.add_child(UiKit.image(null, node.custom_minimum_size.x))
		UiKit.fill(node.get_child(0))
	(node.get_child(0) as TextureRect).texture = Art.outfit(id) if not id.is_empty() else null


static func _face(model: String) -> Texture2D:
	return Art.texture("portrait.leader." + ("m" if model == "m" else "f"))


## Hình nhỏ của một món, để chọn và để xem trước quà.
static func picture(id: String, side: float) -> Control:
	match FestivalRules.slot_of(id):
		"frame": return Showcase.new(side, id, "")
		"card": return Showcase.new(side, "", id)
		"outfit": return _outfit(id, side)
	return _badge(id, side)


## Trang phục cho xem ngay trên người thủ lĩnh của người chơi.
static func _outfit(id: String, side: float) -> Control:
	var node: TextureRect = UiKit.image(_face(Session.state.account.leader_model if Session.state != null else ""), side)
	node.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.add_child(UiKit.image(Art.outfit(id), side))
	return node


static func _badge(id: String, side: float) -> Control:
	var family: Catalog.Family = FestivalRules.family_in(id)
	var base: String = "family" if family != null else id.trim_prefix("badge.")
	var season: int = FestivalRules.season_in(id)
	if season > 0:
		base = id.get_slice(".", 1)
	elif not FestivalRules.holiday_in(id).is_empty():
		base = "holiday." + FestivalRules.holiday_in(id)
	var medal: TextureRect = UiKit.image(Art.cosmetic(base), side)
	medal.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	medal.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	if family != null:
		var hole: PanelContainer = PanelContainer.new()
		hole.add_theme_stylebox_override("panel", _box(Palette.PANEL, side))
		hole.clip_children = CanvasItem.CLIP_CHILDREN_ONLY
		hole.mouse_filter = Control.MOUSE_FILTER_IGNORE
		hole.add_child(UiKit.image(Art.species(_first_of(family.id)), side * 0.7))
		medal.add_child(hole)
		hole.position = Vector2.ONE * side * 0.15
	elif season > 0:
		var mark: TextureRect = UiKit.image(Art.season(season), side * 0.38)
		medal.add_child(mark)
		mark.position = Vector2.ONE * side * 0.62
	return medal


static func _first_of(family: String) -> String:
	for species: Catalog.Species in Catalog.p1().species_list:
		if species.family == family:
			return species.id
	return ""


func _draw() -> void:
	var box: Rect2 = Rect2(Vector2.ZERO, size)
	var edge: float = size.x * 0.07
	if not _card.is_empty():
		_draw_card(box.grow(-edge * 0.5))
	if not _frame.is_empty():
		_draw_frame(box, edge)


## Hai mảng màu của mùa, dấu mùa rải nhạt phía trên.
func _draw_card(box: Rect2) -> void:
	var season: int = FestivalRules.season_in(_card)
	var color: Color = Palette.SEASONS[season - 1]
	draw_style_box(_box(color.lightened(0.45), box.size.x * 0.12), box)
	var hill: PackedVector2Array = []
	for i: int in 17:
		var t: float = i / 16.0
		hill.append(box.position + Vector2(box.size.x * t, box.size.y * (0.62 - 0.12 * sin(t * PI))))
	var inset: float = box.size.x * 0.12
	hill.append_array([box.end - Vector2(0, inset), box.end - Vector2(inset, 0), Vector2(box.position.x + inset, box.end.y), Vector2(box.position.x, box.end.y - inset)])
	draw_colored_polygon(hill, color)
	for spot: Vector3 in [Vector3(0.05, 0.06, 0.2), Vector3(0.75, 0.05, 0.2), Vector3(0.42, 0.02, 0.13), Vector3(0.03, 0.4, 0.13), Vector3(0.84, 0.38, 0.13), Vector3(0.06, 0.74, 0.18)]:
		draw_texture_rect(_card_mark, Rect2(box.position + Vector2(spot.x, spot.y) * box.size, Vector2.ONE * spot.z * box.size.x), false, Color(1, 1, 1, 0.8))


## Khung mùa là viền bo có dấu mùa ở bốn góc; khung ngày lễ cũng vậy; khung giàn giáo là các thanh gỗ buộc chéo.
func _draw_frame(box: Rect2, edge: float) -> void:
	var feast: String = FestivalRules.holiday_in(_frame)
	var color: Color = Palette.SEASONS[FestivalRules.season_in(_frame) - 1] if feast.is_empty() else Palette.HOLIDAYS[feast]
	var inner: Rect2 = box.grow(-edge)
	if _frame.begins_with("frame.scaffold"):
		for pass_index: int in 2:
			var tint: Color = Palette.WOOD_DARK if pass_index == 0 else Palette.WOOD
			var thick: float = edge if pass_index == 0 else edge * 0.62
			for at: float in [inner.position.x, inner.end.x]:
				draw_line(Vector2(at, 0), Vector2(at, size.y), tint, thick, true)
				draw_line(Vector2(0, at), Vector2(size.x, at), tint, thick, true)
		for corner: Vector2 in [inner.position, inner.end, Vector2(inner.end.x, inner.position.y), Vector2(inner.position.x, inner.end.y)]:
			draw_circle(corner, edge * 0.75, Palette.WOOD_DARK, true, -1.0, true)
			draw_circle(corner, edge * 0.55, color, true, -1.0, true)
	else:
		for ring: Array in [[Palette.WOOD_DARK, 0.0, edge], [color, edge * 0.2, edge * 0.6]] as Array[Array]:
			var line: StyleBoxFlat = _box(Color.TRANSPARENT, edge * 2.4)
			line.draw_center = false
			line.border_color = ring[0]
			line.set_border_width_all(roundi(ring[2]))
			draw_style_box(line, box.grow(-ring[1]))
	var mark: float = size.x * 0.24
	draw_texture_rect(_frame_mark, Rect2(Vector2.ZERO, Vector2.ONE * mark), false)
	draw_texture_rect(_frame_mark, Rect2(Vector2(size.x - mark, 0), Vector2.ONE * mark), false)


static func _box(color: Color, radius: float) -> StyleBoxFlat:
	var out: StyleBoxFlat = StyleBoxFlat.new()
	out.bg_color = color
	out.set_corner_radius_all(roundi(radius))
	return out

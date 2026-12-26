class_name FamilyTree
extends VBoxContainer
## Cây ba đời của một rồng: ông bà, bố mẹ, rồi chính nó. Rồng còn trong đàn thì chạm được để mở hồ sơ.
## Ông bà nào còn biết đời trước thì có nút để dựng lại cây từ con ấy (S32 §3).

const NODE_WIDTH: float = 240.0

## Từng cặp [con, bố hoặc mẹ] để kẻ đường nối.
var _links: Array[Array] = []


func _init(state: IslandState, id: String, pick: Callable, climb: Callable = Callable()) -> void:
	add_theme_constant_override("separation", 40)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var me: Control = _person(state, id, Callable())
	var branches: HBoxContainer = UiKit.row(24)
	branches.alignment = BoxContainer.ALIGNMENT_CENTER
	for parent: String in Lineage.known_parents(state, id):
		var branch: VBoxContainer = UiKit.column(40)
		branch.alignment = BoxContainer.ALIGNMENT_END
		var node: Control = _person(state, parent, pick)
		var elders: PackedStringArray = Lineage.known_parents(state, parent)
		if not elders.is_empty():
			var line: HBoxContainer = UiKit.row(12)
			line.alignment = BoxContainer.ALIGNMENT_CENTER
			for elder: String in elders:
				var top: Control = _person(state, elder, pick)
				if climb.is_valid() and not Lineage.known_parents(state, elder).is_empty():
					var stack: VBoxContainer = UiKit.column(6)
					stack.alignment = BoxContainer.ALIGNMENT_END
					var older: Button = UiKit.flexible(UiKit.button(I18n.t("ui.gtree.expand"), climb.bind(elder)), NODE_WIDTH)
					older.accessibility_name = "%s, %s" % [I18n.t("ui.gtree.expand"), Lineage.name_of(state, elder)]
					older.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
					stack.add_child(older)
					stack.add_child(top)
					line.add_child(stack)
				else:
					top.size_flags_vertical = Control.SIZE_SHRINK_END
					line.add_child(top)
				_links.append([node, top])
			branch.add_child(line)
		branch.add_child(node)
		branches.add_child(branch)
		_links.append([me, node])
	add_child(branches)
	add_child(me)


func _notification(what: int) -> void:
	if what == NOTIFICATION_SORT_CHILDREN:
		# Hàng ông bà xếp chỗ sau hàng này một nhịp.
		queue_redraw.call_deferred()


func _draw() -> void:
	var origin: Vector2 = get_global_rect().position
	for link: Array in _links:
		var child: Rect2 = (link[0] as Control).get_global_rect()
		var parent: Rect2 = (link[1] as Control).get_global_rect()
		var from: Vector2 = Vector2(child.get_center().x, child.position.y) - origin
		var to: Vector2 = Vector2(parent.get_center().x, parent.end.y) - origin
		var middle: float = (from.y + to.y) / 2
		draw_polyline([from, Vector2(from.x, middle), Vector2(to.x, middle), to], Palette.PLANK, 4.0)


## Rồng đã thả hiện mờ; loài chưa gặp chỉ là quả trứng để không lộ hình.
static func _face(state: IslandState, owned: DragonState, id: String) -> Control:
	if owned != null:
		return UiKit.dragon(owned, 56)
	var node: LineageNode = state.lineage.get(id)
	if node == null or CodexRules.status(node.species_id, state) == CodexRules.Status.UNKNOWN:
		return Glyph.new("egg", Palette.PLANK, 52)
	var art: Control = UiKit.portrait(node.species_id, "Common", 56)
	art.modulate = Color(0.6, 0.55, 0.5, 0.75)
	return art


static func _person(state: IslandState, id: String, pick: Callable) -> Control:
	var owned: DragonState = state.any_dragon(id)
	var line: HBoxContainer = UiKit.row(8)
	line.add_child(_face(state, owned, id))
	var info: VBoxContainer = UiKit.column(-2)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(Lineage.name_of(state, id), "NumberLabel")))
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.hud.level", {"n": str(owned.level)}) if owned != null else I18n.t("ui.gene.released"), "SoftLabel")))
	line.add_child(info)
	var node: Control
	if owned != null and pick.is_valid():
		node = UiKit.cell(line, pick.bind(id), false, 8)
		line.custom_minimum_size.x = NODE_WIDTH - 16
	else:
		node = UiKit.panel("CardPanel", line)
		node.custom_minimum_size.x = NODE_WIDTH
	node.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	return node

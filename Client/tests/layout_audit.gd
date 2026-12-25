class_name LayoutAudit
extends RefCounted
## Đo bố cục của những gì đang hiện, dùng chung cho ui_walk và replay_fuzz.

const LONG_NAME: String = "WWWWWWWWWWWWWWWW"
## Vùng chạm nhỏ nhất, px ở khung 1280 × 720.
const MIN_TOUCH: float = 64.0
## Cửa sổ có nội dung quá rộng tự thu lại ([GameWindow]); thu nhiều hơn mức này thì màn đó phải sửa.
const MIN_SCALE: float = 0.85
## Chữ được cắt gọn bằng dấu ba chấm vẫn phải thấy được ít nhất chừng này.
const MIN_TEXT: float = 0.6
## Cỡ chữ nhỏ nhất ở khung 1280 × 720, chừng 1,5 mm trên điện thoại 6 inch.
const MIN_FONT: int = 16


## Đo bố cục thật ở mỗi điểm dừng: nút nằm trọn trong màn hình, đủ to để chạm, chữ không tràn khỏi nút,
## và hai nút không đè nhau. Nút trong vùng cuộn được phép khuất một phần.
static func flaws(root: Node, title: String) -> PackedStringArray:
	var found: PackedStringArray = []
	var view: Rect2 = root.get_viewport().get_visible_rect().grow(1.0)
	var fixed: Array[Button] = []
	for node: Node in root.find_children("*", "Button", true, false):
		var button: Button = node as Button
		# Nhìn toàn vùng thì điểm chỉ là hình, cú chạm do cả tấm bản đồ nhận.
		if not button.is_visible_in_tree() or button is WorldMarker and (button as WorldMarker).is_far():
			continue
		var place: Rect2 = button.get_global_rect()
		var name_of: String = "%s: button '%s'" % [title, button.text if not button.text.is_empty() else button.accessibility_name]
		if minf(button.size.x, button.size.y) < MIN_TOUCH or minf(place.size.x, place.size.y) < MIN_TOUCH * MIN_SCALE:
			found.append("%s is only %s" % [name_of, place.size])
		if button.size.x + 1.0 < button.get_combined_minimum_size().x:
			found.append(name_of + " cuts its content")
		var scroll: ScrollContainer = scroll_of(button)
		if scroll != null:
			# Bản đồ kéo được cả chiều ngang nên điểm ở ngoài khung là bình thường.
			if scroll.horizontal_scroll_mode != ScrollContainer.SCROLL_MODE_DISABLED:
				continue
			if place.position.x < scroll.get_global_rect().position.x - 1.0 or place.end.x > scroll.get_global_rect().end.x + 1.0:
				found.append(name_of + " leaves its list")
			continue
		if not view.encloses(place):
			found.append("%s leaves the screen at %s" % [name_of, place])
		for other: Button in fixed:
			if other.get_global_rect().grow(-2.0).intersects(place) and other.get_parent() == button.get_parent():
				found.append(name_of + " overlaps another button")
		fixed.append(button)
	for node: Node in root.find_children("*", "Label", true, false):
		var label: Label = node as Label
		# Tên toàn chữ W dài gấp đôi mọi tên thật; ở cỡ lớn nhất nó được phép cụt.
		if Settings.is_large_text() and label.text == LONG_NAME:
			continue
		if not label.is_visible_in_tree() or label.text.is_empty():
			continue
		if label.get_theme_font_size("font_size") < MIN_FONT:
			found.append("%s: '%s' is only %d px tall" % [title, label.text, label.get_theme_font_size("font_size")])
		if label.autowrap_mode != TextServer.AUTOWRAP_OFF:
			var word: String = _cut_word(label)
			if not word.is_empty():
				found.append("%s: '%s' does not fit on a line of '%s'" % [title, word, label.text])
			continue
		var wide: float = 0.0
		for line: String in label.text.split("\n"):
			wide = maxf(wide, label.get_theme_font("font").get_string_size(line, HORIZONTAL_ALIGNMENT_LEFT, -1, label.get_theme_font_size("font_size")).x)
		if label.size.x < wide * MIN_TEXT:
			found.append("%s: only %d of %d px of '%s' are shown" % [title, label.size.x, wide, label.text])
	for node: Node in root.find_children("*", "PanelContainer", true, false):
		var panel: PanelContainer = node as PanelContainer
		if panel.is_visible_in_tree() and scroll_of(panel) == null and not view.encloses(panel.get_global_rect()):
			found.append("%s: a panel leaves the screen at %s" % [title, panel.get_global_rect()])
	for node: Node in root.find_children("*", "GameWindow", true, false):
		var window: GameWindow = node as GameWindow
		if window.is_visible_in_tree() and window.shrunk() < MIN_SCALE:
			found.append("%s: the window is shrunk to %d%% at text %d%%, %s" % [title, window.shrunk() * 100, Settings.text_scale * 100, _widest(window)])
	return found


## Bề ngang tối thiểu của từng phần trên đường tới thứ làm cửa sổ quá rộng.
static func _widest(from: Control) -> String:
	var at: Control = null
	for node: Node in from.find_children("*", "PanelContainer", true, false):
		var panel: PanelContainer = node as PanelContainer
		if panel.is_visible_in_tree() and (at == null or panel.get_combined_minimum_size().x > at.get_combined_minimum_size().x):
			at = panel
	var path: PackedStringArray = ["needs %s" % at.get_combined_minimum_size()]
	while at != null:
		var next: Control = null
		var parts: PackedStringArray = []
		for node: Node in at.get_children():
			var child: Control = node as Control
			if child == null or not child.visible:
				continue
			parts.append(str(roundi(child.get_combined_minimum_size().x)))
			if next == null or child.get_combined_minimum_size().x > next.get_combined_minimum_size().x:
				next = child
		if parts.size() > 1:
			path.append("%s(%s)" % [at.get_class(), " ".join(parts)])
		if next == null:
			path.append("'%s'" % at.get("text"))
		at = next
	return " > ".join(path)


## Từ dài hơn cả dòng: chữ xuống dòng sẽ bẻ nó làm đôi hoặc cắt mất đuôi.
static func _cut_word(label: Label) -> String:
	for word: String in label.text.replace("\n", " ").split(" ", false):
		# Tên toàn chữ W dài gấp đôi mọi tên thật.
		if Settings.is_large_text() and word == LONG_NAME or word.lstrip("=-").is_empty(): # dòng kẻ trong giấy phép
			continue
		# Bản giả kéo dài chữ dồn cả phần thêm vào từ cuối; đó không phải một từ thật nên chỉ đo phần gốc.
		var real: String = word.rstrip("n") if I18n.stretch > 0.0 else word
		if label.get_theme_font("font").get_string_size(real, HORIZONTAL_ALIGNMENT_LEFT, -1, label.get_theme_font_size("font_size")).x > label.size.x + 1.0:
			return word
	return ""


static func scroll_of(node: Node) -> ScrollContainer:
	var parent: Node = node.get_parent()
	while parent != null and not parent is ScrollContainer:
		parent = parent.get_parent()
	return parent as ScrollContainer

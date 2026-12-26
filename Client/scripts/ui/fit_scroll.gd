class_name FitScroll
extends ScrollContainer
## Mặc định chỉ cuộn khi chọn cỡ chữ lớn. Hộp có danh sách dài có thể cho phép cuộn ở cỡ thường.

const DIALOG: float = 0.86
## Khoảng chừa trên và dưới hộp thoại cao nhất, cộng lại.
const EDGE: float = 16.0

var scroll_at_normal_size: bool = false

## Hộp thoại không có chiều cao sẵn: cao theo nội dung, tối đa phần màn hình này. 0 thì lấp đầy chỗ được cho.
var _share: float = 0.0
var _content: Control


func _init(content: Control, share: float = 0.0) -> void:
	_content = content
	_share = share
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	content.size_flags_vertical = Control.SIZE_EXPAND_FILL
	horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll_deadzone = 12
	add_child(content)


func _ready() -> void:
	refresh()
	Settings.text_scaled.connect(refresh)
	if _share > 0.0:
		_content.minimum_size_changed.connect(_fit)
		get_viewport().size_changed.connect(_fit)


## Gọi lại sau mỗi lần dựng nội dung, để kéo từ trên nút cũng cuộn được.
func refresh() -> void:
	_allow(_always())
	_fit()


func _always() -> bool:
	return scroll_at_normal_size or Settings.is_large_text()


func _allow(scrolls: bool) -> void:
	vertical_scroll_mode = ScrollContainer.SCROLL_MODE_AUTO if scrolls else ScrollContainer.SCROLL_MODE_DISABLED
	scroll_hint_mode = ScrollContainer.SCROLL_HINT_MODE_ALL if scrolls else ScrollContainer.SCROLL_HINT_MODE_DISABLED
	clip_contents = scrolls
	if scrolls:
		UiKit.pass_drags(_content)


func _fit() -> void:
	# Màn có thể dựng lại khi đã bị gỡ khỏi cây; lúc vào lại, _ready hay size_changed sẽ đo tiếp.
	if _share <= 0.0 or not is_inside_tree():
		return
	var need: float = _content.get_combined_minimum_size().y
	var limit: float = get_viewport_rect().size.y * _share
	if not _always():
		# Ở cỡ chữ thường hộp thoại được cao gần kín màn; chỉ khi vẫn không đủ chỗ mới phải cuộn.
		limit = get_viewport_rect().size.y - EDGE - _frame_height()
		if (need > limit) != (vertical_scroll_mode == SCROLL_MODE_AUTO):
			_allow(need > limit)
	custom_minimum_size.y = minf(need, limit) if vertical_scroll_mode == SCROLL_MODE_AUTO else 0.0


## Phần viền và lề của khung chứa.
func _frame_height() -> float:
	var frame: PanelContainer = get_parent() as PanelContainer
	return frame.get_theme_stylebox("panel").get_minimum_size().y if frame != null else 0.0

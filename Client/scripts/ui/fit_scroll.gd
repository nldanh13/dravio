class_name FitScroll
extends ScrollContainer
## Mặc định chỉ cuộn khi chọn cỡ chữ lớn. Hộp có danh sách dài có thể cho phép cuộn ở cỡ thường.

const DIALOG: float = 0.86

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
	var allow_scroll := scroll_at_normal_size or Settings.is_large_text()
	vertical_scroll_mode = ScrollContainer.SCROLL_MODE_AUTO if allow_scroll else ScrollContainer.SCROLL_MODE_DISABLED
	scroll_hint_mode = ScrollContainer.SCROLL_HINT_MODE_ALL if allow_scroll else ScrollContainer.SCROLL_HINT_MODE_DISABLED
	clip_contents = allow_scroll
	if allow_scroll:
		UiKit.pass_drags(_content)
	_fit()


func _fit() -> void:
	# Màn có thể dựng lại khi đã bị gỡ khỏi cây; lúc vào lại, _ready hay size_changed sẽ đo tiếp.
	if _share > 0.0 and is_inside_tree():
		var limit := get_viewport_rect().size.y * _share
		custom_minimum_size.y = minf(_content.get_combined_minimum_size().y, limit) if vertical_scroll_mode == SCROLL_MODE_AUTO else 0.0

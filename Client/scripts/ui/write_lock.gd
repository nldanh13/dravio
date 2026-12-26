class_name WriteLock
extends RefCounted
## Mất mạng thì mọi nút gửi lệnh khóa lại và ghi "Chờ mạng", có mạng thì trở về như cũ (UX04 F-16, UX06 §1).
## [method UiKit.button] tự nhận ra nút gọi thẳng [method GameSession.send]; nút gửi qua một hàm riêng thì gọi [method guard].

const GROUP: StringName = &"write_buttons"
const KEPT_TEXT: StringName = &"lock_text"
const KEPT_DISABLED: StringName = &"lock_disabled"
const KEPT_WIDTH: StringName = &"lock_width"

static var _on: bool = false


static func is_on() -> bool:
	return _on


static func turn(tree: SceneTree, on: bool) -> void:
	if on == _on:
		return
	_on = on
	for node: Node in tree.get_nodes_in_group(GROUP):
		_apply(node as Button)


static func sends(action: Callable) -> bool:
	return action.is_valid() and action.get_object() == Session and action.get_method() == &"send"


static func guard(node: Button) -> Button:
	if not node.is_in_group(GROUP):
		node.add_to_group(GROUP)
		# Màn thường đặt disabled sau khi thêm nút, nên chờ hết khung hình rồi mới khóa.
		# Màn có thể đóng trước khi hàng đợi chạy. Chỉ lấy lại nút lúc xử lý.
		var button: WeakRef = weakref(node)
		node.tree_entered.connect(func() -> void: _apply(button.get_ref() as Button), Object.CONNECT_DEFERRED)
	return node


static func _apply(node: Button) -> void:
	if not is_instance_valid(node) or node.has_meta(KEPT_DISABLED) == _on:
		return
	var words: String = I18n.t("ui.reason.offline")
	if _on:
		node.set_meta(KEPT_DISABLED, node.disabled)
		node.set_meta(KEPT_TEXT, node.text)
		node.disabled = true
		# Nút chỉ có hình hoặc một ký hiệu thì giữ nguyên hình.
		if node.text.length() > 1:
			# Giữ bề ngang cũ để cả hàng không xô lệch.
			node.set_meta(KEPT_WIDTH, node.custom_minimum_size.x)
			node.custom_minimum_size.x = maxf(node.custom_minimum_size.x, node.size.x)
			node.text = words
		return
	node.disabled = node.get_meta(KEPT_DISABLED)
	if node.text == words:
		node.text = node.get_meta(KEPT_TEXT)
	if node.has_meta(KEPT_WIDTH):
		node.custom_minimum_size.x = node.get_meta(KEPT_WIDTH)
		node.remove_meta(KEPT_WIDTH)
	node.remove_meta(KEPT_DISABLED)
	node.remove_meta(KEPT_TEXT)

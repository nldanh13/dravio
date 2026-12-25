extends TestCase


func test_write_button_freed_before_deferred_lock() -> void:
	var tree: SceneTree = Engine.get_main_loop() as SceneTree
	var button: Button = WriteLock.guard(Button.new())
	tree.current_scene.add_child(button)
	check(button.is_in_group(WriteLock.GROUP), "Nút chưa được theo dõi khi vào màn")
	# Đổi màn ngay khi vừa mở. Bộ chạy test kiểm tra lỗi engine ở khung sau.
	button.free()

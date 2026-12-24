class_name WorkPost
extends RefCounted
## Chỗ làm của rồng ở một công trình sản xuất. Giữ tới khi người chơi gọi về.

## Rỗng khi chưa có rồng nào đủ khỏe để vào ca.
var dragon_id: String = ""
## Phần sản lượng thêm lúc này, tính bằng phần trăm của một phần trăm.
var bonus: int = 0

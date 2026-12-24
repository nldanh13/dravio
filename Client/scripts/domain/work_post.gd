class_name WorkPost
extends RefCounted
## Chỗ làm của rồng: ở công trình sản xuất thì giữ tới khi gọi về, ở việc xây thì tới khi xây xong.

## Rỗng khi chưa có rồng nào đủ khỏe để vào ca.
var dragon_id: String = ""
## Phần sản lượng hoặc tốc độ xây thêm lúc này, tính bằng phần trăm của một phần trăm.
var bonus: int = 0

class_name RefundRecord
extends RefCounted
## Một lần hủy việc và phần được hoàn (D11.48).

var at: int = 0
## Một khóa của [constant HistoryRules.GROUPS].
var kind: String = ""
## Loại công trình, nghiên cứu, chuyên môn hoặc hình tiến hóa.
var subject: String = ""
## Cấp đang làm tới, 0 nếu việc không có cấp.
var level: int = 0
var amounts: Dictionary[String, int] = {}

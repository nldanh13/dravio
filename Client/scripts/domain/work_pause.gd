class_name WorkPause
extends RefCounted
## Việc xây không còn thợ (D04.19): tiến độ giữ nguyên tới khi có thợ trở lại.

## Lúc người thợ cuối rời đi.
var at: int = 0
## Số giây một thợ còn phải làm.
var left: int = 0


## Phần đã xong của việc, 0 tới 1.
func done(job: JobState) -> float:
	var worked: int = maxi(0, at - job.start_at)
	return float(worked) / maxi(1, worked + left)

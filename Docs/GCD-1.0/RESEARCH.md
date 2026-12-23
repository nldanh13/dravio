# Nghiên cứu và giả thuyết thiết kế — 2026-12-06

| Nguồn | Kết quả có căn cứ | Áp dụng Wings to Light / giả thuyết cần test |
|---|---|---|
| Ryan, Rigby & Przybylski (2006), DOI [10.1007/s11031-006-9051-8](https://doi.org/10.1007/s11031-006-9051-8) | Bốn nghiên cứu liên hệ tự chủ, năng lực, gắn kết với hứng thú và ý định chơi tiếp. | Hai nhánh tiến hóa; nhiều vai trò; dự báo trước chi phí; không ép PvP, không phạt vắng mặt. |
| Przybylski, Rigby & Ryan (2010), [Motivational Model](https://doi.org/10.1037/a0019440) | Mô hình động lực dựa trên nhu cầu tâm lý, không phải chỉ thời lượng. | Đo tự chủ, cảm giác tiến bộ, tình cảm với rồng bằng phỏng vấn và thang 1–5. |
| [GameAnalytics 2026](https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks) | Dữ liệu năm 2025 từ hơn 16.000 mobile games, khác biệt địa lý và thể loại. | Không coi benchmark là dữ liệu Wings to Light; giữ DIR 5–10 phút 2–4 lần/ngày. Đo cohort Android VN và phân tầng người chơi. |
| [GameAnalytics 2025](https://www.gameanalytics.com/reports/2025-mobile-gaming-benchmarks) | D1/D7/D28, dữ liệu 11.600 game năm 2024, phân tầng thể loại. | Đặt giả thuyết D1 ≥30%, D7 ≥10%, D30 ≥3% (mục tiêu nội bộ, không dự báo); định nghĩa cohort rõ. |
| [Challenge and Retention in Games](https://escholarship.org/uc/item/6k3357qx) | Tác động độ khó phụ thuộc phân khúc và bối cảnh. | Mục tiêu thắng lần đầu 80–95% màn 1–4, 55–80% giữa, 45–70% cuối với đội hình đề xuất; chưa đo. |
| [Quantifying Human Engagement](https://pmc.ncbi.nlm.nih.gov/articles/PMC7058085/) | Có thể đo churn và thời gian vượt ải theo tiến trình. | Đo tỷ lệ bỏ ở từng bước, số lần thua, thời gian từ mở đến thưởng đầu. |
| [Machinations](https://machinations.io/docs/what-is-machinations-systems-simulation-tool) | Mô hình hóa nguồn, bể chứa, dòng chuyển đổi, sink và feedback. | Mô phỏng nguồn/sink theo event; không chốt theo hệ số tăng giá đơn lẻ. |

## Kế hoạch thử nghiệm
- 12–18 người alpha khám phá định tính, chia người chơi nuôi/sưu tầm, xây dựng và chiến thuật; số này là kế hoạch tuyển, không phải mẫu đã khảo sát.
- Beta theo cohort, đo D1/D7/D30 dựa ngày cài và ngày có phiên hoạt động; báo số mẫu và khoảng tin cậy. Tách lỗi crash/reconnect khỏi rời bỏ. D1 không tính mở tự động.
- Tutorial: 4–6 phút, hoàn thành ≥90% người bắt đầu; hatching ≤90s không tính gián đoạn pháp lý bắt buộc; không bước chờ >5 phút mà không có lựa chọn khác.
- Không tối ưu thời gian chơi bằng phạt bỏ game, quảng cáo ép buộc hoặc bán RNG; không real money P1. Đo độ hài lòng 1–5, mục tiêu trung vị ≥4, cùng tỷ lệ giữ chân.
- Telemetry tối thiểu: tutorial_step, job_start/finish/claim, resource_delta(reason, idempotency), dragon_hatch, breed_result, evolve_preview/result, pve_attempt/result, session_start/end; không gửi genome ẩn, số điện thoại, token, nội dung riêng vào analytics.
- Tiêu chí release: không lỗi mất/nhân tài sản, test 2 UID isolation, retry idempotent, 5v5 CPU <500ms, log ≤64KB, thiết bị thấp/trung/cao, profile 30 phút; tham chiếu D24.

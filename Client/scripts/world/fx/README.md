# Hiệu ứng trận

Bốn lớp tách rời, nên nâng cấp lớp nào chỉ sửa đúng chỗ đó.

| Lớp | Nơi sửa | Trả lời câu hỏi |
|---|---|---|
| Công thức | `data/battle_fx.json` → `recipes`, `skills` | Chiêu gồm những lớp hình nào, ở đâu, lúc nào? |
| Phong cách | `data/battle_fx.json` → `styles` | Lửa, băng, sét… trông ra sao? |
| Hình vẽ | `shaders/fx/<tên>.gdshader` | Một hình được vẽ thế nào? |
| Dàn cảnh | `fx_director.gd`, `fx_pool.gd` | Đặt hình đúng chỗ, đúng nhịp, không vượt trần hạt |

## Việc thường làm

- **Chiêu riêng cho một kỹ năng:** thêm một công thức vào `recipes`, rồi ghi `"SKL_xxx": "tên công thức"` vào `skills`. Kỹ năng không ghi thì dùng công thức trùng tên kiểu ra đòn trong `data/pve.json`.
- **Đổi vẻ một nguyên tố:** sửa `styles`. `signature` là hình hiện trên mục tiêu, `mark` là vết để lại trên đất; `residue` có chín kiểu vết và `comet` có chín kiểu đạn bay, chọn theo `form`. `streak` từ 0 (hơi thở cuộn như khói) tới 1 (kéo thành sợi như nước).
- **Khói, nhiệt:** `smoke` là màu khói khi nguội, `heat` là phần tự sáng (từ 0,8 thì cú trúng văng tia lửa), `thick` là khói đặc hay loãng; dưới khoảng 0,6 thì hơi thở thành luồng sợi thay cho khói cuộn.
- **Hình mới, kể cả hình dùng ảnh của họa sĩ:** thêm một tệp shader vào `shaders/fx`, khai tên và cách đặt trong `figures`: `ground` nằm trên đất, `standing` mọc từ chân, `floating` ngang thân, `line` nối hai điểm.

## Một lớp trong công thức

`charge` chạy trong lúc lấy đà (0,5 giây ở 1×), `hit` chạy từ lúc đòn trúng.

| Khóa | Ý nghĩa |
|---|---|
| `draw` | Tên hình, hoặc `signature`, `mark`, hoặc hạt: `gather`, `dust`, `rise`, hoặc `bolt` (đạn bay). `breath` và `roar` loe từ miệng tới giữa nhóm mục tiêu |
| `at` | `caster`, `target` (mục tiêu chính), `each` (từng mục tiêu), `middle` (giữa các mục tiêu), `mouth` (miệng người ra đòn, đi theo đầu) |
| `size` | Bán kính hoặc nửa chiều cao, mét, tự co giãn theo vóc đơn vị. Có `reach` thì cộng thêm khoảng cách tới mục tiêu xa nhất |
| `seconds`, `delay`, `stagger` | Bội số của lúc lấy đà (`charge`) hoặc của 0,4 giây (`hit`); `stagger` là độ trễ thêm cho mỗi mục tiêu kế tiếp |
| `extra` | Lớp phụ: tự bỏ khi nhiều chiêu ra cùng lúc, khi phát 4× hoặc khi máy dưới 30 khung hình/giây |

Test `test_fx.gd` báo ngay nếu gõ sai tên hình, công thức hoặc khóa. Hiệu ứng không được đổi nhịp hay số liệu trận.

## Khói lửa nướng sẵn

`breath`, `blast`, `comet` lấy hình từ mô phỏng lửa ba chiều, `shard`, `rocks` từ khối dựng sẵn, đều là ảnh nhiều khung trong `assets/fx` do `tools/art/bake_fx.py` vẽ ra. Ảnh chỉ chứa độ đục, nhiệt và ánh sáng; màu do shader nhuộm nên chín nguyên tố dùng chung. Hình mới dùng ảnh phải khai trong `FxPool.BOOKS`.

Trong ảnh luồng phun, lửa đập vào một vật cản ở 72% bề ngang (`FxDirector.JET_CONTACT`). Sân đặt mỗi mục tiêu một luồng sao cho thân nó nằm đúng chỗ vật cản, nên lửa cuộn quanh người thật.

## Giữ cho chiêu liền mạch

- Một lớp chính, các lớp khác phải nhường. Lửa đã cuộn quanh người thì không thêm cú nổ hay chớp sao.
- Hết sáng trong một phần tư đầu, sau đó chỉ rách ra và tan. Thấy dài là đã quá dài.
- Người đánh giữ thế tới khi luồng ngừng (`BattleArena.STREAM`), người trúng bị ép suốt lúc đó rồi mới về chỗ chậm.

`fx_dusk.gd` làm nền sân tối nhẹ lúc ra chiêu và hắt ánh màu nguyên tố xuống đất, gộp trong một lượt vẽ.

## Ánh sáng trên thân

`shaders/battle_aura.gdshader` phủ lên thân trong chốc lát: `BattleActor.kindle` cho ánh nguyên tố chạy từ đuôi lên miệng lúc ra chiêu, `flash` làm lóe viền theo màu đòn vừa trúng. Xong thì trả lại lớp phủ sẵn có (dung nham, vân sét, đốm biển sâu).

Trên đảo, hơi thở lúc ngủ, ngáp, mừng nằm ở `world/dragon_breath.gd`.

# Hiệu ứng trận

Bốn lớp tách rời, nên nâng cấp lớp nào chỉ sửa đúng chỗ đó.

| Lớp | Nơi sửa | Trả lời câu hỏi |
|---|---|---|
| Công thức | `data/battle_fx.json` → `recipes`, `skills` | Chiêu gồm những lớp hình nào, ở đâu, lúc nào? |
| Phong cách | `data/battle_fx.json` → `styles` | Lửa, băng, sét… trông ra sao? |
| Hình vẽ | `shaders/fx/<tên>.gdshader` | Một hình được vẽ thế nào? |
| Dàn cảnh | `fx_director.gd`, `fx_pool.gd` | Đặt hình đúng chỗ, đúng nhịp, không vượt trần hạt |

## Phòng thử hiệu ứng

Bấm đúp `EFFECTS.bat`, hoặc `godot --path Client res://tools/fx_lab.tscn`. Chọn rồng và chiêu, chiêu tự lặp lại, xem chậm tới 0,1×. Kéo thanh là thấy ngay, bấm **Lưu** thì ghi vào `data/battle_fx.json`. Tắt dấu chọn ở một lớp để xem riêng các lớp còn lại, việc này không ghi vào tệp. Phím cách để chạy lại.

Sửa tay tệp json hoặc shader khi phòng đang mở thì phòng tự nạp lại trong nửa giây. Chụp dải ảnh để so trước và sau: `godot --path Client res://tools/fx_lab.tscn -- anh.png DRG_006:SKL_001 DRG_015:SKL_014`.

## Muốn đổi gì thì sửa ở đâu

| Muốn | Sửa |
|---|---|
| Màu, độ hẹp ở miệng, độ bung, tốc độ, viền, cỡ của một nguyên tố | Thanh kéo trong phòng thử |
| Một lớp to hơn, lâu hơn, trễ hơn | Thanh kéo của lớp đó |
| Một chiêu khác hẳn các chiêu dùng chung công thức | Nút "Tách riêng cho chiêu này" |
| Thêm hoặc bớt lớp trong chiêu | `recipes` trong `battle_fx.json` |
| Dáng của lửa, băng, nước... | Nhánh `form` trong `breath`, `blast`, `comet` |
| Chất chung: số mảng màu, viền | `fx_matte.gdshaderinc`, một chỗ cho mọi hình |
| Thêm một núm chỉnh | Một dòng trong `FxLibrary.KNOBS` và uniform cùng tên trong shader; thanh kéo tự hiện |

## Việc thường làm

- **Chiêu riêng cho một kỹ năng:** thêm một công thức vào `recipes`, rồi ghi `"SKL_xxx": "tên công thức"` vào `skills`. Kỹ năng không ghi thì dùng công thức trùng tên kiểu ra đòn trong `data/pve.json`.
- **Đổi vẻ một nguyên tố:** sửa `styles`. `signature` là hình hiện trên mục tiêu, `mark` là vết để lại trên đất; `residue` có chín kiểu vết và `comet` có chín kiểu đạn bay, chọn theo `form`.
- **Ánh sáng:** `heat` là phần tự sáng; từ 0,8 thì cú trúng văng tia lửa.
- **Hình mới, kể cả hình dùng ảnh của họa sĩ:** thêm một tệp shader vào `shaders/fx`, khai tên và cách đặt trong `figures`: `ground` nằm trên đất, `standing` mọc từ chân, `floating` ngang thân, `line` nối hai điểm.

## Một lớp trong công thức

`charge` chạy trong lúc lấy đà (0,5 giây ở 1×), `hit` chạy từ lúc đòn trúng.

| Khóa | Ý nghĩa |
|---|---|
| `draw` | Tên hình, hoặc `signature`, `mark`, hoặc hạt: `gather`, `dust`, `rise`, `bolt` (đạn bay), `march` và `roll` (chạy trên đất từ chân người đánh tới mục tiêu: hình riêng của nguyên tố, hoặc cục bụi). `breath` là mỗi mục tiêu một luồng, `roar` là một luồng rộng |
| `at` | `caster`, `target` (mục tiêu chính), `each` (từng mục tiêu), `middle` (giữa các mục tiêu), `mouth` (miệng người ra đòn, đi theo đầu) |
| `size` | Bán kính hoặc nửa chiều cao, mét, tự co giãn theo vóc đơn vị. Có `reach` thì cộng thêm khoảng cách tới mục tiêu xa nhất |
| `seconds`, `delay`, `stagger` | Bội số của lúc lấy đà (`charge`) hoặc của 0,4 giây (`hit`); `stagger` là độ trễ thêm cho mỗi mục tiêu kế tiếp |
| `extra` | Lớp phụ: tự bỏ khi nhiều chiêu ra cùng lúc, khi phát 4× hoặc khi máy dưới 30 khung hình/giây |

Test `test_fx.gd` báo ngay nếu gõ sai tên hình, công thức hoặc khóa. Hiệu ứng không được đổi nhịp hay số liệu trận.

## Chất đất sét

Rồng, quái và sân là khối vẽ tay sắc nét, nên hiệu ứng cũng vậy: mảng màu phẳng, cạnh gọn, viền sẫm mỏng, tan bằng cách teo và đứt mảng chứ không mờ dần. `fx_matte.gdshaderinc` lo phần đó: `cut()` cắt mép, `matte()` chia ba mảng sáng tối. Không thêm khói mềm viền mờ.

- `breath`, `blast` có dáng riêng theo `form`: lửa thành lưỡi, nước và gió thành dải, băng và đất thành mảnh có góc, tối thành đốm mực, sét gãy khúc.
- Mục tiêu nằm ở 72% bề ngang luồng (`FxDirector.JET_CONTACT`), luồng dừng ngay sau đó để đọc được ô nào bị đánh.
- Luồng và cú nổ đặt sau lưng mục tiêu (`FxPool.BEHIND`), nên luôn thấy dáng nó và lúc nó giật lùi.
- `shard`, `rocks` là khối dựng sẵn, ảnh nhiều khung trong `assets/fx` do `tools/art/bake_fx.py` vẽ. Hình mới dùng ảnh phải khai trong `FxPool.BOOKS`.

## Giữ cho chiêu liền mạch

- Một lớp chính, các lớp khác phải nhường. Lửa đã trùm quanh người thì không thêm cú nổ hay chớp sao.
- Hết sáng trong một phần tư đầu, sau đó chỉ rách ra và tan. Thấy dài là đã quá dài.
- Người đánh giữ thế tới khi luồng ngừng (`BattleArena.STREAM`), người trúng bị ép suốt lúc đó rồi mới về chỗ chậm.

`fx_dusk.gd` làm nền sân tối nhẹ lúc ra chiêu và hắt ánh màu nguyên tố xuống đất, gộp trong một lượt vẽ.

## Ánh sáng trên thân

`shaders/battle_aura.gdshader` phủ lên thân trong chốc lát: `BattleActor.kindle` cho ánh nguyên tố chạy từ đuôi lên miệng lúc ra chiêu, `flash` làm lóe viền theo màu đòn vừa trúng. Xong thì trả lại lớp phủ sẵn có (dung nham, vân sét, đốm biển sâu).

Trên đảo, hơi thở lúc ngủ, ngáp, mừng nằm ở `world/dragon_breath.gd`. Luồng phun lúc rồng chọc phá nhau (`world/prank_stream.gd`) dùng chung hình `breath` và màu, núm trong `battle_fx.json`, nên chỉnh một chỗ là đổi cả hai.

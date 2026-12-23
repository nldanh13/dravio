"""Wings to Light GDD 2.0 — bảng số liệu gốc (theo D24, cân chỉnh bằng mô phỏng và playtest).
Chạy: python3 baseline.py > ../../Appendix/NUMBERS_BASELINE.md
"""
import math

def nice(x):
    if x < 100: return int(round(x))
    d = 10 ** (int(math.log10(x)) - 2)  # 3 chữ số có nghĩa
    return int(round(x / d) * d)

def vn(n):
    return f"{n:,}".replace(",", ".")

def dur(h):
    if h * 60 < 1: return f"{round(h * 3600)} giây"
    m = round(h * 60)
    if m < 60: return f"{m} phút"
    if m % 60 == 0 and m < 48 * 60: return f"{m // 60} giờ"
    if m < 48 * 60: return f"{m // 60} giờ {m % 60} phút"
    d, r = divmod(m // 60, 24)
    return f"{d} ngày" + (f" {r} giờ" if r else "")

ERA = lambda hq: 1 if hq < 5 else 2 if hq < 10 else 3 if hq < 18 else 4 if hq < 25 else 5
ROMAN = ['I', 'II', 'III', 'IV', 'V']
ISLAND = {1: 32, 2: 40, 3: 48, 4: 56, 5: 64}
# D24.12 / DIR.05: 5–30 phút ở cấp 1–4, giờ rồi ngày ở giữa, 2–4 tuần mỗi cấp cuối; tổng khoảng 180 ngày
D = 24
HQ_TIME_H = [5/60, 10/60, 15/60, 30/60, 1, 2, 4, 6, 8,
             1*D, 2*D, 3*D, 4*D, 5*D, 6*D, 7*D, 8*D,
             14*D, 16*D, 18*D, 20*D, 22*D, 24*D, 30*D]
CAP_POINTS = {1: 4, 3: 6, 5: 10, 8: 13, 10: 16, 13: 20, 15: 23, 18: 28, 20: 31, 23: 35, 25: 40}

def dragon_cap(hq):
    return CAP_POINTS[max(k for k in CAP_POINTS if k <= hq)]

# D24.08
PROD_BASE = dict(gold=120, food=180, wood=100, stone=80, crystal=5)
GROWTH = 1.18
def prod(res, lvl): return int(PROD_BASE[res] * GROWTH ** (lvl - 1))
def producers(res, hq):  # số công trình sản xuất mỗi loại (D11.25)
    return 2 if (res == 'gold' and hq >= 18) or (res == 'food' and hq >= 10) else 1
def window_income(res, n):  # thu nhập cả cửa sổ nhà chính n (mọi công trình ở cấp n, thu hoạch đủ)
    return prod(res, n) * producers(res, n) * HQ_TIME_H[n - 1]

# DIR.10: giá nhà chính cuối game gắn với thu nhập cửa sổ để tiêu bớt tài nguyên dư
def hq_alpha(n): return 0.55 * min(1, max(0, (n - 10) / 4))
def hq_cost(n):  # nâng n -> n+1 (bảng checkpoint D24.12, đề xuất)
    g = 400 * 1.32 ** (n - 1)
    a = hq_alpha(n)
    gold = max(g, a * window_income('gold', n))
    wood = max(0.8 * g, a * window_income('wood', n))
    stone = max(0.6 * g, a * window_income('stone', n)) if n >= 2 else 0
    return dict(gold=nice(gold), wood=nice(wood), stone=nice(stone),
                crystal=nice(0.02 * gold) if n >= 10 else 0)
# D24.09: 8 giờ cơ sở, tăng theo cấp, trần 24 giờ (cấp cho tối đa 17,6 giờ, phần còn lại cho nghiên cứu)
def buffer_h(lvl): return min(24, 8 + 0.4 * (lvl - 1))

# D24.10 bảng D24
def protect_hq(n): return int(1000 * 1.25 ** (n - 1))
def protect_store(l): return int(1000 * 1.35 ** (l - 1)) if l > 0 else 0

# D24.11: giá Lv1 theo bảng D24 × 1,32^(cấp đích−1); thời gian gốc × 1,25^(cấp đích−1)
BUILD = [  # tên, giá Lv1, thời gian Lv1 (phút)
    ("Nông trại", dict(gold=200), 2),
    ("Mỏ vàng", dict(wood=100, stone=100), 2),
    ("Xưởng gỗ", dict(gold=150), 2),
    ("Mỏ đá", dict(gold=180, wood=50), 2),
    ("Kho cơ bản", dict(wood=200, stone=150), 3),
    ("Học viện", dict(gold=400, wood=300, stone=200), 5),
]
RES_VN = dict(gold="vàng", food="thức ăn", wood="gỗ", stone="đá", crystal="tinh thể")
# DIR.09: mỗi cấp công trình (từ cấp 2) gồm 2 bậc; mỗi bậc 55% giá cấp cũ; thời gian bậc
# = max(công thức cũ, 8% thời gian nâng nhà chính ở cửa sổ đó) để thợ luôn có việc
BAC_COST = 0.55
BAC_TIME_SHARE = 0.08
def bcost(base, lvl): return {k: nice(v * 1.32 ** (lvl - 1)) for k, v in base.items()}
def bac_cost(base, lvl): return {k: nice(BAC_COST * v * 1.32 ** (lvl - 1)) for k, v in base.items()}
def btime_h(base_min, lvl): return base_min * 1.25 ** (lvl - 1) / 60
def bac_time_h(base_min, lvl): return max(btime_h(base_min, lvl), BAC_TIME_SHARE * HQ_TIME_H[min(lvl, 24) - 1])

out = []
p = out.append
p("# Bảng số liệu gốc — GDD 2.0")
p("")
p("**Theo D24 (baseline thử nghiệm, cân chỉnh bằng mô phỏng và playtest).** Sinh tự động bằng [Simulations/Numbers/baseline.py](../Simulations/Numbers/baseline.py); muốn đổi số thì sửa hệ số trong script rồi chạy lại, không sửa tay bảng. Mọi tài liệu `*-Detail.md` dùng chung bảng này. Hệ số nào D24 đã ghi thì lấy đúng D24; hệ số D24 để mở (giá nhà chính, thời gian gốc công trình, đệm theo cấp) là đề xuất của bảng này.")
p("")
p("## 1. Hệ số chung")
p("| Hệ số | Giá trị | Nguồn |")
p("|---|---|---|")
p("| Sản lượng | `floor(rate1 × 1,18^(L−1))` mỗi giờ; rate1: vàng 120, thức ăn 180, gỗ 100, đá 80, tinh thể 5 | D24.08 |")
p("| Trần tổng bổ trợ sản xuất | +100% từ mọi nguồn, cộng rồi chặn, không nhân | D24.15 |")
p("| Đệm nội bộ | 8 giờ sản lượng cơ sở ở cấp 1, +0,4 giờ mỗi cấp (17,6 giờ ở cấp 25), nghiên cứu thêm; trần 24 giờ | D24.09 (mức tăng theo cấp là đề xuất) |")
p("| Ngưỡng bảo vệ | `floor(1.000 × 1,25^(H−1))` từ nhà chính + `floor(1.000 × 1,35^(L−1))` từ kho, mỗi tài nguyên cơ bản; tinh thể dùng 100 thay 1.000 | D24.10 bảng D24 |")
p("| Nâng công trình | Từ cấp 2, mỗi cấp gồm **2 bậc**. Mỗi bậc: giá `0,55 × giá Lv1 × 1,32^(cấp đích−1)`; thời gian `max(thời gian Lv1 × 1,25^(cấp đích−1), 8% thời gian nâng nhà chính ở cấp đích)` | D24.11, DIR.09 |")
p("| Nâng nhà chính | Vàng `400 × 1,32^(n−1)`; gỗ 80%, đá 60% (từ cấp 2), tinh thể 2% (từ cấp 10). Từ cấp 11, mỗi tài nguyên lấy giá trị lớn hơn giữa công thức trên và `α(n) × thu nhập cả cửa sổ`, với `α(n) = 0,55 × min(1, (n−10)/4)`. Thời gian 5 phút → 30 ngày, tổng khoảng 180 ngày | D24.12, DIR.05, DIR.10 (giá là đề xuất) |")
p("| Cấp tối đa công trình | Bằng cấp nhà chính | D04.10 |")
p("")
p("## 2. Nhà chính")
p("| Cấp | Thời đại | Đảo | Trần rồng | Nâng lên cấp sau: vàng | gỗ | đá | tinh thể | thời gian |")
p("|---:|---|---|---:|---:|---:|---:|---:|---|")
tot_t = 0
for n in range(1, 26):
    e = ERA(n); isl = ISLAND[e]
    if n < 25:
        c = hq_cost(n); t = HQ_TIME_H[n - 1]; tot_t += t
        p(f"| {n} | {ROMAN[e-1]} | {isl}×{isl} | {dragon_cap(n)} | {vn(c['gold'])} | {vn(c['wood'])} | {vn(c['stone'])} | {vn(c['crystal'])} | {dur(t)} |")
    else:
        p(f"| 25 | V | 64×64 | 40 | tối đa | | | | |")
p("")
p(f"Tổng thời gian nâng nhà chính 1 → 25 (chưa tăng tốc): **{dur(tot_t)}** (khoảng {f'{tot_t/24/30:.1f}'.replace('.', ',')} tháng), đúng mục tiêu 6 tháng trở lên của [Định hướng DIR.05](../00-Product/DIR-2026-12-06-Direction.md). Thời gian là sàn cứng; tài nguyên có thể kéo dài thêm (§3).")
p("")
p("## 3. Sản lượng mỗi giờ theo cấp công trình")
p("| Cấp | Vàng | Thức ăn | Gỗ | Đá | Tinh thể | Đệm (giờ) | Đệm vàng |")
p("|---:|---:|---:|---:|---:|---:|---:|---:|")
for L in [1,2,3,4,5,6,8,10,12,15,18,20,22,24,25]:
    p(f"| {L} | {vn(prod('gold',L))} | {vn(prod('food',L))} | {vn(prod('wood',L))} | {vn(prod('stone',L))} | {vn(prod('crystal',L))} | {f'{buffer_h(L):.1f}'.replace('.', ',')} | {vn(int(prod('gold',L)*buffer_h(L)))} |")
p("")
p("Công trình tinh thể mở ở nhà chính 10. Nông trại #2 mở ở nhà chính 10, mỏ vàng #2 ở cấp 18 (D11.25).")
p("")
p("**Giờ sản xuất vàng để trả giá nâng nhà chính** (mọi mỏ vàng cùng cấp nhà chính, chưa tính rồng, nghiên cứu, khai thác, thưởng):")
p("| Nhà chính | Giá vàng | Vàng/giờ | Giờ sản xuất | Thời gian nâng |")
p("|---:|---:|---:|---:|---|")
for n in [1,3,5,8,10,13,15,18,20,22,24]:
    mines = 2 if n >= 18 else 1
    g = prod('gold', n) * mines
    p(f"| {n} | {vn(hq_cost(n)['gold'])} | {vn(g)} | {f'{hq_cost(n)['gold']/g:.1f}'.replace('.', ',')} | {dur(HQ_TIME_H[n-1])} |")
p("")
p("## 4. Nâng công trình (D24.11)")
p("| Công trình | Giá Lv1 | Thời gian Lv1 |")
p("|---|---|---|")
for name, base, tm in BUILD:
    p(f"| {name} | {', '.join(f'{vn(v)} {RES_VN[k]}' for k, v in base.items())} | {tm} phút |")
p("Nông trại đầu tiên miễn phí trong tân thủ (D02). Công trình tinh thể: 1.500 vàng + 1.500 đá; kho tinh thể: 1.000 vàng + 1.000 đá; 5 phút; từ cấp 2 thêm tinh thể bằng 2% giá vàng (đề xuất). Tổ rồng: 150 vàng + 150 thức ăn, 2 phút (đề xuất). Lv1 là giá xây; cấp đích L trả giá Lv1 × 1,32^(L−1).")
p("")
p("Giá trong bảng là **mỗi bậc** (mỗi cấp có 2 bậc, DIR.09). Bậc đầu cho nửa mức tăng của cấp (sản lượng, ngưỡng bảo vệ, hiệu ứng tính theo `cấp − 0,5`), bậc sau hoàn tất cấp.")
p("")
p("| Cấp đích | Nông trại: vàng | Mỏ vàng: gỗ = đá | Kho: gỗ | đá | Học viện: vàng | Thời gian mỗi bậc (Lv1 2 phút) | (Lv1 5 phút) |")
p("|---:|---:|---:|---:|---:|---:|---|---|")
for L in [2,3,5,8,10,13,15,18,20,22,24,25]:
    p(f"| {L} | {vn(nice(BAC_COST*200*1.32**(L-1)))} | {vn(nice(BAC_COST*100*1.32**(L-1)))} | {vn(nice(BAC_COST*200*1.32**(L-1)))} | {vn(nice(BAC_COST*150*1.32**(L-1)))} | {vn(nice(BAC_COST*400*1.32**(L-1)))} | {dur(bac_time_h(2,L))} | {dur(bac_time_h(5,L))} |")
p("")
p("## 5. Ngưỡng bảo vệ mỗi tài nguyên cơ bản")
p("| Nhà chính H = kho L | Từ nhà chính | Từ kho | Tổng | Giá vàng nâng nhà chính | Tỷ lệ |")
p("|---:|---:|---:|---:|---:|---:|")
for n in [1,3,5,8,10,13,15,18,20,22,24,25]:
    a = protect_hq(n); b = protect_store(n); c = hq_cost(min(n,24))['gold']
    p(f"| {n} | {vn(a)} | {vn(b)} | {vn(a+b)} | {vn(c)} | {f'{(a+b)/c:.1f}'.replace('.', ',')}× |")
p("")
p("Tinh thể: một phần mười các số trên. Kim cương không bao giờ bị cướp (D11.39). Ngưỡng D24 rộng: phần lớn người chơi giữ tài nguyên trong ngưỡng, chỉ người tích trữ lớn mới có phần rủi ro.")
p("")
p("## 6. Thợ xây (D24.06–07)")
p("| Thợ | Cách mở | Hiệu suất biên | Hệ số tốc độ khi cùng một dự án |")
p("|---:|---|---:|---:|")
acc = 0
for i, (how, m) in enumerate([("Có sẵn",1.0),("Có sẵn",0.65),("Hoàn thành Hành trình đầu tiên hoặc nhà chính 4",0.45),("250 kim cương",0.30),("750 kim cương, sau thợ 4",0.20)], 1):
    acc += m
    p(f"| {i} | {how} | {int(m*100)}% | {f'{acc:.2f}'.replace('.', ',')} |")
p("")
p("Rồng hỗ trợ xây: trần +30% (D24.07).")
p("")
p("## 7. Nghiên cứu (D24.13–15)")
p("```")
p("tổng_giá(cấp)   = giá_cấp1(thời đại, loại) × 1,5^(cấp−1)          chia 55% tài nguyên chính, 45% tài nguyên phụ của nhánh")
p("tinh_thể        = +5% tổng_giá từ thời đại III")
p("T_gốc(cấp)      = min(trần(thời đại), T_min(thời đại) × 1,6^(cấp−1) × hệ_số_loại)   S 1,0 | U 1,5")
p("giảm            = min(70%, thời_đại_cũ 50% + Học_viện 2%×(cấp−1) tối đa 30% + sự_kiện 20%)")
p("```")
p("| Thời đại | Nhà chính mở | Khung giá cấp 1 (D24) | S cấp 1 | U cấp 1 | S cấp 3 | T_min | Trần thời gian | S cấp 1 / cấp 3 | U |")
p("|---|---:|---|---:|---:|---:|---|---|---|---|")
RS = [(1,1,"200–1.000",200,500,1/60,0.5),(2,5,"1.000–4.000",1000,2500,0.5,2),(3,10,"4.000–15.000",4000,10000,2,8),(4,18,"15.000–60.000",15000,37500,8,24),(5,25,"60.000–200.000",60000,150000,16,48)]
for e,hq,frame,s1,u1,tmin,cap in RS:
    t1 = min(cap,tmin); t3 = min(cap,tmin*1.6**2); tu = min(cap,tmin*1.5)
    p(f"| {ROMAN[e-1]} | {hq} | {frame} | {vn(s1)} | {vn(u1)} | {vn(nice(s1*2.25))} | {dur(tmin)} | {dur(cap)} | {dur(t1)} / {dur(t3)} | {dur(tu)} |")
p("")
p("Nhánh và tài nguyên: Kinh tế gỗ + đá; Rồng thức ăn + vàng; Chiến đấu vàng + đá; Khám phá gỗ + thức ăn. Mỗi chỉ số tối đa +30% từ nghiên cứu (D24.15).")
p("")
p("## 8. Kinh nghiệm")
p("| Cấp | EXP rồng lên cấp sau `floor(100×L^1,35)` | Cộng dồn | EXP thủ lĩnh `floor(200×L^1,25)` | Cộng dồn |")
p("|---:|---:|---:|---:|---:|")
cd = ct = 0
for L in range(1, 50):
    d = int(100 * L ** 1.35); t = int(200 * L ** 1.25); cd += d; ct += t
    if L in (1,2,5,10,15,20,25,30,35,40,45,49):
        p(f"| {L} | {vn(d)} | {vn(cd)} | {vn(t)} | {vn(ct)} |")
p("")
p("Rồng: trần cấp theo loài và tiềm năng (D24.23). Thủ lĩnh: trần cấp 50, EXP chỉ từ nhiệm vụ và thành tựu (D24.24).")
p("")
p("## 9. Kiểm tra nhịp 6 tháng (DIR.09–10)")
p("Mô hình thô cho mỗi cửa sổ nhà chính n (từ lúc đạt cấp n đến khi nâng xong lên n+1): mọi công trình kinh tế ở cấp n, thu hoạch đủ; trong cửa sổ nâng 2 bậc cho 8 công trình (nông trại, mỏ vàng, xưởng gỗ, mỏ đá, kho, Học viện, tổ rồng, tinh thể từ cấp 11), tính cả công trình thứ hai. Chưa tính nghiên cứu, lai giống, khai thác, nhiệm vụ, PvE, PvP. Số dương là tài nguyên dư phải tiêu vào nghiên cứu/lai; số âm là người chơi chờ thêm để đủ tài nguyên.")
p("")
p("| Nhà chính n | Cửa sổ | Thu nhập vàng | Tiêu công trình | Giá nhà chính | Dư vàng / ngưỡng | Dư gỗ / ngưỡng | Dư đá / ngưỡng | Thợ bận (2 thợ) |")
p("|---:|---|---:|---:|---:|---:|---:|---:|---:|")
SIMB = [("farm",dict(gold=200),2),("gold",dict(wood=100,stone=100),2),("wood",dict(gold=150),2),("stone",dict(gold=180,wood=50),2),("store",dict(wood=200,stone=150),3),("acad",dict(gold=400,wood=300,stone=200),5),("nest",dict(gold=150,food=150),2),("crystal",dict(gold=1500,stone=1500),5)]
for n in [5,8,10,11,12,13,15,17,18,20,22,24]:
    T = HQ_TIME_H[n-1]
    spend = dict(gold=0, wood=0, stone=0); busy = 0
    for nm, base, tm in SIMB:
        if nm == 'crystal' and n < 11: continue
        cnt = 2 if (nm == 'farm' and n >= 10) or (nm == 'gold' and n >= 18) else 1
        for k, v in base.items():
            if k in spend: spend[k] += 2 * BAC_COST * v * 1.32 ** (n - 1) * cnt
        busy += cnt * 2 * bac_time_h(tm, n)
    c = hq_cost(n); prot = protect_hq(n) + protect_store(n)
    sur = {r: (window_income(r, n) - spend[r] - c[r]) / prot for r in ('gold', 'wood', 'stone')}
    f = lambda x: f"{x:+.1f}".replace('.', ',') + "×"
    p(f"| {n} | {dur(T)} | {vn(int(window_income('gold', n)))} | {vn(int(spend['gold']))} | {vn(c['gold'])} | {f(sur['gold'])} | {f(sur['wood'])} | {f(sur['stone'])} | {min(100, round(100 * busy / (2 * T)))}% |")
p("")
p("Đọc bảng: cuối game phần dư trước nghiên cứu khoảng 1× ngưỡng bảo vệ, và nghiên cứu thời đại IV–V (15.000–200.000 mỗi nút cấp 1, ×1,5 mỗi cấp) đủ sức hút phần này. Giữa game (11–17) hơi thiếu vàng/đá: người chơi chờ thêm khoảng 1–2 ngày mỗi cấp hoặc bù bằng khai thác, nhiệm vụ, PvE. Thợ bận 70–80% thời gian cửa sổ, nên luôn có việc xếp hàng. Đây là mô hình thô; simulator đầy đủ (D24) vẫn cần chạy trước khi khóa cấu hình.")
print("\n".join(out))

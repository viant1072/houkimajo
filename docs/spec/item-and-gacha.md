# Trang bị, tinh linh và gacha

> Thuộc module `Assets/_Game/Scripts/Progression/` — namespace `Houkimajo.Progression`.
> Spec này **thay thế** mô hình trang bị cũ (3 ô Chổi/Mũ/Bùa, không có độ hiếm) trong
> [`../progression.md`](../progression.md). Chốt với anh hai ngày 08/12/2026; nguồn nháp
> là `.dump/item-and-gacha.md`.
>
> **Trạng thái triển khai:** vòng chơi đã có trong Unity. Các con số đánh dấu
> *(đề xuất)* là giá trị khởi đầu để cân chỉnh sau playtest.
> Xem [kết quả kiểm chứng](../../output/validation/item-and-gacha/README.md).

## Goal

Biến phần thưởng giữa các màn thành vòng lặp **sưu tầm → nâng cấp → mạnh hơn**:

1. Đánh boss → boss rơi **rương** → mở ra vàng + **đá phép** (+ đôi khi trang bị).
2. Sang **map thương nhân** → mua đồ thường bằng vàng, **quay gacha** bằng đá phép,
   lắp đồ và nâng cấp ở màn hình trang bị.
3. Vào màn tiếp theo với gậy phép (quyết định bộ skill), trang bị và tinh linh đã chọn.

Nguyên tắc tách nguồn: **vàng** → đồ thường + chi phí nâng cấp; **đá phép** → gacha;
**mảnh** (từ đồ trùng) → vượt mốc nâng cấp. Đồ hiếm, gậy và tinh linh không mua được.

## Requirements

### 1. Độ hiếm

Thứ tự từ thấp đến cao: **A < S < SR < SSS**.

| Độ hiếm | Khung | Cấp tối đa | Hệ số chỉ số *(đề xuất)* | Tỉ lệ gacha |
|---|---|---:|---:|---:|
| A   | Đồng  | 15 | ×1.0 | 60% |
| S   | Bạc   | 20 | ×1.3 | 28% |
| SR  | Tím   | 25 | ×1.7 | 10% |
| SSS | Vàng  | 30 | ×2.2 |  2% |

> Bản nháp ghi S = bạc/15 và A = đồng/20; đã sửa để đồng < bạc < tím < vàng và cấp
> tối đa tăng dần theo độ hiếm. Dòng "nâng cấp từ level 1 đến 10" trong nháp bỏ, dùng bảng trên.

- Gậy phép và tinh linh **không chia độ hiếm**, luôn có cấp tối đa 30, khung vàng, và
  nằm trong nhóm SSS của gacha.

### 2. Ô trang bị

8 ô trang bị + 1 ô tinh linh. Mỗi ô lắp đúng một món. Ô Chổi cũ bị bỏ (chổi là thú cưỡi, không phải trang bị).

| Ô | Chỉ số chính *(đề xuất)* | Giá trị Lv1 ở hệ số ×1.0 |
|---|---|---|
| Gậy phép | `bulletDamage` + quyết định bộ skill Q/E/R (mục 3) | +2 sát thương đạn |
| Áo choàng | `maxHP` + `armor` | +8 HP, +2% giáp |
| Mũ | `maxMP` + `manaRegen` | +8 MP, +0.3 MP/giây |
| Bùa chú | `magicResistance` | +3% kháng phép |
| Găng tay | `fireRate%` | +3% tốc độ bắn |
| Phụ kiện | `skillDamage%` + `cooldownReduction%` | +3% sát thương skill, +1.5% giảm hồi chiêu |
| Giày | `moveSpeed%` + `grazeRadius` | +3% tốc độ bay, +5% bán kính graze |
| Tinh thể | `ultChargeGain%` + `magnetRadius` | +4% tích năng lượng R, +10% bán kính hút |

- Công thức chỉ số *(đề xuất)*: `value = baseLv1 × rarityMult × (1 + 0.06 × (level − 1))`.
  Ví dụ áo choàng SSS Lv30: 8 × 2.2 × 2.74 ≈ +48 HP.
- **Giáp (`armor`)** là chỉ số mới: giảm phần trăm mọi loại sát thương, cộng dồn với kháng
  phép cho đạn Magic. Tổng mức giảm bị kẹp ở 60% và mỗi hit vẫn mất ít nhất 1 HP.
- Mỗi ô ở mỗi độ hiếm có **1 món** *(đề xuất)*, tức 7 ô × 4 độ hiếm = 28 món trang bị,
  cộng 3 gậy và 3 tinh linh, tổng **34 món**. Asset vẽ theo bảng này.
- **Tinh thể** khi lắp sẽ hiện vòng tròn phép thuật dưới chân nhân vật. Vòng là visual con
  của Player, nằm dưới sprite nhân vật, không có collider:
  A vòng đồng đơn · S vòng bạc có ký tự rune · SR hai vòng tím quay ngược chiều · SSS lục
  giác vàng xoay chậm + phát sáng.
- Áo choàng theo hệ (lửa/sét/…) để sau, xem Non-goals.

### 3. Gậy phép và skill

Skill Q/E/R **đi theo gậy đang cầm**, không lắp riêng từng ô nữa. Dùng lại 12 skill đã có,
chưa cần vẽ skill mới *(đề xuất phân bổ)*:

| Gậy | Q | E | R |
|---|---|---|---|
| Gậy Ánh Sáng (tặng lúc bắt đầu) | Tên Lửa Ma Thuật | Khiên Phép | Tia Sao Băng |
| Gậy Sấm Sét | Sét Lan | Dịch Chuyển | Ngưng Đọng |
| Gậy Lửa | Cầu Lửa | Hoá Giải | Mưa Thiên Thạch |

- Ba skill còn dư (Mưa Băng Tiễn, Đồng Hồ Cát, Triệu Hồi Linh Thú) dành cho **Gậy Băng**
  nếu làm sau, khớp với tinh linh Chim băng giá.
- Cấp skill (1–5) suy ra từ cấp gậy: gậy Lv **1 / 6 / 12 / 18 / 24** → skill Lv **1 / 2 / 3 / 4 / 5**
  *(đề xuất)*. Gậy Lv25–30 chỉ tăng `bulletDamage`.
- Bỏ nâng cấp skill riêng bằng vàng. `SkillSO` vẫn giữ dữ liệu cấp 1–5. Thêm `StaffSO`
  tham chiếu 3 `SkillSO` (Q/E/R), không nhân bản dữ liệu skill.
- Đổi gậy chỉ được làm ở map thương nhân. Năng lượng R đặt lại về 0 khi vào màn.
- Phím debug F1/F2/F3 (đổi skill) vẫn chỉ có trong Editor và ghi đè tạm, không lưu.

### 4. Tinh linh (pet)

- Chỉ có từ gacha (nhóm SSS), không bán ở shop, cấp tối đa 30.
- Bay theo nhân vật (visual con, có độ trễ khi đi theo), **không tấn công**, chỉ cộng chỉ số:

| Tinh linh | Chỉ số Lv1 *(đề xuất)* |
|---|---|
| Mèo ánh sáng | +3% sát thương đạn, +5 HP tối đa |
| Cú sấm sét | +3% tốc độ bắn, +2% giảm hồi chiêu |
| Chim băng giá | +8 MP tối đa, +3% kháng phép |

- Tăng theo cùng công thức với trang bị, hệ số ×2.2. Ô pet trên HUD hiện icon tinh linh đang mang.

### 5. Sở hữu, mảnh và nâng cấp

- **Mỗi món chỉ sở hữu một bản.** Nhận lại món đã có (từ gacha, rương hoặc shop) thì món đó
  đổi thành **mảnh** của chính nó: A 5 · S 10 · SR 20 · SSS/gậy/pet 40 mảnh *(đề xuất)*.
- Mỗi lần lên cấp tốn **vàng**: `gold = 30 × rarityMult × levelHiệnTại` *(đề xuất)*.
- Vượt **mốc cấp** (10→11, 20→21) còn tốn thêm **mảnh**, đúng bằng số mảnh của 1 bản trùng.
  Ví dụ món SSS muốn lên Lv30 cần 2 bản trùng; món A lên Lv15 cần 1.
- Thiếu vàng hoặc mảnh, hoặc đã đạt cấp tối đa: không trừ gì, nút bị khóa và hiện lý do.
- Không bán trang bị lấy vàng. Món đã sở hữu thì luôn ở trong kho.

### 6. Đá phép và gacha

- **1 đá = 1 lượt quay.** Có nút x1 và x10. Quay x10 tốn 10 đá, không giảm giá, không có
  bảo đảm riêng *(đề xuất, giữ đơn giản)*.
- Quay theo 2 bước: chọn độ hiếm theo tỉ lệ ở mục 1, sau đó chọn đều một món trong nhóm
  đó. Nhóm SSS gồm 7 trang bị SSS, 3 gậy và 3 tinh linh.
- **Pity:** bộ đếm tăng mỗi lượt quay. Lượt thứ 30 kể từ lần ra SSS gần nhất chắc chắn ra
  SSS. Ra SSS (tự nhiên hoặc do pity) thì bộ đếm về 0. Bộ đếm được lưu.
- Kết quả được tính và **lưu xong trước** khi chạy hiệu ứng mở, nên thoát game giữa chừng
  không làm mất đá hay ra đồ hai lần. Random dùng `System.Random` riêng của hệ gacha.
- Khi mở kết quả, đá phép xoay trong vòng ấn rồi thẻ hiện với ánh sáng theo độ hiếm.
  Lượt x10 lật thẻ lần lượt. **Hiện tất cả** hoặc Escape hiện ngay toàn bộ kết quả đang mở.
- Nguồn đá phép:
  - Rương boss (mục 7).
  - Shop thương nhân: **200 vàng/viên, tối đa 5 viên mỗi lần làm mới** *(đề xuất)*. Kho
    làm mới khi thắng một boss, không làm mới khi vào map từ menu chính (chặn việc ra vào
    menu để mua thêm).

### 7. Rương boss

- Boss chết → rơi **rương** tại vị trí boss. Mỗi boss có **một loại rương cố định**, boss
  càng về sau rương càng xịn:

| Boss | Vàng | Đá phép | Thêm *(đề xuất)* |
|---|---:|---:|---|
| Màn 1 — Rừng Đêm | 300 | 5 | 30% ra 1 món A |
| Màn 2 — Đầm Lầy Bí Ngô | 500 | 8 | 40% ra 1 món A/S (70/30) |
| Màn 3 — Tháp Phù Thuỷ | 800 | 12 | 50% ra 1 món S/SR (75/25) |

- Rương không bao giờ ra SSS, gậy hay tinh linh, để giữ giá trị cho gacha.
- Chơi lại màn đã qua: rương cho 1/3 vàng và đá (làm tròn xuống), không ra trang bị *(đề xuất)*.
- Phần thưởng được **tính và lưu ngay khi boss chết**. Người chơi bay chạm vào rương thì mở
  bảng "Mở rương" (pause, hiệu ứng mở, liệt kê vật phẩm, nút **Nhận**) rồi chuyển sang map
  thương nhân. Rương không biến mất. Màn chỉ kết thúc khi đã mở rương.
- Đồ từ rương mà đã sở hữu thì đổi thành mảnh như mục 5.

### 8. Map thương nhân

- Là scene riêng (`Merchant`). **Chỉ vào được** khi:
  1. Vừa mở rương sau khi thắng boss, hoặc
  2. Chọn nút **Thương nhân** ở menu chính.
- **Không còn shop giữa trận.** Bỏ phím B, bỏ shop đầu stage, bỏ checkpoint `openShopAfter`.
  Bình HP phải mua ở thương nhân trước khi vào màn. Trong trận vẫn dùng bình bằng phím 1.
- Nhân vật bay tự do trong map nhỏ, không có quái. Lại gần NPC thương nhân rồi nhấn **F**
  để mở giao diện gồm 3 tab: **Cửa hàng** (vàng: bình, đồ A/S, đá phép), **Gacha**,
  **Trang bị**. Escape đóng giao diện.
- Cổng ra: **Màn tiếp theo** (hoặc chọn màn đã mở khóa) và **Về menu**. Lưu game khi rời map.

### 9. Màn hình trang bị

Bố cục theo wireframe của anh hai (08/12/2026), chia 3 cột:

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ ┌ Bảng thông số ─┐   [Vũ khí ]┌──────────┐[Mũ     ]    [Tất cả][Trang bị][Túi đồ]│
│ │ HP             │   [Bùa chú]│  Avatar  │[Áo     ]    ┌──┬──┬──┬──┬──┐       │
│ │ MP             │   [Tinh thể]│ (ảnh động)│[Găng tay]    ├──┼──┼──┼──┼──┤       │
│ │ Giáp           │   [Phụ kiện]│          │[Giày   ]    │  lưới 5 cột │       │
│ │ Tốc độ         │            └──────────┘             │  cuộn dọc   │       │
│ │ Sức mạnh       │   ┌ Tinh linh ┐   ┌ (trống)  ┐       ├──┼──┼──┼──┼──┤       │
│ │ (chỉ số phụ)   │   └───────────┘   └──────────┘       └──┴──┴──┴──┴──┘       │
│ └────────────────┘   [Q +n]      [E +n]      [R +n]                            │
└──────────────────────────────────────────────────────────────────────────────┘
```

- **Cột trái, bảng thông số nhân vật:** 5 dòng chính là **HP, MP, Giáp, Tốc độ, Sức mạnh**,
  tương ứng `maxHP`, `maxMP`, `armor`, `moveSpeed`, `bulletDamage`. Bên dưới liệt kê các chỉ
  số phụ đang khác 0 (kháng phép, tốc độ bắn, sát thương skill, giảm hồi chiêu…). Số đọc từ
  `PlayerStats`, cùng nguồn với gameplay.
- **Cột giữa:** avatar ảnh động ở giữa. 4 ô bên trái là **Vũ khí, Bùa chú, Tinh thể, Phụ
  kiện**, 4 ô bên phải là **Mũ, Áo, Găng tay, Giày**. Dưới avatar có ô **Tinh linh (Pet)**
  và một **ô để trống** (chưa quyết dùng vào việc gì, xem Open questions; khi code thì chừa chỗ, không đặt nội dung tạm). Hàng
  cuối là 3 ô **Q / E / R** của gậy đang lắp, kèm cấp skill dạng **+n**.
- **Cột phải:** 3 tab lọc **Tất cả / Trang bị / Túi đồ**, lưới 5 cột cuộn dọc. Ô đồ có
  khung màu theo độ hiếm và số cấp. Túi đồ chứa đồ tiêu hao.
- Chọn một món sẽ hiện chỉ số hiện tại, so sánh trước/sau khi lắp, cấp và giá lên cấp kế
  tiếp, số mảnh đang có. Các hành động: **Lắp / Tháo / Nâng cấp**. Khung màu theo độ hiếm.
- Màn hình này dùng chung cho tab Trang bị ở thương nhân và mục Kho đồ/Trang bị trong
  menu pause (khung UI đã có, xem `ui.md`). **Trong trận chỉ xem**, lắp/tháo/nâng cấp chỉ
  làm được ở thương nhân (chốt 08/12/2026). Chi tiết món và nút hành động hiện ở bảng chọn
  món, không dùng ô trống kia.
- Riêng ô gậy luôn phải có một gậy. Muốn đổi gậy thì lắp gậy khác vào, không tháo trống được.

### 10. Chỉ số và runtime

- `PlayerStats` = base (`PlayerBaseStatsSO`) + trang bị + tinh linh + thẻ bị động. Tính lại
  khi thay đồ hoặc lên cấp đồ, phát `OnStatsChanged`, không tính mỗi frame (giữ nguyên quy
  tắc trong `progression.md`).
- Thêm vào danh sách chỉ số: `armor`, `ultChargeGain%`.
- Dữ liệu ScriptableObject, id string ổn định: `EquipmentSO` (`id`, `slot`, `rarity`,
  `baseModifiers[]`, `icon`, `price` nếu bán), `StaffSO : EquipmentSO` (+ 3 skill), `PetSO`
  (+ prefab visual), `GachaConfigSO` (tỉ lệ, pity, các nhóm), `ChestSO` (theo boss),
  `RarityConfigSO` (khung, cấp tối đa, hệ số, số mảnh). Trạng thái runtime (cấp, mảnh) không
  ghi vào SO.

### 11. Lưu game (save v4)

- Thêm vào save: `spellStones`, `gachaPity`, `stoneStockRemaining`, danh sách
  `{ itemId, level, shards }` đã sở hữu, `equipped` theo ô, `petId`, cờ đã nhận rương lần
  đầu theo stage.
- **Chuyển từ v3:** tặng Gậy Ánh Sáng Lv1 và lắp vào. Danh sách skill/cấp đã mua bằng vàng
  được **hoàn lại vàng** theo bảng giá cũ (Lv2 100, Lv3 250, Lv4 500, Lv5 1000, R ×1.5) rồi
  bỏ đi *(đề xuất)*. Giữ nguyên vàng, bình, cooldown, tiến độ màn và cờ seed.
- Id không còn tồn tại thì bỏ qua an toàn. Ghi ra file tạm rồi mới thay file chính, giống quy
  tắc save hiện tại.

### 12. Thứ tự triển khai

| Mốc | Công việc | Điều kiện hoàn thành |
|---|---|---|
| 1 | SO dữ liệu + `Inventory`/`Equipment`/`PlayerStats` + save v4 và migrate | Lắp/tháo đổi chỉ số thật; save v3 lên v4 giữ vàng và màn, nhận gậy ánh sáng |
| 2 | `StaffSO` điều khiển `SkillLoadout`, cấp skill theo cấp gậy | Đổi gậy là đổi Q/E/R; cấp gậy 6 cho skill Lv2 |
| 3 | Rương boss + scene `Merchant`, bỏ shop giữa trận/phím B | Thắng boss → rương → thương nhân → màn tiếp; menu vào thương nhân được |
| 4 | Gacha (tỉ lệ, pity, trùng → mảnh) + nâng cấp vàng/mảnh | Mô phỏng 10.000 lượt khớp tỉ lệ ±1%; pity đúng lượt 30; thoát giữa chừng không mất đá |
| 5 | Màn hình trang bị + tab cửa hàng/gacha bằng ô màu/chữ tạm | Mua, quay, lắp, nâng cấp bằng chuột; lý do khóa nút rõ ràng |
| 6 | Tinh linh đi theo, vòng phép tinh thể, art 34 món | Ảnh chụp đủ 4 vòng tinh thể và 3 tinh linh trong Play mode |

### 13. Checklist kiểm tra

- Gacha: tỉ lệ khi mô phỏng, pity ở lượt 30 và về 0 khi ra SSS tự nhiên, thiếu đá thì không
  quay, đồ trùng đổi đúng số mảnh, kill app giữa hiệu ứng không mất/nhân đôi phần thưởng.
- Nâng cấp: chặn ở cấp tối đa theo độ hiếm, mốc 10/20 cần mảnh, thiếu tài nguyên không trừ gì.
- Rương: lần đầu và chơi lại, đồ đã có thành mảnh, thoát game trước khi chạm rương vẫn còn
  phần thưởng.
- Thương nhân: kho đá không làm mới khi vào từ menu, không còn đường mở shop trong trận.
- Gậy: đổi gậy đổi HUD Q/E/R và icon, cấp skill đúng theo mốc, debug F1–F3 không bị lưu.
- Save v3 → v4: vàng hoàn lại đúng, không mất bình hay tiến độ.

## Non-goals

- Không nạp tiền thật, không có cửa hàng premium.
- Không có chỉ số ngẫu nhiên trên đồ: cùng món và cùng cấp thì chỉ số luôn như nhau.
- Chưa làm áo choàng theo hệ, Gậy Băng, tinh linh biết tấn công.
- Không bán, phân rã hay giao dịch trang bị. Không có banner xoay vòng hay sự kiện giới hạn thời gian.
- Không có bảo đảm SR+ cho lượt quay x10, không có soft pity.

## Open questions

1. Ô trống cạnh ô Tinh linh trong wireframe (mục 9) dùng để làm gì? Anh hai chưa quyết.
2. Phân bổ 12 skill cho 3 gậy (mục 3) có đúng ý không? Gậy sét lấy Ngưng Đọng làm R có hợp không?
3. Toàn bộ số *(đề xuất)*: tỉ lệ rương, giá đá, công thức vàng/mảnh, chỉ số từng ô. Sẽ cân
   bằng sau khi chơi thử 3 màn.
4. Sau màn 3 (hết game), map thương nhân có cho chơi lại màn để cày đá không?

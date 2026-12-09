# Kiểm chứng trang bị và gacha

## Unity 6000.6.5f1

| Kiểm tra | Kết quả |
| --- | --- |
| `ProgressionChecks.Run` | Đạt. Danh mục 34 món, pity và x10 qua mốc, migrate v3→v4 không hoàn vàng hai lần, lỗi ghi và retry, rương lần đầu/chơi lại, ID không hợp lệ, giá mốc nâng cấp và cấp tối đa. |
| Phân bố gacha gốc | 10.000 lượt với seed cố định, chưa áp pity. A 59,55%, S 27,92%, SR 10,49%, SSS 2,04%. Mọi bậc lệch dưới 1 điểm phần trăm so với cấu hình. |
| `ProgressionCombatChecks.Run` | Đạt. Kiểm chỉ số, giáp và kháng phép, ba loadout và các mốc cấp skill. |
| `QSkillGameplayChecks.Run`, `ERSkillGameplayChecks.Run`, `SkillHudChecks.Run` | Đạt trên bản sao project. |
| `ERPlayModeSmokeChecks.Run` | Đạt trên bản sao project. Kiểm input debug F2/F3/F4, khiên, đạn linh thú kỹ năng, tia R, dừng thời gian, pause và trả trạng thái. |
| `ProgressionPlayChecks.Run` | Đạt trên scene thật và save cách ly. Vào Merchant từ menu, mua bình/đá/áo, quay x1/x10, lắp áo và nâng gậy qua nút UI, dùng bình trong trận, xem đồ trong pause, mở rương cả ba boss và chơi lại màn 1. Kiểm bốn prefab tinh thể và ba prefab pet. |
| Tệp Unity | Kiểm 34 sprite alpha, 54 asset dữ liệu và prefab, các GUID tham chiếu và scene Merchant trong Build Profile. |

Bài xuyên scene gọi luồng di chuyển/tương tác trong Merchant và rút ngắn giao tranh bằng sát thương kiểm thử. Ca rương và gacha đọc lại file ngay tại điểm gián đoạn. Chưa đo cân bằng bằng ba màn chiến đấu với thao tác và nhịp chơi thông thường, hoặc thử tắt cưỡng bức một bản build đang chạy.

Hiệu ứng gacha được kiểm riêng trong cùng bài Play mode. x1 giữ kín vật phẩm khi phong ấn bắt đầu và tự lật thẻ khi cửa hàng đang dừng thời gian. x10 hiện thẻ theo thứ tự, có SSS từ fixture pity và cho hiện ngay đủ mười món mà không trừ đá lần nữa.

## Giá trị triển khai thử

- Đồ A/S có giá 100/250 vàng. Tồn đá ban đầu là 5, làm mới khi thắng boss. Gậy dùng hệ số chỉ số ×2,2.
- Save v3 coi các màn đã qua là lượt chơi lại. Nếu còn rương đang chờ, menu ưu tiên hiện kết quả rương đã lưu. Sau màn 3, cổng Merchant cho chọn lại các màn đã mở khóa.
- Đạn của các pattern mặc định thuộc loại Magic, còn va chạm thân quái thuộc Physical. Giáp và kháng phép áp dụng theo loại hit, với kết quả làm tròn về HP nguyên.

## Art

Hai bảng sprite được tạo bằng ImageGen tích hợp, cắt theo ô và import vào [thư mục Equipment](../../../Assets/_Game/Art/Sprites/Equipment). Vòng tinh thể được vẽ bằng hình học. [Sprite thương nhân](../../../Assets/_Game/Art/Sprites/UI/merchant_witch_v1.png) cũng được tạo bằng ImageGen tích hợp.

[Bảng xem trước 34 vật phẩm và 4 vòng tinh thể](equipment-sheet.png)

Ảnh render từ Play mode

- [Phong ấn gacha](gacha-animation.png), [hiệu ứng lật thẻ](gacha-reveal.png), [kết quả x1](gacha-x1.png) và [kết quả x10](gacha-x10.png)
- [Map Merchant](merchant-map.png), [màn hình trang bị](merchant-equipment.png) và [bảng nhận rương](boss-chest.png)
- [Vòng A và Mèo ánh sáng](item_crystal_a-pet_light_cat.png)
- [Vòng S và Cú sấm sét](item_crystal_s-pet_thunder_owl.png)
- [Vòng SR và Chim băng giá](item_crystal_sr-pet_frost_bird.png)
- [Vòng SSS và Mèo ánh sáng](item_crystal_sss-pet_light_cat.png)

Prompt bảng trang bị

> Original sprite sheet for Unity, transparent background. Exactly 4 columns and 7 rows with 28 isolated witch equipment sprites, perfectly centered in each equal cell, no overlaps. Column palettes bronze, silver, amethyst, gold. Rows exactly: flowing cloak, peaked witch hat, rectangular arcane talisman, a single elegant glove, ornate circular accessory brooch, winged ankle boot, faceted glowing crystal. Use original dark fairytale anime game aesthetic with readable silhouettes and hand-painted but crisp collectible item illustration, no typography, no frames, no shadows outside sprites. Large consistent transparent gutters. Portrait aspect ratio 4:7.

Prompt bảng gậy và tinh linh

> Original Unity 2D game sprite sheet with genuinely transparent background. Strict equal 4 columns and 2 rows, separate objects at cell centers, generous transparent gutters. Top row left to right: a witch wand with luminous white golden star, a witch wand with violet lightning, a witch wand with ember red flame, an ornate wood magical treasure chest with old gold hinges. Bottom row left to right: cute floating cream white kitten with gold celestial magic, compact violet thunder owl with spread wings, icy blue frost bird with crystalline wings, a single faceted teal spell stone. All readable dark fairytale anime hand-painted silhouettes, side/three-quarter view, fit each cell without crossing gutters. No text, no frames, no scenery.

Prompt thương nhân dùng phù thủy du hành toàn thân nhìn ba phần tư, tóc bob xanh tro, áo choàng mận, khăn xanh bạc hà, khóa đồng, mũ đỏ sẫm và túi chứa bình/giấy cuộn. Tô bóng cel vẽ tay trên nền trong suốt.

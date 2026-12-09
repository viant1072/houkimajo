# Nhiệm vụ triển khai trang bị, tinh linh và gacha

Xem [kế hoạch](plan.md) và [spec](../docs/spec/item-and-gacha.md). Vai trò dưới đây là phân công theo phần việc. Phạm vi tệp là ước lượng và bỏ qua các tệp `.meta` đi kèm. Mỗi hàng **Nghiệm thu** mô tả việc cần làm và phép kiểm tương ứng.

Ba nhánh dữ liệu/save, gameplay và scene/UI đã bàn giao mã. Bộ art đã import vào Unity. Các ô được đánh dấu khi đã kiểm đủ tiêu chí trên dòng. [Báo cáo Unity](../output/validation/item-and-gacha/README.md) ghi các ca đã chạy và phần còn cần kiểm bằng tay.

## Mốc A — Dữ liệu và save

### T01 — Định nghĩa dữ liệu vật phẩm

**Progression · §1–5, §10 · Phụ thuộc — · M**

**Tệp dự kiến** `EquipmentSO`, `StaffSO`, `PetSO`, `RarityConfigSO` và danh mục ID/slot trong Progression.

- [x] **Nghiệm thu** Tạo gậy, đồ thường và pet thử. Kiểm tra ID duy nhất, slot hợp lệ, max Lv 15/20/25/30 và khung vàng/Lv30 của gậy, pet. Chốt danh sách ID với art.

### T02 — Migrate save v3 lên v4

**Save · §11 · Phụ thuộc T01 · M**

**Tệp dự kiến** `SaveSystem.cs`, dữ liệu save v4, bộ chuyển đổi và fixture Editor.

- [x] **Nghiệm thu** Kiểm tra save sạch, v3 có Q/E/R nhiều cấp và dữ liệu v3 thiếu ID. Gậy Ánh Sáng Lv1 được sở hữu và lắp, hoàn vàng lũy kế đúng một lần, giữ bình/cooldown/seed/tiến độ; nạp lại từ đĩa không hoàn lần hai. Áp chính sách thưởng lần đầu đã chốt.

### T03 — Chốt giao dịch sau khi ghi file

**Save · §6–7, §11 · Phụ thuộc T02 · S/M**

**Tệp dự kiến** `SaveSystem.cs`, điểm thực thi giao dịch Progression và kiểm tra lưu.

- [x] **Nghiệm thu** Giả lập lỗi ghi hoặc thay file và kiểm tra dữ liệu động lẫn file giữ trạng thái trước giao dịch. Retry thành công công bố đúng một lần. Dùng lại cơ chế file tạm, giữ tương thích các điểm lưu đang dùng.

### T04 — Nhận và lắp vật phẩm

**Progression · §2, §5, §9–10 · Phụ thuộc T03 · M**

**Tệp dự kiến** `Inventory`, `Equipment`, quy tắc nguồn nhận và kiểm tra Editor.

- [ ] **Nghiệm thu** Dùng đồ thử để nhận mới, nhận trùng thành đúng mảnh, lắp đúng ô và nạp lại file. Thử item ID không tồn tại, đồ chưa sở hữu, sai slot, tháo gậy và lệnh chỉnh đồ từ trận. Không có thay đổi tài nguyên ở các ca bị chặn.

**Checkpoint A sau T04**

- [ ] Compile và chạy fixture save trong thư mục cách ly. Vào được màn với save v3 đã migrate và save mới.

## Mốc B — Loadout và gameplay

### T05 — Áp chỉ số HP và MP

**Gameplay · §2, §4, §10 · Phụ thuộc T04 · M**

**Tệp dự kiến** `PlayerStats`, `PlayerBaseStatsSO`, `PlayerHealth.cs`, `PlayerMana.cs` và cấu hình base.

- [ ] **Nghiệm thu** Lắp áo/mũ hoặc pet thử, kiểm tra HP/MP tối đa và hồi MP trong Play mode. Snapshot dùng công thức của spec, phát `OnStatsChanged` khi dữ liệu đổi. So với base trên loadout rỗng để kiểm hành vi cũ.

### T06 — Áp giáp và kháng phép

**Gameplay · §2 · Phụ thuộc T05 · M**

**Tệp dự kiến** `PlayerHealth.cs`, đường va chạm đạn và quái, khai báo loại hit, kiểm tra gameplay.

- [ ] **Nghiệm thu** So sánh hit thường và Magic với cùng chỉ số. Magic cộng kháng phép, mọi hit áp giáp, tổng giảm tối đa 60% và tối thiểu 1 HP cho hit gây sát thương. Kiểm shield, bất tử và va chạm không chuyển loại.

### T07 — Áp chỉ số bắn, di chuyển và nhặt đồ

**Gameplay · §2, §4 · Phụ thuộc T05 · M**

**Tệp dự kiến** `PlayerShooting.cs`, `PlayerController.cs`, `GrazeDetector.cs`, `Pickup.cs` và `PickupPool.cs` nếu cần truyền tham chiếu.

- [ ] **Nghiệm thu** Đo sát thương đạn, nhịp bắn, tốc độ bay, vùng graze và bán kính hút vàng trước/sau khi lắp. Kiểm focus, dash, một lần graze mỗi viên và vàng lấy lại từ pool.

**Checkpoint B1 sau T07**

- [ ] Compile, kiểm chart chỉ số cơ bản trong Play mode và xác nhận HUD máu/mana theo giá trị runtime.

### T08 — Áp chỉ số kỹ năng và tích năng lượng R

**Gameplay · §2, §4, §10 · Phụ thuộc T05 · M**

**Tệp dự kiến** `SkillCaster.cs`, `SkillContext.cs`, đường sát thương skill và kiểm tra Editor.

- [ ] **Nghiệm thu** Kiểm sát thương skill, cooldown/charge và tích R từ đánh trúng/graze. R không tự nạp từ sát thương của chính nó. Đọc modifier từ snapshot, kiểm các skill có đường gây sát thương khác nhau.

### T09 — Áp Q/E/R từ gậy

**Gameplay · §3, §9 · Phụ thuộc T04, T08 · M**

**Tệp dự kiến** `SkillLoadout.cs`, `SkillCaster.cs`, phần khởi tạo loadout và bộ cấu hình ba gậy.

- [ ] **Nghiệm thu** Kiểm đúng ba skill/icon của mỗi gậy, các mốc Lv1/6/12/18/24, Lv25–30 chỉ tăng sát thương đạn và R về 0 ở đầu màn. F1–F3 vẫn ghi đè tạm trong Editor, F4/F5 giữ vai trò debug và không ghi save.

### T10 — Tách bình HP khỏi shop trận

**Gameplay · §3, §8 · Phụ thuộc T09 · M**

**Tệp dự kiến** `ShopController.cs`, `HpPotionInventory.cs`, điểm input bình và điểm lưu trận. T13 xử lý wiring scene/builder.

- [ ] **Nghiệm thu** Phím 1 và numpad 1 dùng bình trong trận, pause không kích hoạt bình. Test dùng bình, lưu, nạp lại và hết cooldown. Kiểm theo chính sách seed đã chốt và xác nhận mua cấp skill không xuất hiện trong luồng mới.

**Checkpoint B2 sau T10**

- [ ] Chạy các kiểm tra Q, E/R, skill HUD và Play mode với từng gậy. Dùng bình từ save cũ.

## Mốc C — Rương và thương nhân

### T11 — Chốt phần thưởng khi boss chết

**Progression · §6–7, §11 · Phụ thuộc T03, T04 · M**

**Tệp dự kiến** `ChestSO`, logic thưởng, dữ liệu rương đang chờ, điểm ghi tiến độ và fixture Editor.

- [x] **Nghiệm thu** Test ba bảng thưởng lần đầu, chơi lại chia ba và làm tròn xuống, nhóm đồ được phép, đồ trùng và refresh đá sau thắng boss. Kết quả chờ ghi cùng phần thưởng/tiến độ, phát lại thao tác xác nhận hoặc nạp lại file không cộng thêm.

### T12 — Dựng scene Merchant

**Scene / UI · §8 · Phụ thuộc T04 · M**

**Tệp dự kiến** `Merchant.unity`, điều khiển NPC, khung panel ba tab và `EditorBuildSettings.asset`.

- [ ] **Nghiệm thu** Scene chạy trong Play mode và có trong Build Profile. Nhân vật bay tự do, đứng xa nhấn F không mở, đứng gần mở đúng panel, Escape đóng một lớp và trả điều khiển. Có khung cổng ra cho T14.

### T13 — Nối boss với rương trong trận

**Gameplay / Scene · §7–8 · Phụ thuộc T10–T12 · Hai lượt M**

**Tệp dự kiến** lượt runtime gồm `StageDirector.cs`, `StageSO.cs`, trigger rương, panel và UI kết màn. Lượt wiring gồm scene trận, asset ba stage, builder shop/stage và kiểm tra Editor còn tham chiếu shop cũ. Chia lượt wiring theo scene, cấu hình stage và kiểm tra để mỗi lần sửa tập trung.

- [ ] **Nghiệm thu runtime** Boss chết tại đâu rương xuất hiện tại đó. Dừng nguy cơ giao tranh, giữ thoại màn 1, chạm rương mở panel có pause và **Nhận**. Thử lỗi lưu ngay sau boss chết, nhấn Nhận lặp và boss chết cùng frame người chơi nhận hit.
- [ ] **Nghiệm thu wiring** Đánh boss trên từng cấu hình stage, không cộng thêm `clearGold`. Đầu màn, giữa wave và phím B đều không mở shop. Chạy lại builder/kiểm tra phù hợp để xác nhận shop cũ không bị dựng lại.

**Checkpoint C1 sau T13**

- [ ] Chơi qua boss màn 1 và chạm rương. Dừng app trước khi chạm rồi kiểm file ghi đúng một lần. Kiểm bình và vàng trận.

### T14 — Nối điều hướng Merchant

**Scene / UI · §7–8 · Phụ thuộc T11–T13 · M**

**Tệp dự kiến** `SceneFlow.cs`, `MainMenuUI.cs`, controller cổng, đường khôi phục rương và wiring menu.

- [x] **Nghiệm thu** Vào Merchant từ nút menu và **Nhận** rương, đi màn kế hoặc màn đã mở khóa theo chính sách sau màn 3, về menu và nạp lại. **Chơi tiếp** xử lý rương đang chờ theo quyết định đã chốt. Kiểm save khi rời map và time scale sau mỗi chuyển scene.

## Mốc D — Mua, quay và nâng cấp

### T15 — Mua đồ và đá phép

**Progression / UI · §5–6, §8 · Phụ thuộc T03, T04, T12, T14 · M**

**Tệp dự kiến** dịch vụ cửa hàng, cấu hình danh mục, tab Cửa hàng và fixture.

- [ ] **Nghiệm thu** Mua bình, A/S và đá bằng vàng qua UI tạm. Đồ trùng đổi mảnh. Test giá/tồn kho theo config, hết tồn, thiếu vàng, mở lại game và vào từ menu nhiều lần. Tồn đá chỉ làm mới khi thắng boss, thử lỗi ghi sau lệnh mua.

### T16 — Quay gacha và hiển thị kết quả

**Progression / UI · §1, §5–6 · Phụ thuộc T03, T04, T12 · Hai lượt M**

**Tệp dự kiến** lượt nghiệp vụ gồm `GachaConfigSO`, logic chọn theo bậc/nhóm và fixture. Lượt UI gồm tab Gacha và panel kết quả.

- [ ] **Nghiệm thu nghiệp vụ** Mô phỏng 10.000 lượt chưa áp pity theo sai số trong kế hoạch. Kiểm các nhóm hợp lệ, lượt thứ 30, SSS tự nhiên reset pity, x10 qua mốc pity, đồ trùng, thiếu đá và rollback khi ghi lỗi.
- [ ] **Nghiệm thu UI** Quay x1/x10, chỉ bắt đầu hiệu ứng sau khi lưu. Đóng app khi đang mở kết quả rồi kiểm tài nguyên, pity và vật phẩm sau khi tải lại.

**Checkpoint D1 sau T16**

- [ ] Vào Merchant từ menu và từ boss, dùng vàng mua đá rồi quay. Nạp lại file để đối chiếu vàng, đá, pity và mảnh.

### T17 — Nâng cấp vật phẩm

**Progression · §4–5, §10 · Phụ thuộc T03–T05 · S/M**

**Tệp dự kiến** nghiệp vụ nâng cấp, cấu hình chi phí và fixture Editor.

- [ ] **Nghiệm thu** Kiểm báo giá và kết quả cho 10→11, 20→21, max Lv theo bậc, thiếu vàng, thiếu mảnh và lỗi ghi. Thử nâng đồ đang lắp để kiểm chỉ số cập nhật, nâng gậy Lv5→6 để kiểm cấp skill.

### T18 — Màn hình trang bị dùng chung

**UI · §9 · Phụ thuộc T04, T05, T09, T12, T15–T17 · Hai lượt M**

**Tệp dự kiến** lượt view gồm bố cục, item cell, avatar/slot và bảng chi tiết. Lượt tích hợp gồm `PauseInventoryUI.cs`, tab Merchant và presenter.

- [ ] **Nghiệm thu bố cục** Kiểm ba cột, năm chỉ số chính từ `PlayerStats`, chỉ số phụ khác 0, avatar động, tám ô, pet, ô trống và Q/E/R +n. Ba bộ lọc hoạt động và lưới cuộn dọc năm cột có cấp, khung.
- [ ] **Nghiệm thu tương tác** Kiểm xem trước thay đổi chỉ số, giá, mảnh, lý do khóa và lắp/tháo/nâng cấp bằng chuột ở Merchant. Pause chỉ xem; thử cả nút lẫn gọi trực tiếp lệnh chỉnh đồ trong trận.

**Checkpoint D2 sau T18**

- [x] Chạy vòng thắng → mở rương → mua/quay → lắp/nâng → chọn màn. Mở pause trong trận và đối chiếu chỉ số với loadout vừa lưu.

## Mốc E — Visual, dữ liệu và cân bằng

### T19 — Hoàn thiện bộ tinh thể

**Art · §2 · Phụ thuộc T01 · Bốn lượt S**

**Tệp dự kiến** bốn cặp icon/visual theo bậc, import settings và tham chiếu Unity.

- [x] **Nghiệm thu** Có đủ icon và art vòng phép đồng, bạc rune, tím hai vòng, vàng lục giác. Kiểm vùng cắt, pivot và GUID từng asset trong Unity.

### T20 — Hoàn thiện trang bị thường và gậy

**Art · §2–3 · Phụ thuộc T01 · Mỗi ô một lượt M**

**Tệp dự kiến** sprite/icon và asset dữ liệu của sáu ô thường còn lại theo từng nhóm bốn bậc, ba gậy theo từng sản phẩm.

- [x] **Nghiệm thu** Đủ 24 đồ ở sáu ô, cộng ba gậy. Kết hợp T19 thành 28 đồ theo bậc và ba gậy. Kiểm icon, khung, ID cũ và liên kết Q/E/R trong Unity.

### T21 — Hoàn thiện ba tinh linh

**Art · §4 · Phụ thuộc T01 · Mỗi pet một lượt S/M**

**Tệp dự kiến** icon, prefab và asset dữ liệu của Mèo ánh sáng, Cú sấm sét, Chim băng giá.

- [x] **Nghiệm thu** Ba icon và ba prefab visual hợp lệ, khung vàng. Nhóm SSS đủ 13 món khi kết hợp với T19/T20.

### T22 — Gắn vòng phép tinh thể

**Scene / UI · §2 · Phụ thuộc T04, T19 · M**

**Tệp dự kiến** component visual, prefab/child renderer và cấu hình vòng.

- [ ] **Nghiệm thu** Gắn đúng một visual dưới sprite Player với bốn kiểu theo bậc. Chụp đủ bốn kiểu trong Play mode, thử tháo/lắp và đổi scene, kiểm collider và chuyển động nhân vật.

### T23 — Gắn tinh linh và HUD

**Scene / UI · §4 · Phụ thuộc T04, T05, T21 · M**

**Tệp dự kiến** prefab/visual follower, binding Player, ô icon HUD và prefab HUD.

- [ ] **Nghiệm thu** Ba pet bay theo có độ trễ và cộng đúng chỉ số. Tháo và đổi pet cập nhật icon HUD, visual và snapshot. Kiểm pet không tấn công, chụp ảnh từng pet trong Play mode.

### T24 — Kiểm danh mục và cấu hình phát hành

**Art / QA · §1–8, §10 · Phụ thuộc T14–T16, T19–T23 · S/M**

**Tệp dự kiến** danh mục SO, cấu hình nhóm rương/shop/gacha và kiểm tra tham chiếu Unity.

- [x] **Nghiệm thu** Tổng 34 ID duy nhất, mỗi ô thường đủ bốn bậc, nhóm gacha 7/7/7/13. Shop chỉ có bình, đá và trang bị A/S, rương giới hạn đúng nhóm stage. Kiểm Build Profile và lỗi tham chiếu/Console.

### T25 — Chơi thử ba màn và chốt cân bằng

**QA · §12–13 · Phụ thuộc T18, T24 · Mỗi kịch bản một lượt**

**Tệp dự kiến** fixture Editor, save cách ly, ảnh và kết quả validation trong `output/`.

- [ ] **Nghiệm thu vòng chơi** Chơi đủ ba màn, có một lượt chơi lại, vào Merchant từ menu, mua bình rồi dùng giữa trận, đổi gậy và kiểm chuyển màn cuối. Ghi số vàng/đá tích lũy và số lần nâng/quay thực tế để cân chỉnh các số đề xuất.
- [ ] **Nghiệm thu hồi quy** Chạy save v3→v4, lỗi ghi, thoát trước khi chạm rương và giữa hiệu ứng gacha. Chạy các kiểm tra skill/HUD, lưu ảnh bốn vòng và ba pet, ghi kết quả thử và phần còn giới hạn.

**Checkpoint E sau T25**

- [ ] Vòng chơi hoàn thành trên Unity 6000.6.5f1. Save sạch và save migrate đều đi hết luồng. Chính sách chơi lại sau màn 3 đã được kiểm theo quyết định của anh hai.

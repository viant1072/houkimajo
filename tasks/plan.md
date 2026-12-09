# Kế hoạch triển khai trang bị, tinh linh và gacha

Nguồn yêu cầu là [spec trang bị và gacha](../docs/spec/item-and-gacha.md). [Danh sách công việc](todo.md) có vai trò phụ trách, phụ thuộc và cách nghiệm thu từng nhiệm vụ.

## Mục tiêu

Hoàn thành vòng lặp **thắng boss → mở rương → vào thương nhân → mua, quay và nâng cấp → chọn màn**. Gậy quyết định bộ Q/E/R. Trang bị và tinh linh thay đổi chỉ số thật của nhân vật. Người chơi có thể xem đồ trong pause và chỉnh đồ ở thương nhân.

## Điểm tích hợp trong Unity

| Hiện trạng đã đối chiếu | Hướng triển khai |
| --- | --- |
| [SaveSystem](../Assets/_Game/Scripts/Systems/SaveSystem.cs) dùng JSON v3, file tạm và `File.Replace`. Cache được gán trước khi ghi thành công. | Giữ cơ chế thay file. Với migration và các giao dịch kinh tế, chuẩn bị trạng thái ứng viên, ghi thành công rồi mới công bố cache, cập nhật runtime và phát sự kiện. |
| [ShopController](../Assets/_Game/Scripts/Progression/ShopController.cs) giữ vàng seed, bình HP, input B/1 và cấp skill đã mua. | Tách vòng đời bình HP khỏi shop. Giữ dữ liệu bình, cooldown và cờ seed. Bỏ luồng mua cấp skill khi chuyển sang gậy. Cập nhật builder và kiểm tra Editor đang gọi shop cũ. |
| [StageDirector](../Assets/_Game/Scripts/Systems/StageDirector.cs) đã nhận `BossHealth.OnDefeated`, cộng `clearGold`, chờ rồi tự đổi màn. Cả ba màn dùng scene `Stage01`. | Dùng sự kiện boss chết để chốt phần thưởng theo `StageSO.id`, dừng phần chiến đấu và chờ mở rương. Thay thưởng `clearGold` bằng cấu hình rương. Đăng ký scene `Merchant` và điều hướng qua [SceneFlow](../Assets/_Game/Scripts/Systems/SceneFlow.cs). |
| Chỉ số đang rải ở các component. [PlayerHealth](../Assets/_Game/Scripts/Player/PlayerHealth.cs) nhận `TakeHit()` với sát thương cố định. | Lấy chỉ số gốc từ cấu hình hiện tại. Bổ sung loại sát thương cho đường nhận hit, giữ hành vi mặc định của đường gọi cũ. Gắn `PlayerStats` vào cả gameplay lẫn bảng thông số. |
| [PauseInventoryUI](../Assets/_Game/Scripts/UI/PauseInventoryUI.cs) đã có khung trang bị, túi đồ, preview nhân vật và các ô skill. | Dùng chung màn hình chi tiết trang bị cho pause và thương nhân. Quyền thao tác được kiểm tra ở tầng nghiệp vụ. |

## Luồng dữ liệu và thứ tự triển khai

1. **Nền tảng** ([T01–T04](todo.md#t01--định-nghĩa-dữ-liệu-vật-phẩm)). Định nghĩa ID, danh mục, save v4 và điểm ghi chung. Dùng vật phẩm thử để kiểm chứng nhận trùng, lắp/tháo và nạp lại tiến trình.
2. **Vào trận với loadout mới** ([T05–T10](todo.md#t05--áp-chỉ-số-hp-và-mp)). Cắm từng nhóm chỉ số vào runtime, chuyển Q/E/R sang gậy và tách bình HP khỏi shop trong trận.
3. **Thắng boss và sang thương nhân** ([T11–T14](todo.md#t11--chốt-phần-thưởng-khi-boss-chết)). Làm đường giao dịch rương và luồng khôi phục trước hiệu ứng. Sau đó nối rương, thương nhân, menu và cổng màn.
4. **Hoàn thành giao dịch ở thương nhân** ([T15–T18](todo.md#t15--mua-đồ-và-đá-phép)). Mua, quay và nâng cấp chạy được với UI tạm. Nối màn hình trang bị một lần cho cả thương nhân lẫn pause.
5. **Hoàn thiện nội dung và Play mode** ([T19–T25](todo.md#t19--hoàn-thiện-bộ-tinh-thể)). Thay art thử, gắn visual và chạy vòng chơi đủ ba màn.

## Phân công theo vai trò

| Vai trò | Phần việc chính | Có thể làm song song |
| --- | --- | --- |
| Progression / Save | T01–T04, T11, T15–T17. Sở hữu schema, migration và quy tắc vàng/đá/mảnh. | Chốt API với Gameplay và UI sau T04. Rương, gacha và shop có thể làm theo từng giao dịch khi API đã ổn định. |
| Gameplay | T05–T10, phối hợp T13. Sở hữu chỉ số runtime, sát thương, gậy và bình HP. | T05/T06/T07 có thể chia theo component sau khi thống nhất snapshot chỉ số. Xếp T08/T09 tuần tự vì cùng sửa `SkillCaster`. |
| Scene / UI | T12–T14, T18, T22–T23. Sở hữu điều hướng, prefab giao diện và chỗ gắn visual. | Có thể dựng Merchant và chuẩn bị view bằng dữ liệu thử trong khi Progression làm giao dịch. Một lượt tích hợp chịu trách nhiệm cho mỗi scene/prefab dùng chung. |
| Art / QA | T19–T21, T24–T25. Chốt danh mục và bàn giao asset, sau đó kiểm tra xuyên màn với fixture save riêng. | Art bắt đầu khi ID, ô và khung đã chốt ở T01. QA có thể chuẩn bị fixture v3 và ca lỗi ghi từ T02. |

## Quyết định kỹ thuật đề xuất

- **Giao dịch rương.** Khi boss chết, lưu cùng lúc phần thưởng, tiến độ, lần nhận đầu theo stage và kho đá được làm mới. Lưu thêm bản kết quả rương đang chờ xác nhận để hiển thị lại sau khi thoát. Chạm rương và bấm **Nhận** chỉ xác nhận đã xem rồi chuyển scene. Đề xuất để **Chơi tiếp** ưu tiên khôi phục bảng rương trước luồng chọn màn. Nút Thương nhân cũng cần xử lý trạng thái chờ theo cùng quy tắc.
- **Tương thích save.** Dùng ID skill và mức cao nhất hợp lệ của từng ID để hoàn vàng lũy kế, theo giá cũ và hệ số R trong spec. Ghi cùng lần với việc cấp Gậy Ánh Sáng Lv1 và đặt version 4. Đề xuất coi stage đã qua trên v3 là đã nhận thưởng lần đầu khi migrate, nhằm áp đúng quy tắc chơi lại. Stage chưa qua dùng thưởng lần đầu.
- **Kiểm tra gacha.** Tách kiểm chứng 10.000 lượt của phân bố gốc (tắt pity, seed cố định, sai số tối đa 1 điểm phần trăm mỗi bậc) khỏi bài kiểm tra pity và phân bố thực tế khi bật pity. Pity chủ động làm tăng tần suất SSS. `x10` áp dụng cùng bộ đếm lần lượt qua mười lượt, rồi chốt một lần ghi.
- **Dữ liệu chỉ số.** SO chứa cấu hình, save chứa cấp/mảnh và slot đang lắp. Gameplay dùng snapshot tính lại khi đổi đồ hoặc lên cấp, UI so sánh bằng cùng công thức. Dành nguồn modifier cho thẻ bị động theo spec, còn nội dung và hệ thống thẻ nằm ngoài đợt này.
- **Kiểm chứng.** Dùng Unity 6000.6.5f1, Editor checks có mục tiêu và Play mode với save cách ly. Chạy lại các kiểm tra Q, E/R, HUD bị ảnh hưởng. Kiểm tra lỗi lưu và retry ở tầng dữ liệu, thoát app trong bản chạy riêng, chụp đủ bốn vòng tinh thể và ba tinh linh.

## Chỗ cần chốt trước nhiệm vụ liên quan

| Quyết định | Nhiệm vụ | Phương án dùng để lập kế hoạch |
| --- | --- | --- |
| Rương đang chờ khi mở lại game và quyền nhận thưởng lần đầu của save v3 | T02, T11, T14 | Khôi phục bảng rương qua Chơi tiếp. Stage đã qua từ v3 tính là chơi lại. |
| Nguồn hit nào là Magic và cách làm tròn giảm sát thương | T05 | Rà các đường gọi `TakeHit()` rồi chốt trên config nguồn sát thương. Bảo toàn shield và bất tử, tổng giảm kẹp 60%, hit hợp lệ mất ít nhất 1 HP. |
| Ba bộ Q/E/R và Ngưng Đọng cho gậy Sấm Sét | T09 | Dùng phân bổ trong spec làm cấu hình thử. Ba skill còn lại dành cho Gậy Băng theo spec. |
| Quyền chơi lại sau màn 3 | T14 | Scene Merchant vẫn nhận luồng từ rương cuối. Cổng vào màn sau màn 3 đọc chính sách được chốt, không tạo stage thứ tư. |
| Giá, chỉ số và tỉ lệ có nhãn đề xuất | T15–T17, T25 | Đặt trong SO hoặc cấu hình tập trung, dùng số spec cho lượt QA đầu rồi cân chỉnh sau khi chơi đủ ba màn. |
| Ô cạnh Tinh linh | T18 | Chừa ô trống đúng wireframe. Quyết định công dụng có thể để sau. |

## Rủi ro cần kiểm trong Play mode

- **Boss chết cùng lúc người chơi hết HP hoặc vàng chưa bay tới ví.** Chốt thứ tự thắng/thua, gom vàng trận vào giao dịch đúng một lần và chặn hit sau khi đã xác nhận boss chết. Giữ thoại kết màn 1 và thử chạm rương sớm.
- **File ghi lỗi hoặc app bị đóng.** Thử lỗi thay file, thao tác lặp và chạy lại từ file trên đĩa. Kiểm tra đồng thời vàng, đá, mảnh, tồn kho, pity và tiến độ. Giao dịch thất bại có thể thử lại từ cùng trạng thái gốc.
- **Kinh tế bị tác động bởi shop prototype.** Cờ seed v3 vẫn được migrate. Đề xuất tắt việc phát 10.000 vàng trong luồng normal mới và kiểm tra trên save sạch. Giữ vàng đã tồn tại trong save cũ.
- **Builder cũ khôi phục đường shop giữa trận.** Dùng thay đổi có mục tiêu trên scene đang dùng, rà builder cũ và chuyển các kiểm tra còn phụ thuộc `ShopController`. Kiểm tra scene Merchant trong Build Profiles.

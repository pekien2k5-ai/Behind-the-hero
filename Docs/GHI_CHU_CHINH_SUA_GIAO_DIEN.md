# Ghi chú chỉnh sửa môi trường và menu — Behind the Hero

Cập nhật: **2026-12-04**. Phạm vi bản ghi này là đợt chỉnh sửa mỹ thuật bàn cờ và menu. Thông số dưới đây dùng không gian UI thiết kế 1280×720; Unity co giãn đồng nhất theo kích thước cửa sổ.

## 1. Các thay đổi đã thực hiện

| Đợt | Vấn đề ban đầu | Chỉnh sửa |
|---|---|---|
| Môi trường 5 ải | Các màn có bề mặt và không gian bao quanh tương tự nhau. | Thêm atlas nền/địa hình theo ải; cây/rêu ở Oakhaven, hầm mộ xanh độc, hành lang hư không tím, ngục dung nham đỏ cam và thánh điện xám vàng. Bổ sung hạt không khí, chỉnh camera và đường lưới. |
| Bố cục menu | Menu giữa màn hình nhiều khối đặc, ít chiều sâu. | Nền lối lên thánh điện trong rừng, cụm menu ở trái, ánh đèn và người lữ hành ở phải; chữ kem, lớp tối chuyển sắc và chuyển động nhẹ. |
| Khung trang trí | Title chưa có khung; nút xuất hiện thành ô xám đơn giản. | Thêm khung đồng cổ, góc vát, viền kép, đồng hồ cát và họa tiết kim cương; tách style nút khỏi skin mặc định, khai báo texture cho mọi trạng thái và bỏ scaled background kế thừa. |
| Căn chỉnh title | Chữ căn trái trong khung lớn, phụ đề sát viền dưới. | Căn giữa `BEHIND`, `THE HERO` và phụ đề theo `TitleBounds`. Dùng cỡ `52`/`72` cho title, vùng chữ rộng `480`, lề ngang `28`; nâng phụ đề lên và giữ chữ tên nhóm căn trái ở chân trang. |

## 2. File mã nguồn và tài nguyên

| File | Vai trò / chỉnh sửa |
|---|---|
| `Assets/_Project/Game/MainMenuView.cs` | Nền menu, title/phụ đề, style nút, quản lý texture và font. `DrawTitle()` dùng tọa độ tương đối từ một khung chung để giữ cân đối. |
| `Assets/_Project/Game/MenuFrameArt.cs` | Sinh pixel cho khung title và nút, họa tiết đồng cổ, texture trạng thái thường/hover/nhấn. |
| `Assets/_Project/Game/GameBootstrap.cs` | Gọi lớp menu mới, điều phối nút, co giãn UI đồng nhất, giãn hàng nút thành `52`; khởi tạo môi trường và bố trí camera cho bàn cờ. |
| `Assets/_Project/Game/StageEnvironmentView.cs` | Dựng ảnh nền và hạt không khí riêng từng ải, quản lý tài nguyên hạt. |
| `Assets/_Project/Game/ArtCatalog.cs` | Nạp/cắt atlas môi trường, tile theo chủ đề và nét lưới mảnh. |
| `Assets/Resources/Art/Menu/title_sanctuary.png` | Ảnh nền menu rừng/thánh điện. |
| `Assets/Resources/Art/Environments/board_environments.png` | Atlas nền môi trường `3×2`, chọn 5 ô đầu theo 5 ải. |
| `Assets/Resources/Art/Environments/terrain_atlas.png` | Atlas địa hình theo chủ đề. |
| Các file `.meta` đi kèm mã nguồn, PNG và thư mục mới | Định danh tài nguyên và cấu hình import trong Unity. |

Texture khung/nút được tạo một lần khi khởi tạo style, dùng lại khi vẽ và hủy trong `MainMenuView.Release()`. Nền PNG được nạp bằng `Resources.Load`. `StageCatalog` tiếp tục cung cấp cấu hình bàn cờ.

## 3. Tài liệu đã cập nhật

| Tài liệu | Nội dung bổ sung |
|---|---|
| [README.md](../README.md) | Tóm tắt giao diện, đường dẫn tài nguyên/tài liệu và hướng dẫn chạy Unity 6000.6.12f1 theo `ProjectVersion.txt`. |
| [Báo cáo CV3](BAO_CAO_CV3_NGUYEN_XUAN_LANG.md) | §3.1 môi trường 5 ải; §4.5 menu/title/button; §6.1 kết quả kiểm tra đợt giao diện. |
| [Kiến trúc Unity](KIEN_TRUC_UNITY_BEHIND_THE_HERO.md) | Vai trò các lớp hiển thị mới và bảng tính năng F15/F18. |
| Ghi chú này | Danh sách thay đổi, file liên quan và việc cần kiểm tra khi bàn giao. |

## 4. Kiểm tra và bàn giao

- Đã biên dịch các nguồn Core/Content/Game/UI bằng .NET SDK đi kèm Unity, tham chiếu DLL Unity 6000.6.12f1 và Input System: **0 cảnh báo, 0 lỗi**.
- Đã dựng xem trước hai trạng thái menu: bắt đầu mới và có hành trình tiếp tục, dùng asset cùng bộ sinh khung của mã nguồn.
- Lượt căn chỉnh title không sửa luật chơi và không chạy lại unit test gameplay.
- Cần kiểm tra trực tiếp bản giao diện mới trong Unity Play Mode; ảnh dựng xem trước dùng để đánh giá bố cục.

Checklist trong Unity Editor:

- [ ] Stop → chờ biên dịch xong → Play, kiểm tra title nằm giữa khung và phụ đề cách viền dưới.
- [ ] Xem menu khi chưa có hành trình và khi quay về menu từ một trận đang chơi.
- [ ] Rê chuột/nhấn các nút, kiểm tra viền và chữ ở trạng thái thường, hover, nhấn và khi cửa sổ chức năng đang mở.
- [ ] Đổi Game View sang 16:9 và một cửa sổ rộng hơn, kiểm tra chữ/khung giữ tỷ lệ và nền phủ kín.
- [ ] Mở Chọn ải, Chiêu đã học, Cài đặt, Cốt truyện, Hướng dẫn và Nhóm thực hiện.
- [ ] Vào lần lượt 5 ải, soát cảnh bao quanh, độ rõ của lưới/telegraph và địa hình tương tác.

# Ghi chú chỉnh sửa môi trường và menu — Behind the Hero

Cập nhật: **2026-12-04**. Phạm vi bản ghi này là đợt chỉnh sửa mỹ thuật bàn cờ và menu. Thông số dưới đây dùng không gian UI thiết kế 1280×720; Unity co giãn đồng nhất theo kích thước cửa sổ.

## 1. Các thay đổi đã thực hiện

| Đợt | Vấn đề ban đầu | Chỉnh sửa |
|---|---|---|
| Môi trường 5 ải | Các màn có không gian bao quanh tương tự nhau. | Thêm atlas nền theo ải; cây/rêu ở Oakhaven, hầm mộ xanh độc, hành lang hư không tím, ngục dung nham đỏ cam và thánh điện xám vàng. Bổ sung hạt không khí, chỉnh camera và đường lưới; bộ địa hình dùng lại PNG gốc theo yêu cầu ở §6. |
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
| `Assets/_Project/Game/ArtCatalog.cs` | Nạp/cắt atlas môi trường, nạp tile PNG gốc qua `ResolveTileKey` và nét lưới mảnh. |
| `Assets/Resources/Art/Menu/title_sanctuary.png` | Ảnh nền menu rừng/thánh điện. |
| `Assets/Resources/Art/Environments/board_environments.png` | Atlas nền môi trường `3×2`, chọn 5 ô đầu theo 5 ải. |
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

## 5. Đợt 2 — tân trang các bảng chức năng (2026-12-04)

Các bảng Chọn ải, Credits, Cài đặt, Chiêu đã học, Cốt truyện, Hướng dẫn và Tạm dừng dùng chung `MenuModalView`: tấm nền tối xanh đá, khung đồng cổ góc vát, đồng hồ cát, tiêu đề serif, nút và checkbox cùng tông với sảnh chờ. Lớp tối phía sau phủ toàn bộ cửa sổ, kể cả phần màn hình dư khi giữ tỷ lệ UI.

| Bảng | Thay đổi |
|---|---|
| Chọn ải | Danh sách 5 thẻ bên trái có ảnh môi trường và nhãn Đang chọn. Bên phải là ảnh lớn, chân dung/thông số Boss và mô tả câu đố. Chọn thẻ để xem, bấm **Bắt đầu ải** để vào màn. |
| Credits | Lưới 2×2 cho thành viên, tách vai trò, họ tên, MSSV và phần việc; nhóm tài nguyên tham khảo đặt bên dưới. |
| Cài đặt | Hai nhóm Âm thanh & nhịp chơi / Hiển thị. Slider, lựa chọn tốc độ/độ phân giải và checkbox có style riêng. Nút lưu, nút đóng và ESC cùng lưu/áp dụng qua `SaveSettingsAndClose()`. |
| Chiêu đã học | Thẻ riêng cho chiêu Boss, khắc chế đã thắng và kỹ năng người chơi. Các chiêu chưa giải mã tiếp tục hiển thị `???`. |
| Cốt truyện / Hướng dẫn | Chiều cao thẻ và vùng cuộn được đo bằng `GUIStyle.CalcHeight`, giúp hiển thị đủ đoạn dài và các dòng xuống hàng. |
| Tạm dừng | Dùng khung/nút mới; các lệnh tiếp tục, Rewind, chơi lại, cài đặt và về sảnh chờ giữ cùng vị trí trong nhóm lệnh dọc. |

File liên quan: `Assets/_Project/Game/MenuModalView.cs` và `.meta` mới; bổ sung bộ sinh panel/đồng hồ cát/checkbox trong `MenuFrameArt.cs`; cập nhật các hàm `Draw*Modal`, trạng thái chọn ải và giải phóng tài nguyên trong `GameBootstrap.cs`.

Các skin/texture của bảng được tạo một lần và hủy qua `Release()`. Kiểu nút khai báo cả background thường/hover/nhấn và `scaledBackgrounds`. Skin thanh cuộn được áp dụng trong cặp `BeginScroll` / `EndScroll`, sau đó khôi phục skin trước đó.

Các bảng dùng `CalculateMenuMatrix()` để giữ tỷ lệ, kể cả khi mở từ trận đấu; sau khi vẽ bảng, ma trận hiển thị trận được khôi phục.

![Bản dựng bố cục Chọn ải và Credits](Previews/menu_modals_overview.png)

Ảnh là bản dựng từ asset, bộ sinh khung và tọa độ UI để soát bố cục. Mã đã kiểm tra biên dịch với DLL Unity; cần xác minh trực tiếp trong Play Mode các thao tác chọn ải rồi vào màn, kéo slider, bật/tắt checkbox, cuộn hết nội dung, đóng bằng nút/ESC và trở về bảng Tạm dừng.

## 6. Giữ bộ hình địa hình ban đầu theo yêu cầu (2026-12-04)

- Khôi phục `ArtCatalog.GetTerrainSprite()` về cách nạp tile trước đợt cập nhật môi trường: dùng `ResolveTileKey` và PNG trong `Assets/Resources/Art/Tilesets/`.
- Bật hiển thị tất cả ô sàn trong `GameBootstrap.RefreshTileVisual()`, để mặt bàn cờ dùng bộ hình gốc.
- Gỡ atlas địa hình mới `terrain_atlas.png` cùng `.meta` đã thêm ở đợt trước.
- Cảnh môi trường bao quanh dùng `board_environments.png`; sảnh chờ và các bảng chức năng tiếp tục dùng phần hiển thị mới.

## 7. Tân trang HUD và cửa sổ trong trận (2026-12-04)

`BattleHudView.cs` và `.meta` mới gom bố cục, kiểu chữ, nút lệnh, thanh HP/AP, nhãn trên bản đồ và phép đổi tọa độ HUD/camera. Khung HUD dùng viền góc vát gọn để chừa chỗ cho thông số; popup dùng khung đồng hồ cát của `MenuModalView`.

| Phần | Chỉnh sửa |
|---|---|
| Cột trái | Ba bảng Nhân vật / Lệnh chiến đấu / Thông tin chiến thuật. Tên lệnh và phím tắt có vùng riêng, hiển thị cooldown/đã di chuyển và quyền thao tác từ state. |
| Thanh trên | Tên ải, Boss, HP/mốc Duel 70%, diễn biến ngắn và các lệnh tiện ích. Tùy chọn thanh chuyển ải nhanh vẫn được hỗ trợ. |
| Nhật ký | Dải riêng bên dưới camera, hiển thị 2 sự kiện cuối; cửa sổ nhật ký đọc tối đa 64 sự kiện của ải. |
| Thông tin chiến trận | Mở qua [I], nút Chi tiết hoặc Xem nhật ký. Ba tab Mục tiêu / Địa hình & lệnh / Nhật ký có thẻ tự giãn và thanh cuộn. |
| Nhãn bản đồ | HP mảnh, nhãn hazard/rương/số lượt sàn nứt nhỏ hơn, cắt theo vùng camera để không đè HUD. |
| Duel / kết quả | Dùng bảng, thẻ và nút cùng tông đồng cổ. Chuyển pha fade nhẹ; kết quả có bố cục mới cho thắng/thua và Ending A/B. Chiêu chưa giải mã giữ `???`. |

`GameBootstrap` dùng `BattleHudView.CameraViewport()` và `ScreenToUi()` cho camera, nhãn thế giới và chuột. Vùng camera thiết kế `(300,124,968,492)` được đặt riêng giữa thanh trên và nhật ký. Nền HUD phủ phần ngoài camera để loại bỏ hình cũ còn lại ở mép viewport. Các popup chặn thao tác với bàn cờ qua cờ modal.

`MenuFrameArt.HudPanelPixels()` tạo phiên bản khung gọn cho HUD; `MenuModalView` cung cấp style dùng chung và tùy chọn ẩn nút đóng cho bảng kết quả bắt buộc chọn hành động. Các thay đổi thuộc lớp Game; PNG địa hình gốc và Core/Content được đối chiếu giữ nguyên.

![Bản dựng HUD và cửa sổ thông tin chiến trận](Previews/battle_hud_overview.png)

Kiểm tra: biên dịch Core/Content/Game/UI với DLL Unity 6000.6.12f1, 0 cảnh báo/0 lỗi; kiểm tra tách vùng HUD/bàn cờ và căn khớp camera/chuột trên 8 kích thước màn hình (16:9, 16:10, 4:3 và màn hình rộng). Ảnh là bản dựng bố cục dùng asset gốc và dữ liệu Core; cần kiểm tra trực tiếp trong Unity Play Mode các nút/slider, phím tắt, cửa sổ thông tin, kết quả trận và luồng Duel.

## 8. Hội thoại và dàn cảnh theo cốt truyện — 2026-12-04

GameBootstrap cho phép thao tác hội thoại sau chiến thắng và chỉ hiện bảng kết quả khi đoạn thoại hoàn tất. Rewind xóa phiên thoại đang phát, trở về pha chiến đấu và đặt lại cờ phát đoạn kết của ải. Space/Enter hiện hết chữ rồi mới chuyển câu. Node lựa chọn nhận chuột hoặc phím số sau khi hiện đủ nội dung. Tạm dừng và cửa sổ chức năng chặn cả tiến lời thoại lẫn bỏ qua.

DialogueBoxView dùng khung đồng cổ của MenuModalView, chân dung riêng và chữ 18 px trong không gian UI 1280×720. Chiều cao hộp được đo theo toàn bộ lời thoại và số lựa chọn, có thanh cuộn cho đoạn dài. Vùng nút lựa chọn được bố trí riêng bên dưới nội dung.

DialogueSceneCatalog mô tả địa điểm, nhân vật, tư thế, đạo cụ và hiệu ứng theo từng node. CutsceneController dựng cảnh từ các chỉ dẫn này.

| Đoạn truyện | Dàn cảnh |
|---|---|
| Oakhaven và lời nguyền | Kẻ Lang Thang đi qua tàn tích, sau đó xuất hiện mệt mỏi tại nơi trú chân ven kinh đô. |
| Eosphoros cứu giúp | Hai nhân vật đứng gần nhau, dùng hiệu ứng thánh thuật sẵn có minh họa sự cứu giúp. |
| Hầm mộ và hành lang | Cảnh đồng hành có Eosphoros. Cảnh đối chất chuyển sang Boss của khu vực. |
| Trận Malkor | Cả ba nhân vật xuất hiện. Eosphoros ở vị trí phía sau trong trạng thái kiệt sức. Đoạn chiến thắng cho thấy Malkor gục xuống. |
| Khải hoàn và phản bội | Nền thánh điện hiện có cho phần hào quang công khai, nền mật thất cho cuộc đối chất. |
| Hai kết thúc | Nhánh A kết ở hình ảnh Eosphoros trở lại thánh điện. Nhánh B kết ở Kẻ Lang Thang một mình rời đi. Cảnh cuối tiếp tục làm nền cho bảng kết quả. |

Tài nguyên sử dụng gồm năm nền Duel, nền menu thánh điện, sprite, chân dung, tile đạo cụ và VFX đã có. Đối chiếu SHA-256 cho toàn bộ 318 file Art/Audio ban đầu được dùng để kiểm tra việc bảo toàn tài nguyên.

![Bản dựng xem trước bốn cảnh hội thoại](Previews/dialogue-overview.png)

Ảnh được dựng từ chỉ dẫn cảnh, tài nguyên hiện có và tọa độ giao diện để soát bố cục.

Kiểm chứng trong lượt chỉnh sửa:

- 102/102 test Core/Content đạt, gồm kiểm tra tài nguyên của các node và nhân vật ở các cảnh kết thúc.
- Mã Core/Content/Game/UI và mã PlayMode test biên dịch với DLL Unity 6000.6.12f1, 0 cảnh báo, 0 lỗi.
- Bộ PlayMode hiện có thêm ca kiểm tra thắng → hội thoại → kết quả → Rewind → thắng lại, hai lựa chọn Ending A/B và thao tác khi tạm dừng.
- Lượt chạy PlayMode trên bản sao dự án bị dừng tại dịch vụ BuildReportRestService/HttpListener của Editor trong môi trường kiểm thử. Chưa có kết quả thực thi PlayMode cho lượt này.

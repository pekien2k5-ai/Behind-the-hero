# Behind the Hero · Cảnh gặp nhân vật

Phần hội thoại dùng lại bố cục của commit `5fd3799` (Sửa map lần 2). Nhân vật pixel toàn thân bước vào cảnh. Tên người nói nằm phía trên nhân vật và chân dung nhỏ xuất hiện trong hộp thoại. Khi có lời dẫn, khung hình vẫn giữ một, hai hoặc ba nhân vật theo kịch bản.

## Xem thử trong Unity

Mở **Behind the Hero → 3. Xem thử cảnh hội thoại** ở Edit Mode. Cửa sổ mở tại cuộc gặp Morbida. Chọn màn, chọn mã đoạn và bật **Sau trận** để xem đoạn kết của từng màn. Cửa sổ dùng cùng bộ hiển thị với game và tắt âm thanh khi xem thử.

- Nhấn **Space** hoặc **Enter** để hiện hết chữ rồi chuyển câu. Có thể nhấp vào lời thoại hoặc nút tiếp tục.
- Nhấn **Esc** để tạm dừng và tiếp tục.
- Để thử hai kết thúc, chọn **05 · Phản bội**, bật **Sau trận**, chọn **s5_end_1**. Khi hiện đủ chữ, chọn bằng chuột hoặc phím **1** và **2**. Nút **Bỏ qua đoạn** dừng ở câu hỏi để bạn tự chọn kết thúc.

## Các phông cảnh

| Màn | Đoạn xem thử | Điểm nhận diện |
| --- | --- | --- |
| 1 | `s1_1`, `s1_3` | Ánh đèn nơi trú chân ven kinh đô và tàn tích Oakhaven dưới trời đỏ |
| 2 | `s2_1` | Rễ cây phủ hầm mộ, ánh xanh chiếu vào quan tài và cây dại ven lối đi |
| 3 | `s3_1` | Cầu đá treo qua vực, cổng thành tím và tinh thể ở hai đầu |
| 4 | `s4_1`, `s4_story_end_1` | Ngai Malkor, thác dung nham và hai đài lửa. Sau trận có đủ ba nhân vật |
| 5 | `s5_story_1`, `s5_2`, `ending_b_monologue_1` | Thánh điện, mật thất dưới hầm và con đường rời kinh đô lúc bình minh |

## Cách dựng nền

Bốn tấm phong cảnh có sẵn trong `Assets/Resources/Art/Cinematic` chứa tám địa điểm. `DialogueDirectionCatalog.cs` chọn vùng tranh và điểm lấy khung hình. `EncounterBackdrop.cs` ghép phông xa, ánh sáng và bóng chân. `EncounterFloor.cs` vẽ mặt sân theo phối cảnh ngang, màu ánh sáng và chi tiết hai bên khi chuyển địa điểm.

Ảnh trong thư mục `Art/Backgrounds` được giữ làm dự phòng. Nhân vật và chân dung trong hộp thoại lấy từ các bộ sprite và portrait gốc. Các tranh bán thân của bản thử trước vẫn còn trong dự án và được tách khỏi phần hiển thị hội thoại.

## Ảnh chụp từ Unity Play Mode

### Nơi trú chân ven kinh đô · Lời mời của Eosphoros

![Nơi trú chân ven kinh đô · Lời mời của Eosphoros](Previews/encounter-refuge.png)

### Tàn tích Oakhaven · Đao Phủ Tro Tàn

![Tàn tích Oakhaven · Đao Phủ Tro Tàn](Previews/encounter-oakhaven.png)

### Hầm Mộ Độc Khí · Vu Nữ Morbida

![Hầm Mộ Độc Khí · Vu Nữ Morbida](Previews/encounter-morbida.png)

### Hành Lang Hư Không · Kỵ Sĩ Hư Không

![Hành Lang Hư Không · Kỵ Sĩ Hư Không](Previews/encounter-void.png)

### Vương tọa Hỏa Ngục · Quỷ Vương Malkor

![Vương tọa Hỏa Ngục · Quỷ Vương Malkor](Previews/encounter-malkor.png)

### Thánh điện · Lễ khải hoàn

![Thánh điện · Lễ khải hoàn](Previews/encounter-sanctuary.png)

### Mật thất · Eosphoros Sa Ngã

![Mật thất · Eosphoros Sa Ngã](Previews/encounter-chamber.png)

### Ngoài kinh đô · Kết thúc B

![Ngoài kinh đô · Kết thúc B](Previews/encounter-dawn.png)

# Behind the Hero

Game chiến thuật theo lượt (turn-based tactics) 1v1 kết hợp giải đố không gian (spatial grid puzzle), làm bằng Unity 2D — đồ án Nhóm 10, lớp 65CNTT.

Người chơi điều khiển **Wanderer (Kẻ Lang Thang)** qua 5 ải, mỗi ải đối đầu một Boss với cơ chế giải đố địa hình riêng ở **Phase 1 (Bàn cờ)** và bước vào màn đấu chiêu trực diện **Phase 2 (Duel Mode)** khi máu Boss xuống dưới 70%, kết hợp cơ chế **Tua ngược thời gian (Rewind)** khi gục ngã và **2 nhánh kết thúc (Ending A / Ending B)** ở cuối Ải 5.

**Cập nhật giao diện 2026-12-04:** môi trường riêng cho 5 ải, menu thánh điện trong rừng, khung đồng cổ cho tiêu đề/nút và tiêu đề căn giữa khung. Chi tiết file đã sửa và kiểm tra: [ghi chú giao diện](Docs/GHI_CHU_CHINH_SUA_GIAO_DIEN.md).

Các bảng Chọn ải, Credits, Cài đặt, Chiêu đã học, Cốt truyện, Hướng dẫn và Tạm dừng đã dùng chung khung/nút đồng cổ (`MenuModalView`). Chọn ải có ảnh xem trước, Credits chia thẻ thành viên, nội dung dài tự giãn chiều cao và cuộn. Xem [ghi chú đợt 2](Docs/GHI_CHU_CHINH_SUA_GIAO_DIEN.md#5-đợt-2--tân-trang-các-bảng-chức-năng-2026-12-04).

HUD trong trận dùng `BattleHudView`: ba bảng thông tin bên trái, thanh Boss và nhật ký riêng ngoài vùng bàn cờ. **[I] Thông tin chiến trận** mở mục tiêu, mô tả địa hình/lệnh và lịch sử chiến đấu. Bộ hình địa hình gốc tiếp tục được sử dụng.

## Trạng thái

| Phần | Trạng thái |
|---|---|
| **Core (`BTH.Core`)** — luật chơi (C# thuần, không dùng `UnityEngine`) | Có bộ unit test chạy bằng `dotnet test` và Unity EditMode. Xem kết quả thực tế trong lần chạy test tương ứng. |
| **Content (`BTH.Content`)** — đơn vị, chiêu, AI, 8 địa hình, 5 màn, 5 Duel, thoại 3 hồi | ✅ 9 unit, 25 chiêu + behaviour (đã thống nhất `blade-guard`), 8 brain (hỗ trợ LOS & bảo toàn địa hình), 8 địa hình tương tác, 5 màn, 5 Duel cân bằng cả vòng lẻ & chẵn, 10 đồ thị thoại riêng |
| **Unity (`BTH.Game` & `BTH.Editor`)** — Menu, Cutscene, bàn cờ, Spritesheet, VFX, Input, Audio | Đã tích hợp `MainMenuView`, `MenuFrameArt`, `StageEnvironmentView` cùng các lớp hiển thị hiện có. Đợt giao diện mới đã biên dịch thành công; cần xác minh trực tiếp trong Play Mode. |
| **UI (`BTH.UI` & lớp hiển thị `BTH.Game`)** — Menu, HUD, đối thoại, Duel, cài đặt | Menu dùng IMGUI với nền thánh điện, title căn giữa, nút viền góc vát và các trạng thái hover/nhấn. Có bộ `GameFlowPlayModeTests` cho luồng game. |
| **Art & Audio (`Assets/_Project/Art` & `Assets/Resources`)** — Spritesheets, Tileset, VFX, Portraits, BGM/SFX | Bộ địa hình gốc trong `Art/Tilesets`, atlas môi trường cho 5 ải và nền menu `title_sanctuary.png`. Khung menu được dựng thành texture khi khởi tạo. |

## Cấu trúc

```
Assets/
  Resources/
    Art/           # Bộ ảnh PNG đã tách nền nạp tự động ở runtime (Spritesheets, Tilesets, VFX, Portraits, Backgrounds)
      Environments/ # board_environments.png — cảnh môi trường bao quanh bàn cờ từng ải
      Menu/         # title_sanctuary.png — nền menu rừng/thánh điện
    Audio/         # Nhạc nền BGM (forest_theme, boss_theme) và 14 hiệu ứng âm thanh SFX
  _Project/
    Core/          # BTH.Core — luật chơi, C# thuần, không tham chiếu UnityEngine
      Grid/        #   bàn cờ, địa hình, tầm nhìn, hình dạng vùng
      Units/       #   quân, faction, footprint, registry, A*
      Turn/        #   pha lượt, AP, thứ tự hành động
      Actions/     #   request, validator, executor
      Combat/      #   damage, effect, status, element, skill, clash, duel
      Ai/          #   enemy intent, telegraph, boss phase
      Run/         #   rules, stage, snapshot, event bus, session, dialogue
    Content/       # BTH.Content — dữ liệu game + hành vi chiêu/AI/địa hình, không tham chiếu UnityEngine
      Units/       #   9 unit definition (Wanderer, Eosphoros, Imp, Gargoyle, 5 Boss)
      Skills/      #   26 chiêu + behaviour (chữ thập, xuyên giáp, dịch chuyển, hộ kiếm...)
      Brains/      #   8 bộ não AI tất định + TelegraphedZoneEffect + StepTowardsEffect
      Stages/      #   5 màn chơi (8×8, 9×9, 9×9, 10×10, 8×8) & cơ chế câu đố địa hình
      Duels/       #   5 ClashDefinition (Phase 1) + 5 DuelDefinition (Phase 2)
      Dialogues/   #   cốt truyện 3 hồi + thoại trước/sau 5 ải + 2 nhánh Ending A/B
      Terrain/     #   8 loại địa hình (floor, wall, pit, cracked, poison, spike-trap, lava, chest hồi máu)
    Game/          # BTH.Game — lớp hiển thị Unity 2D, điều khiển, hoạt ảnh, VFX, âm thanh, cài đặt
    UI/            # BTH.UI — bảng màu Dark Fantasy & presenter giao diện
    Editor/        # BTH.Editor — cấu hình tự động Pixel Art & menu công cụ Unity Editor
    Art/           # Tài nguyên đồ họa gốc đã xử lý tách nền (Spritesheets, Tilesets, VFX, Portraits, Backgrounds)
  Tests/           # BTH.Core.Tests (EditMode/dotnet) + PlayMode/ (GameFlowPlayModeTests)
Tools/
  CoreTests/       # project dotnet để chạy test nhanh ngoài Unity (~90 ms)
  slice_assets.py  # script Python tách nền & chuẩn hóa Spritesheets, Tileset, VFX, Portraits, Backgrounds
Docs/
  KIEN_TRUC_UNITY_BEHIND_THE_HERO.md   # kiến trúc 4 lớp
  CORE_API_TONG_HOP.md                 # bảng tra class/hàm cho đồng đội
  THIET_KE_PHASE2_DUEL.md              # đặc tả cơ chế Phase 2 Duel Mode
  QUYET_DINH.md                        # các quyết định thiết kế đã chốt
  KE_HOACH_HOAN_THANH_GAME.md          # tiến độ triển khai các pha P0–P6
  BAO_CAO_CV3_NGUYEN_XUAN_LANG.md      # báo cáo chi tiết Spritesheets, Tileset, 5 màn chơi & UI/HUD
  GHI_CHU_CHINH_SUA_GIAO_DIEN.md      # thay đổi môi trường, menu, khung trang trí và kết quả kiểm tra
```

Chi tiết kiến trúc: [Docs/KIEN_TRUC_UNITY_BEHIND_THE_HERO.md](Docs/KIEN_TRUC_UNITY_BEHIND_THE_HERO.md).
Tra nhanh API: [Docs/CORE_API_TONG_HOP.md](Docs/CORE_API_TONG_HOP.md).
Báo cáo Đồ họa, 5 Màn chơi & Giao diện: [Docs/BAO_CAO_CV3_NGUYEN_XUAN_LANG.md](Docs/BAO_CAO_CV3_NGUYEN_XUAN_LANG.md).
Ghi chú chỉnh sửa giao diện: [Docs/GHI_CHU_CHINH_SUA_GIAO_DIEN.md](Docs/GHI_CHU_CHINH_SUA_GIAO_DIEN.md).

## Cách chơi trong Unity Editor

1. Mở project bằng **Unity 6000.6.12f1**, theo `ProjectSettings/ProjectVersion.txt` (mở `Assets/Scenes/SampleScene.unity`).
2. Bấm nút **Play (▶)** ở thanh công cụ phía trên (hoặc vào menu `Behind the Hero > 2. Chạy Game Ngay (Play Mode)`).
3. `GameBootstrap` mở menu chính. Chọn **Bắt đầu hành trình** hoặc **Chọn ải** để vào game; trong trận, lớp này khởi tạo bàn cờ, nhân vật, Boss, âm thanh và HUD:
   - **Phím tắt & Chuột:** `[G]` Di chuyển (`Move`), `[S]` Đánh thường (`Slash`), `[1]` Trảm Tốc (`Swift Slash`), `[2]` Bùng Nổ Hoại Tử (`Necrotic Burst`), `[E]` / `[3]` Bước Nhảy Thời Gian (`Temporal Step`), `[D]` Phòng thủ (`Guard`), `[R]` Tua ngược thời gian (`Rewind`), `[X]` Chơi lại màn (`Reset`), `[Space]` Kết thúc lượt / Tiếp tục hội thoại.

## Chạy test

**Cách 1 — ngoài Unity (nhanh, ~90 ms):**

```powershell
dotnet test Tools/CoreTests/CoreTests.csproj
```

Không có .NET SDK? Dùng bản Unity đang cài:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Data\DotNetSdk\dotnet.exe" test Tools/CoreTests/CoreTests.csproj
```

**Cách 2 — trong Unity:** mở project bằng Unity **6000.6.12f1**, vào `Window > General > Test Runner > EditMode > Run All`. Xem số ca Passed/Failed trong kết quả lần chạy; chuyển sang tab PlayMode để chạy `GameFlowPlayModeTests`.

## Nguyên tắc

- `BTH.Core` **không** được `using UnityEngine` (`noEngineReferences: true` trong asmdef).
- Mọi thay đổi state đi qua `ActionRequest → IActionValidator → IGameActionExecutor`.
- Tất định: RNG có seed, sort luôn có tie-break, snapshot khôi phục được từng trường.
- Thêm chiêu / quái / màn chơi **không sửa Core** — chỉ thêm dữ liệu và behaviour ở lớp Content.
- UI nghe event để vẽ, không tự tính luật.

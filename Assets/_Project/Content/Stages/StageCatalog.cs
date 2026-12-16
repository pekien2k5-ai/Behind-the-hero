using System.Collections.Generic;
using BTH.Content.Duels;
using BTH.Content.Terrain;
using BTH.Content.Units;
using BTH.Core.Grid;
using BTH.Core.Run;

namespace BTH.Content.Stages
{
    /// <summary>
    /// Thiết kế bố cục và cơ chế câu đố của 5 ải màn chơi (CV3 - Level & Puzzle Design).
    /// </summary>
    public static class StageCatalog
    {
        public static StageDefinition CreateStage1()
        {
            var stage = new StageDefinition
            {
                Id = "stage-1",
                DisplayName = "Ải 1: Tàn Tích Oakhaven (8×8)",
                Width = 8,
                Height = 8,
                TurnLimit = 22,
                Player = UnitCatalog.CreateWanderer(),
                PlayerSpawn = new GridCoord(1, 2),
                BossId = UnitCatalog.AshenExecutionerId,
                Clash = DuelCatalog.CreateClashStage1(),
                Duel = DuelCatalog.CreateDuelStage1()
            };

            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreateAshenExecutioner(), new GridCoord(6, 2)));

            // Hai cụm tường đổ so le: vòng dưới ổn định, đường trên có cầu nứt và rương.
            ApplyLayout(stage, 3,
                "........",
                "...C....",
                "O...##..",
                "O..XX#..",
                "..#.....",
                "..#.....",
                ".....^.O",
                "......OO");

            return stage;
        }

        public static StageDefinition CreateStage2()
        {
            var stage = new StageDefinition
            {
                Id = "stage-2",
                DisplayName = "Ải 2: Hầm Mộ Độc Khí (9×9)",
                Width = 9,
                Height = 9,
                TurnLimit = 24,
                Player = UnitCatalog.CreateWanderer(),
                PlayerSpawn = new GridCoord(1, 3),
                BossId = UnitCatalog.PlagueWitchId,
                Clash = DuelCatalog.CreateClashStage2(),
                Duel = DuelCatalog.CreateDuelStage2()
            };

            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreatePlagueWitch(), new GridCoord(7, 3)));

            // Trụ mộ che tầm nhìn; hai vũng độc tạo đường tắt giữa các dải sàn khô.
            // Lối vòng phía bắc vẫn đi được khi cầu nứt phía nam đã sập.
            ApplyLayout(stage, 3,
                ".........",
                "....C....",
                "OO...#...",
                "O..PP#...",
                "...PP....",
                "...#.....",
                "...#XPP..",
                ".....PP.O",
                "........O");

            return stage;
        }

        public static StageDefinition CreateStage3()
        {
            var stage = new StageDefinition
            {
                Id = "stage-3",
                DisplayName = "Ải 3: Hành Lang Hư Không (9×9)",
                Width = 9,
                Height = 9,
                TurnLimit = 24,
                Player = UnitCatalog.CreateWanderer(),
                PlayerSpawn = new GridCoord(1, 4),
                BossId = UnitCatalog.AbyssKnightId,
                Clash = DuelCatalog.CreateClashStage3(),
                Duel = DuelCatalog.CreateDuelStage3()
            };

            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreateAbyssKnight(), new GridCoord(7, 4)));

            // Đường giữa thẳng để đọc tia thương; hai cánh có trụ che và lối vòng qua vực.
            // Cầu nứt ở giữa là đường ngắn, không phải đường duy nhất sang phía Boss.
            ApplyLayout(stage, 4,
                "OO.....OO",
                "OO..C..OO",
                "O..#O...O",
                "...#.....",
                "....X....",
                "......#..",
                "O...O.#.O",
                "OO..^..OO",
                "OO.....OO");

            return stage;
        }

        public static StageDefinition CreateStage4()
        {
            var stage = new StageDefinition
            {
                Id = "stage-4",
                DisplayName = "Ải 4: Đấu Trường Hỏa Ngục (10×10)",
                Width = 10,
                Height = 10,
                TurnLimit = 25,
                Player = UnitCatalog.CreateWanderer(),
                PlayerSpawn = new GridCoord(1, 4),
                BossId = UnitCatalog.DemonKingMalkorId,
                Clash = DuelCatalog.CreateClashStage4(),
                Duel = DuelCatalog.CreateDuelStage4()
            };

            // Boss Malkor chiếm (6,4), (7,4), (6,5), (7,5).
            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreateDemonKingMalkor(), new GridCoord(6, 4)));

            // Nhánh dung nham và tường ngục ở hai cánh; trung tâm rộng cho footprint 2x2.
            ApplyLayout(stage, 3,
                "..........",
                ".VV#.C.VV.",
                "..V#V..V..",
                "....X.....",
                "O........O",
                "O........O",
                "....X.....",
                "..V#V..V..",
                ".VV#...VV.",
                "..........");

            return stage;
        }

        public static StageDefinition CreateStage5()
        {
            var stage = new StageDefinition
            {
                Id = "stage-5",
                DisplayName = "Ải 5: Mật Thất Thánh Điện (8×8)",
                Width = 8,
                Height = 8,
                TurnLimit = 25,
                Player = UnitCatalog.CreateWanderer(),
                PlayerSpawn = new GridCoord(1, 3),
                BossId = UnitCatalog.FallenEosphorosId,
                Clash = DuelCatalog.CreateClashStage5(),
                Duel = DuelCatalog.CreateDuelStage5()
            };

            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreateFallenEosphoros(), new GridCoord(6, 3)));

            // Bốn cụm trụ đối xứng, nhưng đường lên rương và đường dưới có rủi ro khác nhau.
            ApplyLayout(stage, 3,
                "........",
                "..#CC#..",
                "..#.^#..",
                "O..X...O",
                "O......O",
                "..#.X#..",
                "..#..#..",
                "........");

            return stage;
        }

        // Bản vẽ đọc từ trên xuống; toạ độ gameplay vẫn có gốc dưới-trái.
        // . sàn, # tường/trụ, O vực, X sàn nứt, P độc, V dung nham, ^ chông, C rương.
        private static void ApplyLayout(StageDefinition stage, int collapseTurns, params string[] rows)
        {
            if (rows.Length != stage.Height)
                throw new System.ArgumentException("Số hàng không khớp kích thước màn: " + stage.Id);

            for (int row = 0; row < rows.Length; row++)
            {
                if (rows[row].Length != stage.Width)
                    throw new System.ArgumentException("Số cột không khớp kích thước màn: " + stage.Id);

                for (int x = 0; x < rows[row].Length; x++)
                {
                    TerrainId terrain;
                    switch (rows[row][x])
                    {
                        case '.': continue;
                        case '#': terrain = TerrainId.Wall; break;
                        case 'O': terrain = TerrainId.Pit; break;
                        case 'X': terrain = TerrainId.Cracked; break;
                        case 'P': terrain = TerrainId.Poison; break;
                        case 'V': terrain = TerrainId.Lava; break;
                        case '^': terrain = TerrainCatalog.SpikeTrap; break;
                        case 'C': terrain = TerrainId.Chest; break;
                        default: throw new System.ArgumentException("Ký hiệu địa hình không hợp lệ: " + rows[row][x]);
                    }

                    stage.Terrains.Add(TerrainCatalog.CreateOverride(x, stage.Height - 1 - row, terrain,
                        collapseTurns: terrain == TerrainId.Cracked ? collapseTurns : 0));
                }
            }
        }

        public static IReadOnlyList<StageDefinition> All() => new List<StageDefinition>
        {
            CreateStage1(),
            CreateStage2(),
            CreateStage3(),
            CreateStage4(),
            CreateStage5()
        };

        public static string GetPuzzleDescription(string stageId)
        {
            switch (stageId)
            {
                case "stage-1":
                    return "Câu đố Ải 1: Vòng qua hai cụm tường đổ; cầu Sàn Nứt ở giữa là đường tắt nhưng sập sau tối đa 3 lượt. Rẽ lên lấy rương khi cần hồi máu, né vùng Earth Crack; dùng Swift Slash hoặc Blade Guard trong Duel để làm choáng (Stagger ×2).";
                case "stage-2":
                    return "Câu đố Ải 2: Hai vũng độc (3 HP/lượt) chia cắt các dải sàn khô. Chọn đường ngắn qua độc hoặc vòng phía bắc qua rương; dùng cụm trụ mộ chặn tầm nhìn. Necrotic Ward / Necrotic Burst có thể phản độc ngược lên Vu Nữ trong Duel.";
                case "stage-3":
                    return "Câu đố Ải 3: Đường giữa có cầu nứt, hai cánh có lối vòng qua Vực Thẳm. Đổi hàng hoặc nấp sau cụm trụ để tránh tia Void Spear; dùng Temporal Step vượt hố và khắc chế Boss trong Duel để mở Flanked (×1.5 sát thương).";
                case "stage-4":
                    return "Câu đố Ải 4: Giữ đường xoay quanh Quỷ Vương Malkor 2×2 ở sân giữa; hai cánh có nhánh Dung Nham (4 HP/lượt), tường ngục và sàn nứt. Rương nằm phía bắc; khắc chế bằng Temporal Step trong Duel để tung 3 đòn kết liễu liên hoàn.";
                case "stage-5":
                    return "Câu đố Ải 5: Bốn cụm trụ đối xứng chia hai cánh Thánh Điện; phía bắc có hai rương và bẫy chông, phía nam có lối qua sàn nứt. Né Holy Pillar và tia Thánh Quang, đánh bại Eosphoros trong Duel để mở hai Kết Cục (Ending A / Ending B).";
                default:
                    return string.Empty;
            }
        }
    }
}

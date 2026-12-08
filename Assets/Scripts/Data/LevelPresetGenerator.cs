using System;
using Ottershi.Core;
using UnityEngine;

namespace Ottershi.Data
{
    public static class LevelPresetGenerator
    {
        public const int TotalLevels = 30;

        public static LevelConfigSO[] GenerateAll()
        {
            var levels = new LevelConfigSO[TotalLevels];
            for (int i = 0; i < TotalLevels; i++)
            {
                var config = ScriptableObject.CreateInstance<LevelConfigSO>();
                PopulateLevel(config, i + 1);
                levels[i] = config;
            }

            return levels;
        }

        public static void PopulateLevel(LevelConfigSO target, int levelNumber)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            int lv = Mathf.Clamp(levelNumber, 1, TotalLevels);
            target.name = $"Level_{lv:D2}";

            switch (lv)
            {
                case 1:
                    target.Configure(1, "Ngày Đầu Tiên", 1, true, true, true, 3.0f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        0, 500, 90f, 0.25f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Score > 500 Gold", "Accuracy > 90% (no missed trash)", "Clear 100% defective plates",
                        "Giữ đĩa ngon trên băng chuyền và vuốt đĩa mốc vào Thùng Rác!");
                    break;
                case 2:
                    target.Configure(2, "Giữ Vệ Sinh Quầy", 1, true, true, true, 2.8f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        0, 700, 90f, 0.30f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Score > 700 Gold", "Swipe Miss <= 2 times", "Hygiene >= 90%",
                        "Vuốt trúng Thùng Rác góc phải; ném trượt bị trừ 50 Vệ Sinh.");
                    break;
                case 3:
                    target.Configure(3, "Băng Chuyền Nhịp Ngắt", 1, true, true, true, 2.6f,
                        LanePattern.Stutter, true, false, false, false, false, false, null, 8f, 0f,
                        0, 1000, 90f, 0.32f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Score > 1,000 Gold", "Serve 15 clean plates", "Hygiene >= 90%",
                        "Băng chuyền chạy 2s rồi dừng 0.5s — tranh thủ soi kỹ lỗi khi dừng!");
                    break;
                case 4:
                    target.Configure(4, "Speed Up", 1, true, true, true, 3.0f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 3.0f, 2.5f, 2.2f }, 30f, 0f,
                        0, 1300, 90f, 0.34f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Score > 1,300 Gold", "Trash > 15 defective plates", "Accuracy > 94% with 0 Swipe Miss");
                    break;
                case 5:
                    target.Configure(5, "Đơn Hàng Đầu Tiên", 1, true, true, true, 2.5f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        5, 1500, 92f, 0.32f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Complete 3 Orders", "Complete 5 Orders", "Complete 5 Orders + Accuracy > 93%",
                        "Kéo đĩa Cá Hồi 1★ xuống Bàn Order để trả đơn và vuốt bỏ đĩa lỗi.");
                    break;
                case 6:
                    target.Configure(6, "Two Tasks", 1, true, true, true, 2.3f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 2.3f, 2.0f }, 20f, 0f,
                        7, 1800, 92f, 0.40f, 0f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Complete 5 Orders", "Complete 7 Orders", "Complete 7 Orders + clear 100% defects");
                    break;
                case 7:
                    target.Configure(7, "Two Lanes", 2, true, true, true, 2.3f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        7, 2000, 92f, 0.36f, 0.25f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Complete 5 Orders", "Complete 7 Orders", "Serve from both lanes + Accuracy > 93%");
                    break;
                case 8:
                    target.Configure(8, "Lane Shift", 2, true, true, true, 2.2f,
                        LanePattern.LaneShift, false, false, true, false, false, false, null, 8f, 0f,
                        6, 2200, 93f, 0.36f, 0.30f, 0f, 0f, 0f, BossId.None, false, false, false, false, false,
                        "Complete 6 Orders", "Complete 2 Orders using shifted plates", "Never miss an Order plate after lane shift");
                    break;
                case 9:
                    target.Configure(9, "Double Order", 2, true, true, true, 2.1f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        8, 2500, 93f, 0.38f, 0.35f, 0f, 0f, 0f, BossId.None, true, false, false, false, false,
                        "Complete 6 Orders", "Complete 8 Orders", "Complete 3 Double Orders in a row");
                    break;
                case 10:
                    target.Configure(10, "Booster Đảo Chiều", 2, true, true, true, 2.1f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        6, 2800, 93f, 0.38f, 0.38f, 0f, 0f, 0f, BossId.None, true, false, false, false, false,
                        "Complete 6 Orders", "Use Reverse Belt at least once", "Save an outgoing Order plate with Reverse",
                        "Bấm Đảo Chiều để tua ngược băng chuyền 3s khi đĩa đơn hàng sắp trôi mất!");
                    break;
                case 11:
                    target.Configure(11, "Random Order", 2, true, true, true, 2.0f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 2.0f, 1.85f, 1.7f }, 20f, 0f,
                        7, 3000, 94f, 0.40f, 0.45f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 7 Orders", "Complete 2 Orders containing 2★ dishes", "Accuracy >= 94%");
                    break;
                case 12:
                    target.Configure(12, "Zigzag Belt", 2, true, true, true, 2.0f,
                        LanePattern.Zigzag, false, true, false, false, false, false, null, 8f, 0f,
                        7, 3200, 94f, 0.40f, 0.50f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 7 Orders", "Trash >= 12 defective plates", "Accuracy >= 95%");
                    break;
                case 13:
                    target.Configure(13, "Booster Đóng Băng", 2, true, true, true, 1.9f,
                        LanePattern.Zigzag, false, true, false, false, false, false, null, 8f, 0f,
                        8, 3500, 94f, 0.42f, 0.55f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Use Freeze Booster successfully", "Complete a 2-dish 2★ Order during Freeze",
                        "Bấm Đóng Băng để dừng toàn bộ băng chuyền 5s và bình tĩnh phân loại lỗi C2.");
                    break;
                case 14:
                    target.Configure(14, "Booster Kính Lúp", 2, true, true, true, 1.8f,
                        LanePattern.Zigzag, false, true, false, false, false, false, null, 8f, 0f,
                        8, 3800, 95f, 0.42f, 0.65f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Activate Magnifier successfully", "Trash > 5 defects during a 5s Magnifier scan",
                        "Bấm Kính Lúp để tô viền đỏ sẫm toàn bộ đĩa lỗi trong 5s!");
                    break;
                case 15:
                    target.Configure(15, "Booster Bếp Trưởng Otty", 2, true, false, true, 1.8f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        8, 4000, 95f, 0.46f, 0.70f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Use Otter Chef successfully", "Clear an entire Hazard wave with Otter Chef",
                        "Quá nhiều bẫy trên băng chuyền! Bấm Otty để dọn sạch 100% đĩa hỏng tức thì.");
                    break;
                case 16:
                    target.Configure(16, "Variable Speed", 2, true, false, true, 2.0f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 2.0f, 1.6f, 2.2f, 1.5f }, 9f, 0f,
                        9, 4200, 95f, 0.44f, 0.75f, 0f, 0f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 9 Orders", "Reach Combo x5", "Accuracy >= 95%");
                    break;
                case 17:
                    // GDD Lv17 (Inspector Mei): primary win condition is 4,500 Gold Score Target (ordersTarget = 0)
                    target.Configure(17, "Boss: Inspector Mei", 2, true, false, true, 1.7f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        0, 4500, 94f, 0.45f, 0.75f, 0f, 0f, 0f, BossId.Mei, true, true, true, false, false,
                        "Reach 4,500 Gold Target", "Trash every trap plate thrown by Mei", "Accuracy >= 95%");
                    break;
                case 18:
                    target.Configure(18, "Lỗi Vi Nấm C3", 2, true, false, true, 1.6f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        8, 4800, 94f, 0.44f, 0.50f, 0.35f, 0.15f, 0f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Trash > 5 C3 defects", "Serve 0 C3/Hazard defects to guests",
                        "Chú ý soi kỹ mốc trắng li ti C3 và dị vật nguy hiểm từ màn 18+!");
                    break;
                case 19:
                    target.Configure(19, "Bomb Hazard", 2, true, false, true, 1.5f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.6f, 1.4f }, 25f, 0f,
                        8, 5000, 94f, 0.45f, 0.45f, 0.35f, 0.12f, 0.15f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Defuse > 3 Bombs", "0 Bombs exploded");
                    break;
                case 20:
                    target.Configure(20, "Bậc Thầy Đóng Băng", 2, true, false, true, 1.8f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.8f, 1.5f, 1.2f }, 15f, 0f,
                        8, 5200, 94f, 0.45f, 0.45f, 0.35f, 0.12f, 0.12f, BossId.None, true, true, true, false, false,
                        "Complete 8 Orders", "Trigger Freeze during high speed", "Complete 1 Order during Freeze without missing defects",
                        "Băng chuyền tăng tốc lên 1.2s/đĩa! Dùng Đóng Băng để làm chủ nhịp độ.");
                    break;
                case 21:
                    target.Configure(21, "Speed Control", 2, true, false, true, 1.8f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.8f, 1.5f, 1.2f, 1.5f, 1.0f, 1.8f }, 7f, 0f,
                        9, 5800, 95f, 0.46f, 0.40f, 0.40f, 0.12f, 0.14f, BossId.None, true, true, true, false, false,
                        "Complete 9 Orders", "Use Freeze during 1.0s or 1.2s burst", "Accuracy >= 95%");
                    break;
                case 22:
                    target.Configure(22, "Three Belts", 3, true, false, true, 1.7f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.7f, 1.4f }, 25f, 0f,
                        9, 6200, 95f, 0.46f, 0.40f, 0.40f, 0.12f, 0.14f, BossId.None, true, true, true, false, false,
                        "Complete 9 Orders", "Collect at least 1 dish from all 3 lanes", "Let 0 Order plates expire off belt");
                    break;
                case 23:
                    target.Configure(23, "Lane Reversal", 3, true, false, true, 1.55f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 10f,
                        10, 6800, 95f, 0.48f, 0.35f, 0.45f, 0.14f, 0.15f, BossId.None, true, true, true, true, false,
                        "Complete 10 Orders", "Serve dishes from all 3 lanes", "Accuracy >= 96%");
                    break;
                case 24:
                    target.Configure(24, "Fog Belt", 3, true, false, true, 1.4f,
                        LanePattern.Fog, false, false, false, false, true, false, null, 8f, 0f,
                        10, 7200, 95f, 0.48f, 0.30f, 0.50f, 0.14f, 0.16f, BossId.None, true, true, true, true, false,
                        "Complete 10 Orders", "Trash 5 C3 defects", "No C3 defect slips past the Fog zone");
                    break;
                case 25:
                    target.Configure(25, "Boss: Master Ryu", 3, true, false, true, 1.5f,
                        LanePattern.Straight, false, false, false, false, false, false, null, 8f, 0f,
                        10, 7800, 95f, 0.50f, 0.30f, 0.45f, 0.15f, 0.18f, BossId.Ryu, true, true, true, true, false,
                        "Complete 10 Orders", "Survive >= 3 Ryu speed surges", "0 Bombs exploded + Accuracy >= 96%");
                    break;
                case 26:
                    target.Configure(26, "Chaotic Rhythm", 3, true, false, true, 1.6f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.6f, 1.3f, 1.0f, 1.5f }, 10f, 0f,
                        10, 8300, 95f, 0.50f, 0.30f, 0.45f, 0.15f, 0.18f, BossId.None, true, true, true, true, false,
                        "Complete 10 Orders", "Reach Combo x8", "Accuracy >= 96%");
                    break;
                case 27:
                    target.Configure(27, "Crossover", 3, true, false, true, 1.4f,
                        LanePattern.Crossover, false, false, false, true, false, false, null, 8f, 0f,
                        10, 8800, 96f, 0.50f, 0.30f, 0.50f, 0.16f, 0.18f, BossId.None, true, true, true, true, false,
                        "Complete 10 Orders", "Complete Orders using Crossover dishes", "Complete 3 Orders with 3★ dishes");
                    break;
                case 28:
                    target.Configure(28, "Booster Test", 3, true, false, true, 1.5f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.5f, 1.2f, 1.0f }, 15f, 0f,
                        10, 9200, 96f, 0.52f, 0.25f, 0.50f, 0.18f, 0.20f, BossId.None, true, true, true, true, false,
                        "Complete 10 Orders", "Use >= 3 different Boosters", "0 Bombs exploded across all 4 challenge waves");
                    break;
                case 29:
                    target.Configure(29, "Master Challenge", 3, true, false, true, 1.3f,
                        LanePattern.Straight, false, false, false, false, false, true, new[] { 1.3f, 1.0f, 1.5f }, 6f, 8f,
                        12, 10500, 97f, 0.54f, 0.20f, 0.55f, 0.20f, 0.22f, BossId.None, true, true, true, true, false,
                        "Complete 12 Orders", "Complete >= 3 Orders with 3★ dishes", "Accuracy >= 97% + 0 Bombs exploded");
                    break;
                case 30:
                    target.Configure(30, "Final Boss: Vulpes (Save The Sushi!)", 3, true, false, true, 1.3f,
                        LanePattern.Crossover, false, false, false, true, false, true, new[] { 1.3f, 1.0f }, 8f, 7f,
                        12, 12000, 98f, 0.55f, 0.20f, 0.55f, 0.20f, 0.25f, BossId.Vulpes, true, true, true, true, true,
                        "Complete 12 Orders", "Complete >= 3 Orders with 3★ dishes", "Accuracy >= 98% + 0 Bombs + Serve Golden Sushi 3★");
                    break;
            }
        }
    }
}

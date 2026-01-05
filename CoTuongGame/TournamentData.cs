using System;
using System.Collections.Generic;
using System.Linq;

namespace CoTuongGame
{
    public static class TournamentData
    {
        public static bool IsInProgress { get; private set; } = false;
        public static int CurrentRound { get; private set; } = 0; // 1: Tứ kết, 2: Bán kết, 3: Chung kết
        public static bool IsChampion { get; private set; } = false;

        // Mảng chứa 8 đội thi đấu (Index 0 luôn là Người chơi)
        public static string[] Teams = new string[8];

        // Lưu tên đội thắng để vẽ sơ đồ
        public static string[] Round2Teams = new string[4];
        public static string[] Round3Teams = new string[2];
        public static string ChampionName = "";

        // --- KHO TÊN ĐỐI THỦ (ĐẶC SẮC HƠN) ---
        private static readonly List<string> NamePool = new List<string>
        {
            "Độc Cô Cầu Bại", "Kỳ Thủ Bất Bại", "Kỳ sỹ",
            "Kỳ vương", "Đại kiện tướng", "Kiện tướng Quốc tế",
            "Võ lâm minh chủ", "Thần đông", "Vô địch thế giới",
            "Lão Tướng", "Tiểu Tử", "Thần Cờ",
            "Sư Phụ", "Vua Cờ"
        };

        public static void StartNewTournament()
        {
            IsInProgress = true;
            IsChampion = false;
            CurrentRound = 1;

            // Reset dữ liệu đội thắng
            for (int i = 0; i < 4; i++) Round2Teams[i] = "???";
            for (int i = 0; i < 2; i++) Round3Teams[i] = "???";
            ChampionName = "";

            // --- TÍNH NĂNG MỚI: RESET VÀ XÁO TRỘN CẶP ĐẤU ---
            RandomizeOpponents();
        }

        public static void Reset()
        {
            IsInProgress = false;
            IsChampion = false;
            CurrentRound = 0;
            // Không cần xóa Teams ở đây, để khi StartNewTournament gọi lại sẽ random mới
        }

        // --- HÀM XÁO TRỘN ĐỐI THỦ ---
        private static void RandomizeOpponents()
        {
            // 1. Đặt người chơi ở vị trí đầu tiên
            Teams[0] = "Bạn (Người chơi)";

            // 2. Lấy danh sách tên và xáo trộn ngẫu nhiên
            Random rnd = new Random();
            List<string> shuffledNames = NamePool.OrderBy(x => rnd.Next()).ToList();

            // 3. Gán 7 tên đầu tiên sau khi xáo trộn vào các slot còn lại
            for (int i = 1; i < 8; i++)
            {
                Teams[i] = shuffledNames[i - 1];
            }
        }

        public static void PlayerWinMatch()
        {
            if (CurrentRound == 1)
            {
                Round2Teams[0] = Teams[0]; // Player thắng vào slot 0 vòng 2
                SimulateAIMatches(1);
                CurrentRound = 2;
            }
            else if (CurrentRound == 2)
            {
                Round3Teams[0] = Teams[0]; // Player thắng vào slot 0 vòng 3
                SimulateAIMatches(2);
                CurrentRound = 3;
            }
            else if (CurrentRound == 3)
            {
                ChampionName = Teams[0];
                IsChampion = true;
                IsInProgress = false;
            }
        }

        private static void SimulateAIMatches(int round)
        {
            Random rnd = new Random();
            if (round == 1)
            {
                // Cặp 2: Teams[2] vs Teams[3]
                Round2Teams[1] = rnd.Next(0, 2) == 0 ? Teams[2] : Teams[3];
                // Cặp 3: Teams[4] vs Teams[5]
                Round2Teams[2] = rnd.Next(0, 2) == 0 ? Teams[4] : Teams[5];
                // Cặp 4: Teams[6] vs Teams[7]
                Round2Teams[3] = rnd.Next(0, 2) == 0 ? Teams[6] : Teams[7];
            }
            else if (round == 2)
            {
                // Cặp bán kết máy: Round2Teams[2] vs Round2Teams[3]
                Round3Teams[1] = rnd.Next(0, 2) == 0 ? Round2Teams[2] : Round2Teams[3];
            }
        }

        public static int GetDifficultyForCurrentRound()
        {
            if (CurrentRound == 1) return 0; // Tân thủ
            if (CurrentRound == 2) return 1; // Chuyên nghiệp
            return 2; // Kỳ thủ
        }

        public static string GetCurrentOpponentName()
        {
            if (CurrentRound == 1) return Teams[1];
            if (CurrentRound == 2) return Round2Teams[1] ?? "Đối thủ Bán Kết";
            if (CurrentRound == 3) return Round3Teams[1] ?? "Đối thủ Chung Kết";
            return "Máy Tính";
        }

        public static bool IsBO3ForCurrentRound()
        {
            return CurrentRound > 1; // Vòng 2, 3 là BO3
        }

        // Thêm vào trong class TournamentData
        public static void LoadFromDB(int round, bool champion, string botNamesStr, string r2Str, string r3Str, string champName)
        {
            // Cập nhật trạng thái
            IsInProgress = true;
            CurrentRound = round;
            IsChampion = champion;
            ChampionName = champName;

            // 1. Khôi phục danh sách đội (Người chơi luôn ở index 0)
            Teams[0] = "Bạn (Người chơi)";
            if (!string.IsNullOrEmpty(botNamesStr))
            {
                string[] bots = botNamesStr.Split('|');
                // Điền lại tên bot vào mảng Teams từ index 1 đến 7
                for (int i = 0; i < bots.Length && i + 1 < Teams.Length; i++)
                {
                    Teams[i + 1] = bots[i];
                }
            }

            // 2. Khôi phục kết quả các vòng đã đấu
            if (!string.IsNullOrEmpty(r2Str))
            {
                string[] r2 = r2Str.Split('|');
                for (int i = 0; i < r2.Length && i < 4; i++) Round2Teams[i] = r2[i];
            }

            if (!string.IsNullOrEmpty(r3Str))
            {
                string[] r3 = r3Str.Split('|');
                for (int i = 0; i < r3.Length && i < 2; i++) Round3Teams[i] = r3[i];
            }
        }
    }
}
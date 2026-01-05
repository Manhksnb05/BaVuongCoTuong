namespace CoTuongGame
{
    // Lớp này dùng để lưu trữ toàn cục các cài đặt của game
    public static class GameSettings
    {
        // 0: Tân thủ, 1: Dân chuyên, 2: Kỳ thủ
        public static int Difficulty = 0;

        // 0: 15p, 1: 20p, 2: 30p, 3: 45p, 4: 60p
        public static int MatchTimeIndex = 1;

        // 0: Đỏ, 1: Đen, 2: Ngẫu nhiên
        public static int SideIndex = 0;

        // Hàm lấy giá trị thời gian thực tế (phút)
        public static int GetMinutes()
        {
            int[] minutes = { 15, 20, 30, 45, 60 };
            return minutes[MatchTimeIndex];
        }
    }
}
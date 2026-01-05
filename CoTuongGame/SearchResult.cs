using System.Collections.Generic;

namespace CoTuongGame.Models
{
    public class SearchResult
    {
        public int ReplayId { get; set; }
        public string MatchName { get; set; }     // Tên trận (A vs B)
        public int MoveIndex { get; set; }        // Nước thứ mấy thì giống
        public string Result { get; set; }        // Kết quả trận đó
        public List<MoveRecord> MoveList { get; set; } // Dữ liệu để mở xem

        public string Player1Name { get; set; } // Tên người chơi cầm quân Đỏ (Chủ phòng)
        public string Player2Name { get; set; }
    }
}
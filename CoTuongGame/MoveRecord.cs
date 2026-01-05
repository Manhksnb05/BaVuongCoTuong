using System;

namespace CoTuongGame
{
    // Class này dùng để lưu thông tin từng nước đi (để replay sau này)
    // Class này KHÔNG CẦN tạo trong Database, nó chỉ tồn tại trong code
    public class MoveRecord
    {
        public int FromX { get; set; }
        public int FromY { get; set; }
        public int ToX { get; set; }
        public int ToY { get; set; }
        public string PieceName { get; set; }
        public bool IsCapture { get; set; }

        public string Notation { get; set; }
    }
}
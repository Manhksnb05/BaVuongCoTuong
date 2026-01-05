using System;

namespace CoTuongGame
{
    public static class ChessNotationHelper
    {
        public static string GetNotation(int fromX, int fromY, int toX, int toY, ChessPiece piece)
        {
            if (piece == null) return "";

            bool isRed = (piece.Owner == Player.Red);
            string pieceName = GetVietnamesePieceName(piece.Type);

            // 1. XÁC ĐỊNH CỘT (COLUMN) - Dựa trên biến Y (0-8)
            // Y=0 là bên Trái màn hình. 
            // - Với Đỏ (Ngồi dưới): Y=0 là cột 9 (Tay trái), Y=8 là cột 1 (Tay phải).
            // - Với Đen (Ngồi trên): Y=0 là cột 1 (Tay phải), Y=8 là cột 9 (Tay trái).

            int startCol = isRed ? (9 - fromY) : (fromY + 1);
            int endCol = isRed ? (9 - toY) : (toY + 1);

            // 2. XÁC ĐỊNH HƯỚNG ĐI (Tấn/Thoái/Bình)
            // Dựa trên biến X (0-9). X=0 là Đỉnh (Đen), X=9 là Đáy (Đỏ).

            string action = "";
            int stepCount = Math.Abs(toX - fromX); // Số bước đi dọc

            if (fromX == toX) // X không đổi -> Đi ngang
            {
                action = "-"; // Bình
            }
            else
            {
                // X thay đổi -> Đi dọc
                bool isAdvancing = false;
                if (isRed)
                {
                    // Đỏ ở dưới (X=9), đi lên (X giảm) là Tấn
                    isAdvancing = (toX < fromX);
                }
                else
                {
                    // Đen ở trên (X=0), đi xuống (X tăng) là Tấn
                    isAdvancing = (toX > fromX);
                }
                action = isAdvancing ? "." : "/"; // . là Tấn, / là Thoái (Lùi)
            }

            // 3. XÁC ĐỊNH ĐÍCH ĐẾN (Số cuối cùng)
            int destValue = 0;

            // QUY TẮC VIỆT NAM:
            // - Quân đi chéo (Mã, Tượng, Sĩ): Luôn ghi CỘT ĐẾN.
            // - Quân đi thẳng (Xe, Pháo, Chốt, Tướng):
            //      + Nếu Bình (-): Ghi CỘT ĐẾN.
            //      + Nếu Tấn/Thoái (./): Ghi SỐ BƯỚC ĐI (stepCount).

            bool isDiagonalPiece = (piece.Type == PieceType.Ma || piece.Type == PieceType.TuongVoi || piece.Type == PieceType.Si);

            if (action == "-") // Nếu Bình -> Luôn lấy cột đích
            {
                destValue = endCol;
            }
            else // Nếu Tấn/Thoái
            {
                if (isDiagonalPiece)
                {
                    destValue = endCol; // Mã/Tượng/Sĩ ghi cột đến
                }
                else
                {
                    destValue = stepCount; // Xe/Pháo/Chốt/Tướng ghi số bước
                }
            }

            // Kết quả: Tên + Cột Gốc + Dấu + Đích
            return $"{pieceName}{startCol}{action}{destValue}";
        }

        private static string GetVietnamesePieceName(PieceType type)
        {
            switch (type)
            {
                case PieceType.Tuong: return "Tg"; // Tướng
                case PieceType.Si: return "S";  // Sĩ
                case PieceType.TuongVoi: return "T";  // Tượng
                case PieceType.Xe: return "X";  // Xe
                case PieceType.Phao: return "P";  // Pháo
                case PieceType.Ma: return "M";  // Mã
                case PieceType.Tot: return "C";  // Chốt (hoặc B - Binh)
                default: return "";
            }
        }
    }
}
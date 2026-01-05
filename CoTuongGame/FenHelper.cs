using System.Text;

namespace CoTuongGame
{
    public static class FenHelper
    {
        // Hàm chuyển đổi Bàn cờ hiện tại sang chuỗi FEN
        public static string GetFen(Board board)
        {
            StringBuilder sb = new StringBuilder();

            // Quét từ dòng 0 đến 9
            for (int row = 0; row < 10; row++)
            {
                int emptyCount = 0;
                for (int col = 0; col < 9; col++)
                {
                    var piece = board.Cells[row, col];
                    if (piece == null)
                    {
                        emptyCount++;
                    }
                    else
                    {
                        if (emptyCount > 0)
                        {
                            sb.Append(emptyCount);
                            emptyCount = 0;
                        }
                        sb.Append(GetPieceChar(piece));
                    }
                }
                if (emptyCount > 0) sb.Append(emptyCount);
                if (row < 9) sb.Append("/"); // Dấu ngăn cách dòng
            }
            return sb.ToString();
        }

        private static char GetPieceChar(ChessPiece p)
        {
            // Đỏ viết Hoa, Đen viết thường
            char c = '?';
            switch (p.Type)
            {
                case PieceType.Tuong: c = 'K'; break; // King
                case PieceType.Si: c = 'A'; break; // Advisor
                case PieceType.TuongVoi: c = 'B'; break; // Bishop/Elephant
                case PieceType.Xe: c = 'R'; break; // Rook
                case PieceType.Phao: c = 'C'; break; // Cannon
                case PieceType.Ma: c = 'N'; break; // Knight
                case PieceType.Tot: c = 'P'; break; // Pawn
            }
            return (p.Owner == Player.Red) ? char.ToUpper(c) : char.ToLower(c);
        }
    }
}
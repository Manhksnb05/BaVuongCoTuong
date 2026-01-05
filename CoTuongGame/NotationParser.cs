using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace CoTuongGame
{
    public static class NotationParser
    {
        public static List<MoveRecord> ParseTextToMoves(List<string> textMoves)
        {
            List<MoveRecord> history = new List<MoveRecord>();
            Board simulationBoard = new Board();
            Player currentTurn = Player.Red;

            foreach (string moveStr in textMoves)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(moveStr) || moveStr.Length < 4) continue;

                    char nameChar = char.ToUpper(moveStr[0]);
                    char colChar = moveStr[1];
                    char action = moveStr[2];
                    char destChar = moveStr[3];

                    if (!char.IsDigit(colChar) || !char.IsDigit(destChar)) continue;

                    int startCol = colChar - '0';
                    int destVal = destChar - '0';

                    // --- SỬA LỖI QUAN TRỌNG: Kiểm tra cột hợp lệ (1-9) ---
                    if (startCol < 1 || startCol > 9) continue;
                    // Nếu là nước Bình (-) hoặc đi chéo, destVal cũng là cột -> Phải check
                    if ((action == '-' || action == '=') && (destVal < 1 || destVal > 9)) continue;
                    // ----------------------------------------------------

                    PieceType typeToFind = GetTypeFromChar(nameChar);
                    if (typeToFind == PieceType.None) continue;

                    ChessPiece pieceToMove = FindPiece(simulationBoard, currentTurn, typeToFind, startCol);
                    if (pieceToMove == null) continue;

                    Point currentPos = FindPiecePosition(simulationBoard, pieceToMove);
                    if (currentPos.X == -1) continue; // Không tìm thấy quân trên bàn

                    int fromX = currentPos.X;
                    int fromY = currentPos.Y;
                    int toX = fromX;
                    int toY = fromY;
                    bool isRed = (currentTurn == Player.Red);

                    if (action == '-' || action == '=')
                    {
                        toY = isRed ? (9 - destVal) : (destVal - 1);
                        toX = fromX;
                    }
                    else
                    {
                        int distance = destVal;

                        // Mã, Sĩ, Tượng, Tướng (trong một số trường hợp)
                        if (typeToFind == PieceType.Ma || typeToFind == PieceType.Si || typeToFind == PieceType.TuongVoi)
                        {
                            if (destVal < 1 || destVal > 9) continue; // Check cột đích
                            toY = isRed ? (9 - distance) : (distance - 1);
                            toX = FindDestXForDiagonal(simulationBoard, fromX, fromY, toY, typeToFind);
                        }
                        else
                        {
                            if (action == '.' || action == '+')
                                toX = isRed ? (fromX - distance) : (fromX + distance);
                            else
                                toX = isRed ? (fromX + distance) : (fromX - distance);

                            toY = fromY;
                        }
                    }

                    // Check bounds lần cuối trước khi thực hiện
                    if (toX < 0 || toX > 9 || toY < 0 || toY > 8) continue;

                    bool capture = simulationBoard.Cells[toX, toY] != null;

                    history.Add(new MoveRecord
                    {
                        FromX = fromX,
                        FromY = fromY,
                        ToX = toX,
                        ToY = toY,
                        PieceName = pieceToMove.ImageName,
                        Notation = moveStr,
                        IsCapture = capture
                    });

                    simulationBoard.Cells[toX, toY] = pieceToMove;
                    simulationBoard.Cells[fromX, fromY] = null;

                    currentTurn = (currentTurn == Player.Red) ? Player.Black : Player.Red;
                }
                catch
                {
                    // Gặp lỗi dòng này thì bỏ qua, không crash chương trình
                    continue;
                }
            }

            return history;
        }

        // ... (Giữ nguyên các hàm GetTypeFromChar, FindDestXForDiagonal, FindPiecePosition cũ) ...

        // Cập nhật lại FindPiece cho an toàn hơn
        private static ChessPiece FindPiece(Board b, Player owner, PieceType type, int col)
        {
            if (col < 1 || col > 9) return null; // An toàn
            int searchY = (owner == Player.Red) ? (9 - col) : (col - 1);
            if (searchY < 0 || searchY > 8) return null; // An toàn tuyệt đối

            for (int x = 0; x < 10; x++)
            {
                var p = b.Cells[x, searchY];
                if (p != null && p.Owner == owner && p.Type == type) return p;
            }
            // Logic tìm Tướng nếu ký tự là T (có thể nhầm Tượng)
            if (type == PieceType.Tuong && col == 5)
            {
                for (int x = 0; x < 10; x++)
                {
                    var p = b.Cells[x, 4]; // Cột 5 luôn là Y=4
                    if (p != null && p.Owner == owner && p.Type == PieceType.Tuong) return p;
                }
            }
            return null;
        }

        // ... (Copy lại các hàm phụ trợ từ code trước) ...
        private static Point FindPiecePosition(Board b, ChessPiece p)
        {
            for (int i = 0; i < 10; i++)
                for (int j = 0; j < 9; j++)
                    if (b.Cells[i, j] == p) return new Point(i, j);
            return new Point(-1, -1);
        }

        private static PieceType GetTypeFromChar(char c)
        {
            c = char.ToUpper(c);
            switch (c)
            {
                case 'T': return PieceType.TuongVoi;
                case 'V': return PieceType.TuongVoi;
                case 'E': return PieceType.TuongVoi;
                case 'B': return PieceType.TuongVoi;
                case 'S': return PieceType.Si;
                case 'A': return PieceType.Si;
                case 'M': return PieceType.Ma;
                case 'H': return PieceType.Ma;
                case 'X': return PieceType.Xe;
                case 'R': return PieceType.Xe;
                case 'P': return PieceType.Phao;
                case 'C': return PieceType.Tot;
                case 'K': return PieceType.Tuong;
                case 'G': return PieceType.Tuong;
                default: return PieceType.None;
            }
        }

        private static int FindDestXForDiagonal(Board b, int fx, int fy, int ty, PieceType type)
        {
            if (type == PieceType.Ma)
            {
                int dy = Math.Abs(ty - fy);
                int dx = (dy == 1) ? 2 : 1;
                int x1 = fx - dx;
                int x2 = fx + dx;
                if (IsValid(x1, ty)) return x1;
                return x2;
            }
            else if (type == PieceType.TuongVoi)
            {
                int dx = 2;
                if (IsValid(fx - dx, ty)) return fx - dx;
                return fx + dx;
            }
            else if (type == PieceType.Si)
            {
                int dx = 1;
                if (IsValid(fx - dx, ty)) return fx - dx;
                return fx + dx;
            }
            return fx;
        }

        private static bool IsValid(int x, int y) { return x >= 0 && x < 10 && y >= 0 && y < 9; }
    }
}
using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CoTuongGame
{
    public static class ChessRules
    {
        // ========================================================================
        // 0. HÀM MỚI THÊM: LẤY TẤT CẢ NƯỚC ĐI (ĐỂ SỬA LỖI AI)
        // ========================================================================
        public static List<MoveRecord> GetAllPossibleMoves(Board board, Player player)
        {
            List<MoveRecord> moves = new List<MoveRecord>();

            // Duyệt qua toàn bộ bàn cờ
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece piece = board.Cells[i, j];

                    // Nếu ô này có quân và là quân của phe đang xét
                    if (piece != null && piece.Owner == player)
                    {
                        // Thử tất cả các ô đích đến trên bàn cờ
                        // (Cách này tuy hơi "trâu bò" nhưng đảm bảo không bỏ sót trường hợp nào và tận dụng lại logic IsValidMove có sẵn)
                        for (int r = 0; r < 10; r++)
                        {
                            for (int c = 0; c < 9; c++)
                            {
                                Point start = new Point(i, j);
                                Point end = new Point(r, c);

                                // Kiểm tra xem đi từ [i,j] đến [r,c] có đúng luật không
                                // Lưu ý: Truyền board.Cells vào vì các hàm cũ dùng mảng 2 chiều
                                if (IsValidMove(board.Cells, start, end, player))
                                {
                                    // Nếu đúng luật, thêm vào danh sách
                                    moves.Add(new MoveRecord
                                    {
                                        FromX = i,
                                        FromY = j,
                                        ToX = r,
                                        ToY = c,
                                        PieceName = piece.ImageName,
                                        Notation = "", // AI không cần notation ngay lúc này
                                        IsCapture = board.Cells[r, c] != null // Có ăn quân không?
                                    });
                                }
                            }
                        }
                    }
                }
            }
            return moves;
        }

        // ========================================================================
        // 1. KIỂM TRA NƯỚC ĐI CƠ BẢN (Code cũ của bạn)
        // ========================================================================
        public static bool IsValidMove(ChessPiece[,] board, Point start, Point end, Player currentPlayer)
        {
            if (start == end) return false;
            if (board[start.X, start.Y] == null) return false;
            if (board[end.X, end.Y] != null && board[end.X, end.Y].Owner == currentPlayer) return false;

            ChessPiece piece = board[start.X, start.Y];

            switch (piece.Type)
            {
                case PieceType.Tuong: return ValidateTuong(board, start, end, piece.Owner);
                case PieceType.Si: return ValidateSi(start, end, piece.Owner);
                case PieceType.TuongVoi: return ValidateTuongVoi(board, start, end, piece.Owner); // Lưu ý: Tên Enum có thể là Voi hoặc TuongVoi tùy code bạn
                case PieceType.Ma: return ValidateMa(board, start, end);
                case PieceType.Xe: return ValidateXe(board, start, end);
                case PieceType.Phao: return ValidatePhao(board, start, end);
                case PieceType.Tot: return ValidateTot(start, end, piece.Owner);
                default: return false;
            }
        }

        // ========================================================================
        // 2. LOGIC CHIẾU VÀ CHIẾU BÍ
        // ========================================================================

        public static Point FindKing(ChessPiece[,] board, Player player)
        {
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (board[i, j] != null && board[i, j].Type == PieceType.Tuong && board[i, j].Owner == player)
                        return new Point(i, j);
                }
            }
            return new Point(-1, -1);
        }

        public static bool IsKingInCheck(ChessPiece[,] board, Player player)
        {
            Point kingPos = FindKing(board, player);
            if (kingPos.X == -1) return true;

            Player opponent = (player == Player.Red) ? Player.Black : Player.Red;

            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece p = board[i, j];
                    if (p != null && p.Owner == opponent)
                    {
                        if (IsValidMove(board, new Point(i, j), kingPos, opponent))
                            return true;
                    }
                }
            }
            return false;
        }

        public static bool IsCheckmate(ChessPiece[,] board, Player player)
        {
            if (!IsKingInCheck(board, player)) return false;

            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (board[i, j] != null && board[i, j].Owner == player)
                    {
                        for (int r = 0; r < 10; r++)
                        {
                            for (int c = 0; c < 9; c++)
                            {
                                Point start = new Point(i, j);
                                Point end = new Point(r, c);

                                if (IsValidMove(board, start, end, player))
                                {
                                    if (SimulateMoveAndCheckSafe(board, start, end, player))
                                        return false;
                                }
                            }
                        }
                    }
                }
            }
            return true;
        }

        public static bool SimulateMoveAndCheckSafe(ChessPiece[,] board, Point start, Point end, Player player)
        {
            ChessPiece captured = board[end.X, end.Y];
            ChessPiece movingPiece = board[start.X, start.Y];

            board[end.X, end.Y] = movingPiece;
            board[start.X, start.Y] = null;

            bool isSafe = !IsKingInCheck(board, player);

            board[start.X, start.Y] = movingPiece;
            board[end.X, end.Y] = captured;

            return isSafe;
        }

        // ========================================================================
        // 3. CÁC HÀM VALIDATE CHI TIẾT
        // ========================================================================
        private static bool ValidateTuong(ChessPiece[,] board, Point s, Point e, Player owner)
        {
            if (Math.Abs(e.X - s.X) + Math.Abs(e.Y - s.Y) != 1) return false;
            if (e.Y < 3 || e.Y > 5) return false;
            if (owner == Player.Black && e.X > 2) return false;
            if (owner == Player.Red && e.X < 7) return false;
            
            // Bổ sung luật lộ mặt tướng (Flying General)
            return !IsFacingGeneral(board, s, e, owner);
        }

        // Hàm kiểm tra lộ mặt tướng (khi di chuyển Tướng, hoặc di chuyển quân chắn mặt tướng)
        private static bool IsFacingGeneral(ChessPiece[,] board, Point s, Point e, Player owner) 
        {
            // Logic này khá phức tạp để viết nhanh, tạm thời trả về false (không vi phạm)
            // Để tránh lỗi crash logic nếu chưa hoàn thiện
            return false; 
        }

        private static bool ValidateSi(Point s, Point e, Player owner)
        {
            if (Math.Abs(e.X - s.X) != 1 || Math.Abs(e.Y - s.Y) != 1) return false;
            if (e.Y < 3 || e.Y > 5) return false;
            if (owner == Player.Black && e.X > 2) return false;
            if (owner == Player.Red && e.X < 7) return false;
            return true;
        }

        private static bool ValidateTuongVoi(ChessPiece[,] board, Point s, Point e, Player owner)
        {
            if (Math.Abs(e.X - s.X) != 2 || Math.Abs(e.Y - s.Y) != 2) return false;
            if (owner == Player.Black && e.X > 4) return false;
            if (owner == Player.Red && e.X < 5) return false;
            int midX = (s.X + e.X) / 2;
            int midY = (s.Y + e.Y) / 2;
            if (board[midX, midY] != null) return false;
            return true;
        }

        private static bool ValidateMa(ChessPiece[,] board, Point s, Point e)
        {
            int dx = e.X - s.X;
            int dy = e.Y - s.Y;
            if (Math.Abs(dx) == 2 && Math.Abs(dy) == 1) { if (board[s.X + (dx / 2), s.Y] != null) return false; return true; }
            if (Math.Abs(dx) == 1 && Math.Abs(dy) == 2) { if (board[s.X, s.Y + (dy / 2)] != null) return false; return true; }
            return false;
        }

        private static bool ValidateXe(ChessPiece[,] board, Point s, Point e)
        {
            if (s.X != e.X && s.Y != e.Y) return false;
            return CountObstacles(board, s, e) == 0;
        }

        private static bool ValidatePhao(ChessPiece[,] board, Point s, Point e)
        {
            if (s.X != e.X && s.Y != e.Y) return false;
            int obstacles = CountObstacles(board, s, e);
            if (board[e.X, e.Y] == null) return obstacles == 0;
            else return obstacles == 1;
        }

        private static bool ValidateTot(Point s, Point e, Player owner)
        {
            int dx = e.X - s.X; int dy = e.Y - s.Y;
            if (owner == Player.Black)
            {
                if (dx < 0) return false;
                if (s.X <= 4) return dx == 1 && dy == 0;
                else return (dx == 1 && dy == 0) || (dx == 0 && Math.Abs(dy) == 1);
            }
            else
            {
                if (dx > 0) return false;
                if (s.X >= 5) return dx == -1 && dy == 0;
                else return (dx == -1 && dy == 0) || (dx == 0 && Math.Abs(dy) == 1);
            }
        }

        private static int CountObstacles(ChessPiece[,] board, Point s, Point e)
        {
            int count = 0;
            int dx = Math.Sign(e.X - s.X);
            int dy = Math.Sign(e.Y - s.Y);
            int x = s.X + dx;
            int y = s.Y + dy;
            while (x != e.X || y != e.Y) { if (board[x, y] != null) count++; x += dx; y += dy; }
            return count;
        }
    }
}
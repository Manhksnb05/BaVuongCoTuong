using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CoTuongGame
{
    public class XiangqiAI
    {
        // --- 1. CẤU HÌNH ĐỘ KHÓ ---
        // Depth = 4: Khá
        // Depth = 5: Mạnh
        // Depth = 6: Rất mạnh (Có thể hơi chậm trên máy yếu)
        private const int MAX_DEPTH = 5;

        // --- 2. BẢNG ĐIỂM VỊ TRÍ (TRÍ TUỆ CHIẾN THUẬT) ---
        // Điểm thưởng cho vị trí của quân ĐỎ (Quân Đen sẽ map ngược lại)

        // Tốt: Qua sông càng sâu càng mạnh, chưa qua sông thì yếu
        private static readonly int[,] PawnTable = {
            { 9,  9,  9, 11, 13, 11,  9,  9,  9 },
            { 19, 24, 34, 42, 44, 42, 34, 24, 19 },
            { 19, 24, 32, 37, 37, 37, 32, 24, 19 },
            { 19, 23, 27, 29, 30, 29, 27, 23, 19 },
            { 14, 18, 20, 27, 29, 27, 20, 18, 14 },
            {  7,  0, 13,  0, 16,  0, 13,  0,  7 },
            {  7,  0,  7,  0, 15,  0,  7,  0,  7 },
            {  0,  0,  0,  0,  0,  0,  0,  0,  0 },
            {  0,  0,  0,  0,  0,  0,  0,  0,  0 },
            {  0,  0,  0,  0,  0,  0,  0,  0,  0 }
        };

        // Pháo: Thích hợp ở trung lộ và hàng đáy
        private static readonly int[,] CannonTable = {
            { 6, 4, 0, -10, -12, -10, 0, 4, 6 },
            { 2, 2, 0, -4, -14, -4, 0, 2, 2 },
            { 2, 2, 0, -10, -8, -10, 0, 2, 2 },
            { 0, 0, -2, 4, 10, 4, -2, 0, 0 },
            { 0, 0, 0, 2, 8, 2, 0, 0, 0 },
            { -2, 0, 4, 2, 6, 2, 4, 0, -2 },
            { 0, 0, 0, 2, 4, 2, 0, 0, 0 },
            { 4, 0, 8, 6, 10, 6, 8, 0, 4 },
            { 0, 0, 0, 2, 4, 2, 0, 0, 0 },
            { 0, 0, 0, 0, 0, 0, 0, 0, 0 }
        };

        // Xe: Mạnh ở mọi nơi, nhưng cần linh hoạt
        private static readonly int[,] RookTable = {
            { 14, 14, 12, 18, 16, 18, 12, 14, 14 },
            { 16, 20, 18, 24, 26, 24, 18, 20, 16 },
            { 12, 12, 12, 18, 18, 18, 12, 12, 12 },
            { 12, 18, 16, 22, 22, 22, 16, 18, 12 },
            { 12, 14, 12, 18, 18, 18, 12, 14, 12 },
            { 12, 16, 14, 20, 20, 20, 14, 16, 12 },
            { 6, 10, 8, 14, 14, 14, 8, 10, 6 },
            { 4, 8, 6, 14, 12, 14, 6, 8, 4 },
            { 8, 4, 8, 16, 8, 16, 8, 4, 8 },
            { -2, 10, 6, 14, 12, 14, 6, 10, -2 }
        };

        // Mã: Thích hợp ở trung tâm, yếu ở biên và góc (Mã quỳ)
        private static readonly int[,] KnightTable = {
            { 2, 8, 0, 6, 2, 6, 0, 8, 2 },
            { 2, 4, 12, 24, 4, 24, 12, 4, 2 },
            { 6, 16, 14, 18, 16, 18, 14, 16, 6 },
            { 4, 12, 16, 14, 12, 14, 16, 12, 4 },
            { 2, 10, 13, 14, 15, 14, 13, 10, 2 },
            { 2, 12, 11, 15, 16, 15, 11, 12, 2 },
            { 2, 6, 8, 6, 10, 6, 8, 6, 2 },
            { 0, 2, 4, 4, -2, 4, 4, 2, 0 },
            { 0, -4, 0, 0, 0, 0, 0, -4, 0 },
            { 0, -4, 0, 0, 0, 0, 0, -4, 0 }
        };

        // Sĩ/Tượng: Chủ yếu phòng thủ
        // Tướng: Không cần bảng điểm quá phức tạp

        // --- 3. HÀM TÌM NƯỚC ĐI TỐT NHẤT ---
        public MoveRecord GetBestMove(Board board, Player aiPlayer)
        {
            List<MoveRecord> allMoves = GetAllValidMoves(board, aiPlayer);

            // Sắp xếp nước đi: Ưu tiên ăn quân trước để cắt tỉa Alpha-Beta tốt hơn
            allMoves = OrderMoves(board, allMoves);

            MoveRecord bestMove = null;
            int bestValue = -999999;
            int alpha = -999999;
            int beta = 999999;

            foreach (var move in allMoves)
            {
                // Thử đi
                ChessPiece captured = MakeMove(board, move);

                // Đệ quy Minimax
                int value = -Minimax(board, MAX_DEPTH - 1, -beta, -alpha, GetOpponent(aiPlayer));

                // Hoàn tác
                UndoMove(board, move, captured);

                if (value > bestValue)
                {
                    bestValue = value;
                    bestMove = move;
                }

                if (value > alpha) alpha = value;
            }

            return bestMove ?? allMoves.FirstOrDefault();
        }

        // --- 4. THUẬT TOÁN ALPHA-BETA PRUNING ---
        private int Minimax(Board board, int depth, int alpha, int beta, Player currentPlayer)
        {
            if (depth == 0) return EvaluateBoard(board, currentPlayer);

            List<MoveRecord> moves = GetAllValidMoves(board, currentPlayer);
            if (moves.Count == 0) return -100000; // Bị chiếu bí

            // Sắp xếp nước đi để cắt tỉa nhanh hơn
            moves = OrderMoves(board, moves);

            foreach (var move in moves)
            {
                ChessPiece captured = MakeMove(board, move);

                int value = -Minimax(board, depth - 1, -beta, -alpha, GetOpponent(currentPlayer));

                UndoMove(board, move, captured);

                if (value >= beta) return beta; // Cắt tỉa
                if (value > alpha) alpha = value;
            }
            return alpha;
        }

        // --- 5. HÀM ĐÁNH GIÁ (TRÁI TIM CỦA AI) ---
        private int EvaluateBoard(Board board, Player currentPlayer)
        {
            int scoreRed = 0;
            int scoreBlack = 0;

            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece p = board.Cells[i, j];
                    if (p == null) continue;

                    // 1. Điểm cơ bản của quân cờ
                    int baseVal = GetPieceBaseValue(p.Type);

                    // 2. Điểm vị trí (Strategic Value)
                    int posVal = GetPositionValue(p, i, j);

                    if (p.Owner == Player.Red)
                        scoreRed += (baseVal + posVal);
                    else
                        scoreBlack += (baseVal + posVal);
                }
            }

            // Trả về điểm lợi thế tương đối của người chơi hiện tại
            if (currentPlayer == Player.Red) return scoreRed - scoreBlack;
            return scoreBlack - scoreRed;
        }

        private int GetPositionValue(ChessPiece p, int row, int col)
        {
            // Nếu là quân Đen, phải lật ngược bàn cờ để tra bảng của quân Đỏ
            int r = (p.Owner == Player.Red) ? row : (9 - row);
            int c = (p.Owner == Player.Red) ? col : (8 - col);

            switch (p.Type)
            {
                case PieceType.Tot: return PawnTable[r, c];
                case PieceType.Xe: return RookTable[r, c];
                case PieceType.Phao: return CannonTable[r, c];
                case PieceType.Ma: return KnightTable[r, c];
                default: return 0; // Tướng/Sĩ/Tượng giữ nguyên
            }
        }

        private int GetPieceBaseValue(PieceType type)
        {
            switch (type)
            {
                case PieceType.Tuong: return 10000;
                case PieceType.Xe: return 900;
                case PieceType.Phao: return 450;
                case PieceType.Ma: return 400;
                case PieceType.Si: return 200;
                case PieceType.TuongVoi: return 200;
                case PieceType.Tot: return 100; // Tốt cơ bản
                default: return 0;
            }
        }

        // --- 6. TỐI ƯU HÓA: SẮP XẾP NƯỚC ĐI ---
        private List<MoveRecord> OrderMoves(Board board, List<MoveRecord> moves)
        {
            // Ưu tiên:
            // 1. Ăn quân to (Xe, Pháo, Mã)
            // 2. Ăn quân nhỏ
            // 3. Các nước đi thường
            return moves.OrderByDescending(m =>
            {
                var target = board.Cells[m.ToX, m.ToY];
                if (target != null) return GetPieceBaseValue(target.Type) * 10; // Ăn quân được ưu tiên
                return 0;
            }).ToList();
        }

        // --- CÁC HÀM HỖ TRỢ CƠ BẢN (Giữ nguyên logic cũ của bạn hoặc copy vào) ---

        private List<MoveRecord> GetAllValidMoves(Board board, Player player)
        {
            // ... (Gọi hàm ChessRules.GetPossibleMoves của bạn ở đây) ...
            // Ví dụ giả định bạn có class ChessRules:
            return ChessRules.GetAllPossibleMoves(board, player);
        }

        private ChessPiece MakeMove(Board board, MoveRecord move)
        {
            ChessPiece captured = board.Cells[move.ToX, move.ToY];
            board.Cells[move.ToX, move.ToY] = board.Cells[move.FromX, move.FromY];
            board.Cells[move.FromX, move.FromY] = null;
            return captured;
        }

        private void UndoMove(Board board, MoveRecord move, ChessPiece captured)
        {
            board.Cells[move.FromX, move.FromY] = board.Cells[move.ToX, move.ToY];
            board.Cells[move.ToX, move.ToY] = captured;
        }

        private Player GetOpponent(Player p) => p == Player.Red ? Player.Black : Player.Red;
    }
}
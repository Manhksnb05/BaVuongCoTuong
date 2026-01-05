using System;

namespace CoTuongGame
{
    public enum Player { Red, Black, None }
    public enum PieceType { Tuong, Si, TuongVoi, Ma, Xe, Phao, Tot, None }

    public class ChessPiece
    {
        public Player Owner { get; set; }
        public PieceType Type { get; set; }
        public string ImageName { get; set; } // Tên file ảnh (VD: Red_Xe)

        public ChessPiece(Player owner, PieceType type)
        {
            Owner = owner;
            Type = type;
            // Tạo tên file ảnh dựa trên Phe và Loại quân
            ImageName = $"{Owner}_{Type}";
        }
    }

    public class Board
    {
        public ChessPiece[,] Cells = new ChessPiece[10, 9];

        public Board()
        {
            InitBoard();
        }

        public void InitBoard()
        {
            for (int i = 0; i < 10; i++) for (int j = 0; j < 9; j++) Cells[i, j] = null;

            // Setup quân Đen (Ở trên)
            SetupRow(0, Player.Black, PieceType.Xe, PieceType.Ma, PieceType.TuongVoi, PieceType.Si, PieceType.Tuong);
            Cells[2, 1] = new ChessPiece(Player.Black, PieceType.Phao);
            Cells[2, 7] = new ChessPiece(Player.Black, PieceType.Phao);
            for (int j = 0; j < 9; j += 2) Cells[3, j] = new ChessPiece(Player.Black, PieceType.Tot);

            // Setup quân Đỏ (Ở dưới)
            SetupRow(9, Player.Red, PieceType.Xe, PieceType.Ma, PieceType.TuongVoi, PieceType.Si, PieceType.Tuong);
            Cells[7, 1] = new ChessPiece(Player.Red, PieceType.Phao);
            Cells[7, 7] = new ChessPiece(Player.Red, PieceType.Phao);
            for (int j = 0; j < 9; j += 2) Cells[6, j] = new ChessPiece(Player.Red, PieceType.Tot);
        }

        private void SetupRow(int row, Player player, params PieceType[] types)
        {
            Cells[row, 0] = new ChessPiece(player, types[0]); Cells[row, 1] = new ChessPiece(player, types[1]);
            Cells[row, 2] = new ChessPiece(player, types[2]); Cells[row, 3] = new ChessPiece(player, types[3]);
            Cells[row, 4] = new ChessPiece(player, types[4]); Cells[row, 5] = new ChessPiece(player, types[3]);
            Cells[row, 6] = new ChessPiece(player, types[2]); Cells[row, 7] = new ChessPiece(player, types[1]);
            Cells[row, 8] = new ChessPiece(player, types[0]);
        }
    }
}
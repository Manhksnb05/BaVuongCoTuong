using CoTuongGame;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class Form1 : Form
    {
        // ==================================================================================
        // KHU VỰC CẤU HÌNH (HÃY ĐIỀN SỐ BẠN VỪA CĂN CHỈNH VÀO ĐÂY)
        // ==================================================================================

        // 1. Kích thước 1 ô cờ (Số bạn đã chỉnh)
        private int CellSize = 74;

        // 2. Căn lề Trái và Trên (Số bạn đã chỉnh để khớp lưới đỏ)
        // Đây là khoảng cách từ mép ảnh bàn cờ đến quân Xe đen
        private int BoardMarginLeft = 30;
        private int BoardMarginTop = 38;

        // 3. Tắt lưới đỏ đi vì bạn đã chỉnh xong rồi
        private bool ShowDebugGrid = false;

        // ==================================================================================

        // Biến tính toán tự động (Không cần sửa)
        private int startX = 0; // Tọa độ X bắt đầu vẽ bàn cờ
        private int startY = 0; // Tọa độ Y bắt đầu vẽ bàn cờ
        private int boardPixelWidth; // Chiều rộng thực tế của bàn cờ
        private int boardPixelHeight; // Chiều cao thực tế của bàn cờ

        private Board board;
        private Point selectedCell = new Point(-1, -1);
        private Player currentPlayer = Player.Red;
        private Image boardImage;
        private Dictionary<string, Image> pieceImages = new Dictionary<string, Image>();

        public Form1()
        {
            InitializeComponent();

            this.Text = "Đồ Án Cờ Tướng - Full Màn Hình";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(50, 50, 50); // Đổi màu nền ứng dụng sang màu tối cho nổi bàn cờ

            // Tính toán kích thước hiển thị của bàn cờ
            // Công thức: (9 ô ngang + 2 lề) và (10 ô dọc + 2 lề)
            // Nếu bàn cờ bạn thấy bị hụt lề phải/dưới, hãy tăng số nhân lề lên một chút
            boardPixelWidth = (8 * CellSize) + (BoardMarginLeft * 2);
            boardPixelHeight = (9 * CellSize) + (BoardMarginTop * 2);

            // Đặt kích thước mặc định cho cửa sổ to hơn bàn cờ 1 chút
            this.ClientSize = new Size(boardPixelWidth + 100, boardPixelHeight + 100);

            try { LoadResources(); }
            catch { }

            board = new Board();

            // Cập nhật lại vị trí nút bấm khi resize màn hình
            this.Resize += Form1_Resize;

            AddControlButtons();
        }

        private void AddControlButtons()
        {
            Button btnReset = new Button() { Text = "Ván Mới", Size = new Size(100, 40), BackColor = Color.White };
            // Neo nút này vào góc trên phải
            btnReset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReset.Location = new Point(this.ClientSize.Width - 120, 20);
            btnReset.Click += (s, e) => { board.InitBoard(); currentPlayer = Player.Red; selectedCell = new Point(-1, -1); Invalidate(); };
            this.Controls.Add(btnReset);
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            // Khi kéo giãn màn hình -> Vẽ lại để tính toán lại vị trí giữa
            Invalidate();
        }

        private void LoadResources()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            string boardPath = Path.Combine(assetsPath, "board.jpg");
            if (File.Exists(boardPath)) boardImage = Image.FromFile(boardPath);

            foreach (Player p in new[] { Player.Red, Player.Black })
            {
                foreach (PieceType t in Enum.GetValues(typeof(PieceType)))
                {
                    if (t == PieceType.None) continue;
                    string imageName = $"{p}_{t}";
                    string path = Path.Combine(assetsPath, imageName + ".png");
                    if (File.Exists(path)) pieceImages[imageName] = Image.FromFile(path);
                }
            }
        }

        // --- PHẦN VẼ QUAN TRỌNG NHẤT ---
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;

            // 1. TÍNH TOÁN TỌA ĐỘ TRUNG TÂM
            // Lấy (Chiều rộng cửa sổ - Chiều rộng bàn cờ) / 2
            startX = (this.ClientSize.Width - boardPixelWidth) / 2;
            startY = (this.ClientSize.Height - boardPixelHeight) / 2;

            // 2. VẼ ẢNH BÀN CỜ
            if (boardImage != null)
            {
                // Vẽ ảnh tại vị trí trung tâm đã tính
                g.DrawImage(boardImage, startX, startY, boardPixelWidth, boardPixelHeight);
            }

            // 3. VẼ LƯỚI ĐỎ (DEBUG) - Sẽ vẽ đè lên vị trí mới để bạn kiểm tra
            if (ShowDebugGrid)
            {
                Pen redPen = new Pen(Color.Red, 2);
                for (int j = 0; j < 9; j++)
                {
                    int x = startX + BoardMarginLeft + j * CellSize;
                    g.DrawLine(redPen, x, startY, x, startY + boardPixelHeight);
                }
                for (int i = 0; i < 10; i++)
                {
                    int y = startY + BoardMarginTop + i * CellSize;
                    g.DrawLine(redPen, startX, y, startX + boardPixelWidth, y);
                }
            }

            // 4. VẼ QUÂN CỜ
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece piece = board.Cells[i, j];
                    if (piece != null)
                    {
                        DrawPieceImage(g, j, i, piece);
                    }
                }
            }

            // 5. VẼ VIỀN CHỌN
            if (selectedCell.X != -1)
            {
                Pen penSelect = new Pen(Color.Yellow, 3);
                // Cộng thêm startX, startY vào tọa độ vẽ
                int x = startX + BoardMarginLeft + selectedCell.Y * CellSize;
                int y = startY + BoardMarginTop + selectedCell.X * CellSize;
                g.DrawEllipse(penSelect, x - CellSize / 2 + 2, y - CellSize / 2 + 2, CellSize - 4, CellSize - 4);
            }
        }

        private void DrawPieceImage(Graphics g, int col, int row, ChessPiece piece)
        {
            // Tọa độ vẽ = (Tọa độ trung tâm Form) + (Lề ảnh) + (Vị trí hàng cột)
            int centerX = startX + BoardMarginLeft + col * CellSize;
            int centerY = startY + BoardMarginTop + row * CellSize;

            int drawX = centerX - CellSize / 2;
            int drawY = centerY - CellSize / 2;

            if (pieceImages.ContainsKey(piece.ImageName))
            {
                g.DrawImage(pieceImages[piece.ImageName], drawX, drawY, CellSize, CellSize);
            }
        }

        // --- XỬ LÝ CLICK CHUỘT ---
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            // Khi click, phải trừ đi khoảng cách startX, startY để lấy đúng tọa độ bàn cờ
            int clickX = e.X - startX - BoardMarginLeft;
            int clickY = e.Y - startY - BoardMarginTop;

            // Dùng Math.Round để bắt dính vào ô gần nhất
            int col = (int)Math.Round((double)clickX / CellSize);
            int row = (int)Math.Round((double)clickY / CellSize);

            // Các logic còn lại giữ nguyên
            if (col < 0 || col > 8 || row < 0 || row > 9) return;

            if (selectedCell.X == -1)
            {
                ChessPiece p = board.Cells[row, col];
                if (p != null && p.Owner == currentPlayer)
                {
                    selectedCell = new Point(row, col);
                    Invalidate();
                }
            }
            else
            {
                if (selectedCell.X == row && selectedCell.Y == col)
                {
                    selectedCell = new Point(-1, -1); Invalidate(); return;
                }
                ChessPiece target = board.Cells[row, col];
                if (target != null && target.Owner == currentPlayer)
                {
                    selectedCell = new Point(row, col); Invalidate(); return;
                }

                board.Cells[row, col] = board.Cells[selectedCell.X, selectedCell.Y];
                board.Cells[selectedCell.X, selectedCell.Y] = null;
                currentPlayer = (currentPlayer == Player.Red) ? Player.Black : Player.Red;
                selectedCell = new Point(-1, -1);
                Invalidate();
            }
        }
    }
}
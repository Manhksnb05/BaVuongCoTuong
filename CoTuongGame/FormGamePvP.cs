using CoTuongGame;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.Json; // Thêm thư viện này để xử lý JSON

namespace CoTuongGame
{
    public partial class FormGamePvP : Form
    {
        // Danh sách lưu trữ nước đi để Replay
        private List<MoveRecord> matchMoveHistory = new List<MoveRecord>();

        // ==================================================================================
        // 1. CẤU HÌNH & KHAI BÁO BIẾN
        // ==================================================================================
        private bool ShowDebugGrid = false;

        private float OffsetRatioX = 0.48f;
        private float OffsetRatioY = 0.48f;
        private float CellSizeMultiplier = 1.0f;

        // Layout & Tài nguyên
        private int CellSize, BoardPixelWidth, BoardPixelHeight, BoardStartX, BoardStartY, calculatedOffsetX, calculatedOffsetY;
        private Image bgImage, boardImage, titleImage, vsImage;
        private Image avatarPlayer1, avatarPlayer2;
        private Image imgYouWin, imgYouLose, imgDraw;
        private Image iconWinRed, iconWinBlack;

        // Cache ảnh
        private Dictionary<string, Image> originalPieceImages = new Dictionary<string, Image>();
        private Dictionary<string, Bitmap> scaledPieceImages = new Dictionary<string, Bitmap>();

        // Dữ liệu Game
        private Board board;
        private Point selectedCell = new Point(-1, -1);
        private List<Point> validMoves = new List<Point>();

        // --- TÍNH NĂNG MỚI: LƯU VỊ TRÍ CŨ ---
        private Point lastMoveFrom = new Point(-1, -1);
        private Point lastMoveTo = new Point(-1, -1);

        // Phe phái PvP
        private Player player1Side = Player.Red;
        private Player player2Side = Player.Black;
        private Player currentPlayer = Player.Red;
        private bool isFlipped = false;

        // Trạng thái kết thúc
        private bool showResultOverlay = false;
        private MatchResult finalGameResult = MatchResult.None;
        private string finalReason = "";
        private Point kingInCheckPos = new Point(-1, -1);

        // Animation
        private bool isAnimating = false;
        private PieceAnimation currentAnim = null;
        private Bitmap staticLayerSnapshot = null;

        // Timer
        private Timer gameTimer, animationTimer;
        private int maxTimeSeconds;
        private int player1TimeLeft, player2TimeLeft;

        // UI Controls
        private Form parentForm;
        private Button btnPause, btnDraw, btnSurrender;

        // BO3
        private bool isBO3Mode = false;
        private List<MatchResult> p1Results = new List<MatchResult>();
        private List<MatchResult> p2Results = new List<MatchResult>();
        private int currentMatchIndex = 0;

        // ==================================================================================
        // 2. KHỞI TẠO (CONSTRUCTOR)
        // ==================================================================================
        public FormGamePvP(Form parent, bool isBO3)
        {
            InitializeComponent();
            this.parentForm = parent;
            this.isBO3Mode = isBO3;

            // Reset lịch sử khi bắt đầu game mới
            matchMoveHistory = new List<MoveRecord>();

            // Xử lý chọn phe
            if (GameSettings.SideIndex == 1)
            {
                player1Side = Player.Black;
                player2Side = Player.Red;
                isFlipped = true;
            }

            currentPlayer = Player.Red;

            this.Text = "Cờ Tướng - Đối Kháng (PvP)";
            this.Size = new Size(1280, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;

            maxTimeSeconds = GameSettings.GetMinutes() * 60;
            player1TimeLeft = maxTimeSeconds;
            player2TimeLeft = maxTimeSeconds;

            LoadResources();
            if (isBO3Mode) { for (int i = 0; i < 3; i++) { p1Results.Add(MatchResult.None); p2Results.Add(MatchResult.None); } }

            board = new Board();

            gameTimer = new Timer { Interval = 1000 };
            gameTimer.Tick += GameTimer_Tick;
            gameTimer.Start();

            animationTimer = new Timer { Interval = 15 };
            animationTimer.Tick += AnimationTimer_Tick;

            InitializeButtons();

            this.Resize += (s, e) => { CalculateLayout(); if (staticLayerSnapshot != null) staticLayerSnapshot.Dispose(); this.Invalidate(); };
            CalculateLayout();
        }

        // ==================================================================================
        // 3. XỬ LÝ CLICK CHUỘT
        // ==================================================================================
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (showResultOverlay) { HandlePostGameAction(); return; }
            if (isAnimating) return;

            int relativeX = e.X - BoardStartX - calculatedOffsetX + (CellSize / 2);
            int relativeY = e.Y - BoardStartY - calculatedOffsetY + (CellSize / 2);
            int visualCol = relativeX / CellSize;
            int visualRow = relativeY / CellSize;

            if (visualCol < 0 || visualCol > 8 || visualRow < 0 || visualRow > 9) return;

            int logicRow = isFlipped ? (9 - visualRow) : visualRow;
            int logicCol = isFlipped ? (8 - visualCol) : visualCol;

            if (selectedCell.X == -1)
            {
                ChessPiece p = board.Cells[logicRow, logicCol];
                if (p != null && p.Owner == currentPlayer)
                {
                    selectedCell = new Point(logicRow, logicCol);
                    CalculateValidMovesForSelection();
                    this.Invalidate();
                }
            }
            else
            {
                if (selectedCell.X == logicRow && selectedCell.Y == logicCol)
                {
                    selectedCell = new Point(-1, -1); validMoves.Clear(); this.Invalidate(); return;
                }

                ChessPiece target = board.Cells[logicRow, logicCol];
                if (target != null && target.Owner == currentPlayer)
                {
                    selectedCell = new Point(logicRow, logicCol); CalculateValidMovesForSelection(); this.Invalidate(); return;
                }

                Point start = selectedCell;
                Point end = new Point(logicRow, logicCol);

                if (ChessRules.IsValidMove(board.Cells, start, end, currentPlayer))
                {
                    if (ChessRules.SimulateMoveAndCheckSafe(board.Cells, start, end, currentPlayer))
                    {
                        validMoves.Clear();
                        StartMoveAnimation(start, end);
                    }
                    else MessageBox.Show("Nước đi không hợp lệ! Tướng bị chiếu.", "Lỗi");
                }
                else { selectedCell = new Point(-1, -1); validMoves.Clear(); this.Invalidate(); }
            }
        }

        private void CalculateValidMovesForSelection()
        {
            validMoves.Clear();
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    Point end = new Point(i, j);
                    if (ChessRules.IsValidMove(board.Cells, selectedCell, end, currentPlayer) &&
                        ChessRules.SimulateMoveAndCheckSafe(board.Cells, selectedCell, end, currentPlayer))
                    {
                        validMoves.Add(end);
                    }
                }
            }
        }

        // ==================================================================================
        // 4. ANIMATION & FINALIZATION (CẬP NHẬT LastMove & GHI LỊCH SỬ)
        // ==================================================================================
        private void StartMoveAnimation(Point startGrid, Point endGrid)
        {
            PointF startPixel = GetPixelFromGrid(startGrid.X, startGrid.Y);
            PointF endPixel = GetPixelFromGrid(endGrid.X, endGrid.Y);

            currentAnim = new PieceAnimation
            {
                FromGrid = startGrid,
                ToGrid = endGrid,
                StartPixel = startPixel,
                EndPixel = endPixel,
                CurrentPixel = startPixel,
                Piece = board.Cells[startGrid.X, startGrid.Y],
                StartTime = DateTime.Now
            };

            CreateStaticSnapshot(startGrid);
            isAnimating = true;
            animationTimer.Start();
        }

        private void FinalizeMove()
        {
            Point start = currentAnim.FromGrid;
            Point end = currentAnim.ToGrid;

            // 1. Tính toán Notation
            string notation = ChessNotationHelper.GetNotation(
                start.X, start.Y, end.X, end.Y, currentAnim.Piece
            );

            // 2. Tạo MoveRecord
            MoveRecord record = new MoveRecord
            {
                FromX = start.X,
                FromY = start.Y,
                ToX = end.X,
                ToY = end.Y,
                PieceName = currentAnim.Piece.ImageName,
                IsCapture = (board.Cells[end.X, end.Y] != null),
                Notation = notation
            };

            // 3. Lưu vào lịch sử (CHỈ 1 LẦN)
            matchMoveHistory.Add(record);

            // --- CẬP NHẬT BÀN CỜ ---
            board.Cells[end.X, end.Y] = currentAnim.Piece;
            board.Cells[start.X, start.Y] = null;

            lastMoveFrom = start;
            lastMoveTo = end;

            currentAnim = null;
            isAnimating = false;
            selectedCell = new Point(-1, -1);
            validMoves.Clear();
            if (staticLayerSnapshot != null) { staticLayerSnapshot.Dispose(); staticLayerSnapshot = null; }

            Player opponent = (currentPlayer == Player.Red) ? Player.Black : Player.Red;
            if (ChessRules.IsKingInCheck(board.Cells, opponent))
            {
                kingInCheckPos = ChessRules.FindKing(board.Cells, opponent);
                if (ChessRules.IsCheckmate(board.Cells, opponent))
                {
                    this.Invalidate();
                    // PvP: Người vừa đánh thắng, Người kia thua
                    string winnerName = (currentPlayer == Player.Red) ? "QUÂN ĐỎ" : "QUÂN ĐEN";
                    finalReason = $"{winnerName} CHIẾU BÍ!";

                    // Nếu người chơi cầm quân Đỏ -> Thắng, ngược lại -> Thua (Logic tương đối trong PvP)
                    EndGame(MatchResult.Win);
                    return;
                }
            }
            else
            {
                kingInCheckPos = new Point(-1, -1);
            }

            this.Invalidate();
            currentPlayer = opponent;

            // PvP: Reset thời gian cho lượt mới (nếu có tính giờ từng nước)
            // Hoặc chỉ đơn giản là đổi lượt, không gọi RunComputerTurn
        }

        // ==================================================================================
        // 5. HÀM VẼ (RENDER)
        // ==================================================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            if (isAnimating && staticLayerSnapshot != null && !showResultOverlay)
            {
                g.DrawImageUnscaled(staticLayerSnapshot, 0, 0);
                if (currentAnim != null && currentAnim.Piece != null)
                {
                    if (scaledPieceImages.ContainsKey(currentAnim.Piece.ImageName))
                    {
                        using (SolidBrush shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                            g.FillEllipse(shadow, currentAnim.CurrentPixel.X + 8, currentAnim.CurrentPixel.Y + 8, CellSize, CellSize);
                        g.DrawImage(scaledPieceImages[currentAnim.Piece.ImageName], currentAnim.CurrentPixel.X, currentAnim.CurrentPixel.Y);
                    }
                }
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.Low;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            CalculateLayout(g);

            if (bgImage != null) g.DrawImage(bgImage, 0, 0, BoardStartX, this.ClientSize.Height); else g.Clear(Color.FromArgb(20, 30, 40));
            if (boardImage != null) g.DrawImage(boardImage, BoardStartX, BoardStartY, BoardPixelWidth, BoardPixelHeight);

            if (ShowDebugGrid) DrawDebugGrid(g);

            DrawChessBoard(g);
            DrawInfoPanel(g);

            if (showResultOverlay) DrawResultOverlay(g);
        }

        // Tìm hàm DrawChessBoard và thay thế toàn bộ nội dung bên trong:
        private void DrawChessBoard(Graphics g)
        {
            // 1. Vẽ dấu chấm đỏ ở vị trí CŨ (lastMoveFrom) - GIỮ NGUYÊN
            if (lastMoveFrom.X != -1)
            {
                PointF oldPosPixel = GetPixelFromGrid(lastMoveFrom.X, lastMoveFrom.Y);
                using (SolidBrush redDotBrush = new SolidBrush(Color.Red))
                {
                    int dotSize = 14;
                    g.FillEllipse(redDotBrush, oldPosPixel.X + (CellSize - dotSize) / 2, oldPosPixel.Y + (CellSize - dotSize) / 2, dotSize, dotSize);
                }
            }

            // 2. Vẽ tất cả các quân cờ lên bàn - GIỮ NGUYÊN
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece piece = board.Cells[i, j];
                    if (piece != null)
                    {
                        PointF pixel = GetPixelFromGrid(i, j);
                        if (scaledPieceImages.ContainsKey(piece.ImageName)) g.DrawImage(scaledPieceImages[piece.ImageName], pixel.X, pixel.Y);
                    }
                }
            }

            // ============================================================================================
            // --- ĐOẠN CODE MỚI THÊM VÀO: Làm nổi bật quân cờ ở vị trí MỚI (lastMoveTo) ---
            // ============================================================================================
            if (lastMoveTo.X != -1)
            {
                // Lấy tọa độ pixel của vị trí mới
                PointF newPosPixel = GetPixelFromGrid(lastMoveTo.X, lastMoveTo.Y);

                // Sử dụng bút màu Vàng (Gold), độ dày 4px để tạo sự nổi bật
                using (Pen highlightPen = new Pen(Color.Gold, 4))
                {
                    // Vẽ vòng tròn bao quanh quân cờ.
                    // 'offset' là khoảng cách vòng tròn loe ra ngoài so với ô cờ.
                    int offset = 3;
                    g.DrawEllipse(highlightPen,
                        newPosPixel.X - offset,       // X bắt đầu
                        newPosPixel.Y - offset,       // Y bắt đầu
                        CellSize + (offset * 2),      // Chiều rộng vòng tròn
                        CellSize + (offset * 2));     // Chiều cao vòng tròn
                }
            }
            // ============================================================================================


            // 3. Vẽ các nước đi hợp lệ (chấm xanh/vòng xanh) khi chọn quân - GIỮ NGUYÊN
            if (validMoves.Count > 0)
            {
                using (SolidBrush brushGreenDot = new SolidBrush(Color.FromArgb(180, 0, 255, 0)))
                using (Pen penBlueRing = new Pen(Color.Cyan, 3))
                {
                    foreach (Point p in validMoves)
                    {
                        PointF pixel = GetPixelFromGrid(p.X, p.Y);
                        ChessPiece targetPiece = board.Cells[p.X, p.Y];
                        if (targetPiece != null && targetPiece.Owner != currentPlayer)
                        {
                            int ringSize = CellSize + 4;
                            g.DrawEllipse(penBlueRing, pixel.X - 2, pixel.Y - 2, ringSize, ringSize);
                        }
                        else
                        {
                            g.FillEllipse(brushGreenDot, pixel.X + CellSize / 2 - 10, pixel.Y + CellSize / 2 - 10, 20, 20);
                        }
                    }
                }
            }

            // 4. Vẽ khung chọn quanh quân cờ đang click (selectedCell) - GIỮ NGUYÊN
            if (selectedCell.X != -1)
            {
                using (Pen p = new Pen(Color.White, 3))
                {
                    PointF pixel = GetPixelFromGrid(selectedCell.X, selectedCell.Y);
                    int s = CellSize, d = 15;
                    g.DrawLine(p, pixel.X, pixel.Y, pixel.X + d, pixel.Y); g.DrawLine(p, pixel.X, pixel.Y, pixel.X, pixel.Y + d);
                    g.DrawLine(p, pixel.X + s, pixel.Y, pixel.X + s - d, pixel.Y); g.DrawLine(p, pixel.X + s, pixel.Y, pixel.X + s, pixel.Y + d);
                    g.DrawLine(p, pixel.X, pixel.Y + s, pixel.X + d, pixel.Y + s); g.DrawLine(p, pixel.X, pixel.Y + s, pixel.X, pixel.Y + s - d);
                    g.DrawLine(p, pixel.X + s, pixel.Y + s, pixel.X + s - d, pixel.Y + s); g.DrawLine(p, pixel.X + s, pixel.Y + s, pixel.X + s, pixel.Y + s - d);
                }
            }

            // 5. Vẽ vòng đỏ báo động khi Tướng bị chiếu - GIỮ NGUYÊN
            if (kingInCheckPos.X != -1)
            {
                PointF pixel = GetPixelFromGrid(kingInCheckPos.X, kingInCheckPos.Y);
                using (Pen redPen = new Pen(Color.Red, 4)) g.DrawEllipse(redPen, pixel.X, pixel.Y, CellSize, CellSize);
            }
        }

        // ==================================================================================
        // 6. CÁC HÀM PHỤ TRỢ KHÁC
        // ==================================================================================

        private void DrawInfoPanel(Graphics g)
        {
            int centerX = BoardStartX / 2;
            if (titleImage != null)
            {
                int tW = (int)(BoardStartX * 0.8); float ratio = (float)titleImage.Height / titleImage.Width; int tH = (int)(tW * ratio);
                g.DrawImage(titleImage, centerX - tW / 2, (int)(this.ClientSize.Height * 0.05), tW, tH);
            }
            int startInfoY = (int)(this.ClientSize.Height * 0.25);

            DrawPlayerCard(g, centerX, startInfoY, "NGƯỜI CHƠI 2", avatarPlayer2, player2TimeLeft, (currentPlayer == player2Side), p2Results, false);

            int cardHeight = 180, padding = 30, vsSize = 120, vsY = startInfoY + cardHeight + padding;
            if (vsImage != null) g.DrawImage(vsImage, centerX - vsSize / 2, vsY, vsSize, vsSize);
            else { using (Font vsFont = new Font("Impact", 40, FontStyle.Italic)) g.DrawString("VS", vsFont, Brushes.OrangeRed, centerX - 40, vsY + 30); }

            int playerY = vsY + vsSize + padding;
            DrawPlayerCard(g, centerX, playerY, "NGƯỜI CHƠI 1 (BẠN)", avatarPlayer1, player1TimeLeft, (currentPlayer == player1Side), p1Results, true);
        }

        private void DrawPlayerCard(Graphics g, int centerX, int y, string name, Image avatar, int timeLeftSeconds, bool isMyTurn, List<MatchResult> results, bool isPlayer1)
        {
            int cardW = 450, cardH = 180, x = centerX - cardW / 2;
            Rectangle rect = new Rectangle(x, y, cardW, cardH);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(180, 0, 0, 0))) g.FillRectangle(brush, rect);
            using (Pen p = new Pen(isMyTurn ? Color.Lime : Color.Gray, 3)) g.DrawRectangle(p, rect);

            int avaSize = 100, avaX = x + 20, avaY = y + 20;
            GraphicsPath path = new GraphicsPath(); path.AddEllipse(avaX, avaY, avaSize, avaSize); g.SetClip(path);
            if (avatar != null) g.DrawImage(avatar, avaX, avaY, avaSize, avaSize); else g.Clear(Color.Gray);
            g.ResetClip(); g.DrawEllipse(new Pen(Color.White, 2), avaX, avaY, avaSize, avaSize);

            if (isBO3Mode && results != null && results.Count == 3)
            {
                int circleSize = 30, circleGap = 10;
                int circlesStartX = avaX + (avaSize - ((circleSize * 3) + (circleGap * 2))) / 2;
                Player thisSide = isPlayer1 ? player1Side : player2Side;
                Image scoreIcon = (thisSide == Player.Red) ? iconWinRed : iconWinBlack;

                for (int i = 0; i < 3; i++)
                {
                    int circleX = circlesStartX + i * (circleSize + circleGap);
                    Rectangle circleRect = new Rectangle(circleX, avaY + avaSize + 15, circleSize, circleSize);
                    Color circleBg = (i <= currentMatchIndex) ? Color.FromArgb(100, 255, 255, 255) : Color.FromArgb(50, 100, 100, 100);
                    using (SolidBrush b = new SolidBrush(circleBg)) g.FillEllipse(b, circleRect);
                    using (Pen p = new Pen(Color.Silver, 1)) g.DrawEllipse(p, circleRect);
                    if (results[i] == MatchResult.Win || results[i] == MatchResult.Draw) { if (scoreIcon != null) g.DrawImage(scoreIcon, circleRect); }
                }
            }

            int textX = avaX + avaSize + 30;
            using (Font fName = new Font("Arial", 16, FontStyle.Bold)) g.DrawString(name, fName, Brushes.White, textX, y + 30);
            using (Font fLabel = new Font("Arial", 12)) using (Font fTime = new Font("Consolas", 20, FontStyle.Bold))
            {
                int lineY = y + 80;
                string strMaxTime = string.Format("{0:00}:{1:00}", maxTimeSeconds / 60, maxTimeSeconds % 60);
                if (timeLeftSeconds < 0) timeLeftSeconds = 0;
                string strTimeLeft = string.Format("{0:00}:{1:00}", timeLeftSeconds / 60, timeLeftSeconds % 60);
                g.DrawString("Giờ bàn: " + strMaxTime, fLabel, Brushes.LightGray, textX, lineY);
                Brush timeBrush = (timeLeftSeconds < 30) ? Brushes.Red : (isMyTurn ? Brushes.Gold : Brushes.White);
                g.DrawString(strTimeLeft, fTime, timeBrush, textX + 150, lineY - 5);
            }
        }

        private void LoadResources()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                string bgPath = Path.Combine(assetsPath, "game_bg.jpg"); if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);
                string boardPath = Path.Combine(assetsPath, "board.jpg"); if (File.Exists(boardPath)) boardImage = Image.FromFile(boardPath);
                string titlePath = Path.Combine(assetsPath, "title_text.png"); if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath);
                string vsPath = Path.Combine(assetsPath, "vs_icon.png"); if (!File.Exists(vsPath)) vsPath = Path.Combine(assetsPath, "vs_icon.jpg"); if (File.Exists(vsPath)) vsImage = Image.FromFile(vsPath);

                string pAvatarPath = Path.Combine(assetsPath, "avatar_player.png"); if (File.Exists(pAvatarPath)) avatarPlayer1 = Image.FromFile(pAvatarPath);
                string p2AvatarPath = Path.Combine(assetsPath, "avatar_player2.png"); if (!File.Exists(p2AvatarPath)) p2AvatarPath = Path.Combine(assetsPath, "avatar_bot.png"); if (File.Exists(p2AvatarPath)) avatarPlayer2 = Image.FromFile(p2AvatarPath);

                string winPath = Path.Combine(assetsPath, "you_win.png"); if (File.Exists(winPath)) imgYouWin = Image.FromFile(winPath);
                string losePath = Path.Combine(assetsPath, "you_lose.png"); if (File.Exists(losePath)) imgYouLose = Image.FromFile(losePath);
                string drawPath = Path.Combine(assetsPath, "draw.png"); if (!File.Exists(drawPath)) drawPath = Path.Combine(assetsPath, "you_draw.png"); if (File.Exists(drawPath)) imgDraw = Image.FromFile(drawPath);
                string redWinPath = Path.Combine(assetsPath, "Red_Tuong.png"); if (File.Exists(redWinPath)) iconWinRed = Image.FromFile(redWinPath);
                string blackWinPath = Path.Combine(assetsPath, "Black_Tuong.png"); if (File.Exists(blackWinPath)) iconWinBlack = Image.FromFile(blackWinPath);

                foreach (Player p in new[] { Player.Red, Player.Black }) { foreach (PieceType t in Enum.GetValues(typeof(PieceType))) { if (t == PieceType.None) continue; string imageName = $"{p}_{t}"; string path = Path.Combine(assetsPath, imageName + ".png"); if (File.Exists(path)) originalPieceImages[imageName] = Image.FromFile(path); } }
            }
            catch { }
        }

        private void CalculateLayout(Graphics g = null)
        {
            BoardPixelHeight = this.ClientSize.Height; float boardRatio = (boardImage != null) ? (float)boardImage.Width / boardImage.Height : 0.9f; BoardPixelWidth = (int)(BoardPixelHeight * boardRatio); BoardStartX = this.ClientSize.Width - BoardPixelWidth; BoardStartY = 0;
            float totalVerticalUnits = 9.0f + (OffsetRatioY * 2); int newCellSize = (int)((BoardPixelHeight / totalVerticalUnits) * CellSizeMultiplier);
            if (newCellSize != CellSize) { CellSize = newCellSize; calculatedOffsetX = (int)(CellSize * OffsetRatioX); calculatedOffsetY = (int)(CellSize * OffsetRatioY); GenerateScaledImages(); }
            int leftPanelCenter = BoardStartX / 2; int buttonsY = this.ClientSize.Height - 60; int gap = 20; int startBtnX = leftPanelCenter - ((140 * 3) + (gap * 2)) / 2;
            if (btnPause != null) btnPause.Location = new Point(startBtnX, buttonsY);
            if (btnDraw != null) btnDraw.Location = new Point(startBtnX + 140 + gap, buttonsY);
            if (btnSurrender != null) btnSurrender.Location = new Point(startBtnX + (140 + gap) * 2, buttonsY);
        }
        private void GenerateScaledImages() { foreach (var img in scaledPieceImages.Values) img.Dispose(); scaledPieceImages.Clear(); foreach (var kvp in originalPieceImages) { if (CellSize > 0) { Bitmap scaled = new Bitmap(CellSize, CellSize); using (Graphics g = Graphics.FromImage(scaled)) { g.SmoothingMode = SmoothingMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(kvp.Value, 0, 0, CellSize, CellSize); } scaledPieceImages.Add(kvp.Key, scaled); } } }
        private void CreateStaticSnapshot(Point excludePos) { if (staticLayerSnapshot != null) staticLayerSnapshot.Dispose(); staticLayerSnapshot = new Bitmap(this.ClientSize.Width, this.ClientSize.Height); using (Graphics g = Graphics.FromImage(staticLayerSnapshot)) { g.SmoothingMode = SmoothingMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; if (bgImage != null) g.DrawImage(bgImage, 0, 0, BoardStartX, this.ClientSize.Height); else g.Clear(Color.FromArgb(20, 30, 40)); if (boardImage != null) g.DrawImage(boardImage, BoardStartX, BoardStartY, BoardPixelWidth, BoardPixelHeight); if (ShowDebugGrid) DrawDebugGrid(g); for (int i = 0; i < 10; i++) { for (int j = 0; j < 9; j++) { if (i == excludePos.X && j == excludePos.Y) continue; ChessPiece piece = board.Cells[i, j]; if (piece != null) { PointF pixel = GetPixelFromGrid(i, j); if (scaledPieceImages.ContainsKey(piece.ImageName)) g.DrawImage(scaledPieceImages[piece.ImageName], pixel.X, pixel.Y); } } } DrawInfoPanel(g); } }
        private void AnimationTimer_Tick(object sender, EventArgs e) { if (currentAnim == null) return; float elapsed = (float)(DateTime.Now - currentAnim.StartTime).TotalMilliseconds; float t = Math.Min(1.0f, elapsed / currentAnim.Duration); float easedT = 1 - (float)Math.Pow(1 - t, 3); if (t >= 1.0f) { animationTimer.Stop(); FinalizeMove(); } else { float x = currentAnim.StartPixel.X + (currentAnim.EndPixel.X - currentAnim.StartPixel.X) * easedT; float y = currentAnim.StartPixel.Y + (currentAnim.EndPixel.Y - currentAnim.StartPixel.Y) * easedT; currentAnim.CurrentPixel = new PointF(x, y); this.Invalidate(new Rectangle(BoardStartX, 0, BoardPixelWidth, BoardPixelHeight)); } }
        private int visualRow(int y) { return (y - BoardStartY - calculatedOffsetY + (CellSize / 2)) / CellSize; }
        private int visualCol(int x) { return (x - BoardStartX - calculatedOffsetX + (CellSize / 2)) / CellSize; }
        private PointF GetPixelFromGrid(int row, int col) { int drawRow = isFlipped ? (9 - row) : row; int drawCol = isFlipped ? (8 - col) : col; float drawX = (BoardStartX + calculatedOffsetX + drawCol * CellSize) - (CellSize / 2); float drawY = (BoardStartY + calculatedOffsetY + drawRow * CellSize) - (CellSize / 2); return new PointF(drawX, drawY); }
        private void GameTimer_Tick(object sender, EventArgs e) { if (isAnimating || showResultOverlay) return; if (currentPlayer == player1Side) { player1TimeLeft--; if (player1TimeLeft <= 0) HandleTimeout(player1Side); } else { player2TimeLeft--; if (player2TimeLeft <= 0) HandleTimeout(player2Side); } if (!showResultOverlay) this.Invalidate(new Rectangle(0, 0, BoardStartX, this.ClientSize.Height)); }
        private void HandleTimeout(Player timeoutPlayer) { gameTimer.Stop(); Player opponent = (timeoutPlayer == player1Side) ? player2Side : player1Side; bool p1Win = (opponent == player1Side); if (HasAttackingPieces(opponent)) { finalReason = p1Win ? "Đối thủ hết giờ!" : "Bạn đã hết giờ!"; EndGame(p1Win ? MatchResult.Win : MatchResult.Loss); } else { finalReason = "Hết giờ - HÒA"; EndGame(MatchResult.Draw); } }
        private bool HasAttackingPieces(Player player) { for (int i = 0; i < 10; i++) for (int j = 0; j < 9; j++) { ChessPiece p = board.Cells[i, j]; if (p != null && p.Owner == player) { if (p.Type == PieceType.Xe || p.Type == PieceType.Phao || p.Type == PieceType.Ma || p.Type == PieceType.Tot) return true; } } return false; }

        private void EndGame(MatchResult p1Result)
        {
            gameTimer.Stop();

            // --- LƯU DATABASE ---
            try
            {
                DatabaseService.SaveReplay("PvP", p1Result.ToString(), "Người chơi 2", matchMoveHistory.Count, matchMoveHistory);
            }
            catch { /* Bỏ qua lỗi DB để không crash game */ }
            // --------------------

            finalGameResult = p1Result;
            showResultOverlay = true;
            if (isBO3Mode)
            {
                p1Results[currentMatchIndex] = p1Result;
                if (p1Result == MatchResult.Win)
                    p2Results[currentMatchIndex] = MatchResult.Loss;
                else if (p1Result == MatchResult.Loss)
                    p2Results[currentMatchIndex] = MatchResult.Win;
                else p2Results[currentMatchIndex] = MatchResult.Draw;
            }
            this.Invalidate();
        }

        private void HandlePostGameAction() { showResultOverlay = false; if (isBO3Mode) { int p1Wins = p1Results.Count(r => r == MatchResult.Win); int p2Wins = p2Results.Count(r => r == MatchResult.Win); if (p1Wins >= 2 || p2Wins >= 2 || currentMatchIndex >= 2) { string msg = p1Wins > p2Wins ? "P1 THẮNG CHUNG CUỘC!" : (p2Wins > p1Wins ? "P2 THẮNG CHUNG CUỘC!" : "HÒA"); MessageBox.Show(msg); this.Close(); if (parentForm != null) parentForm.Show(); } else { currentMatchIndex++; board = new Board(); currentPlayer = Player.Red; player1TimeLeft = maxTimeSeconds; player2TimeLeft = maxTimeSeconds; gameTimer.Start(); if (staticLayerSnapshot != null) { staticLayerSnapshot.Dispose(); staticLayerSnapshot = null; } this.Invalidate(); } } else { this.Close(); if (parentForm != null) parentForm.Show(); } }
        private void InitializeButtons()
        {
            Button btnBack = CreateFunctionButton("↩ QUAY LẠI", Color.DimGray); btnBack.Size = new Size(120, 40); btnBack.Location = new Point(20, 20);
            btnBack.Click += (s, e) => { if (isBO3Mode && currentMatchIndex < 2 && p1Results.Count(r => r != MatchResult.None) > 0) { if (MessageBox.Show("Thoát ra sẽ bị xử thua. Tiếp tục?", "Cảnh báo", MessageBoxButtons.YesNo) == DialogResult.No) return; } gameTimer.Stop(); this.Hide(); if (parentForm != null) parentForm.Show(); };
            this.Controls.Add(btnBack);
            btnPause = CreateFunctionButton("TẠM DỪNG", Color.DarkGoldenrod); btnPause.Click += (s, e) => { if (gameTimer.Enabled) { gameTimer.Stop(); btnPause.Text = "TIẾP TỤC"; } else { gameTimer.Start(); btnPause.Text = "TẠM DỪNG"; } }; this.Controls.Add(btnPause);
            btnDraw = CreateFunctionButton("CẦU HÒA", Color.Teal);
            btnDraw.Click += (s, e) => { if (showResultOverlay) return; string req = (currentPlayer == player1Side) ? "Người chơi 1" : "Người chơi 2"; if (MessageBox.Show($"{req} muốn cầu hòa. Đồng ý?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes) { finalReason = "Thỏa thuận Hòa"; EndGame(MatchResult.Draw); } else MessageBox.Show("Đối thủ không đồng ý!", "Từ chối"); }; this.Controls.Add(btnDraw);
            btnSurrender = CreateFunctionButton("XIN THUA", Color.Firebrick);
            btnSurrender.Click += (s, e) => { if (showResultOverlay) return; string req = (currentPlayer == player1Side) ? "Người chơi 1" : "Người chơi 2"; if (MessageBox.Show($"{req} muốn xin thua?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes) { MatchResult res = (currentPlayer == player1Side) ? MatchResult.Loss : MatchResult.Win; EndGame(res); } }; this.Controls.Add(btnSurrender);
        }
        private Button CreateFunctionButton(string text, Color color) { return new Button { Text = text, Size = new Size(140, 50), BackColor = color, ForeColor = Color.White, Font = new Font("Arial", 12, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; }
        private void DrawResultOverlay(Graphics g) { using (SolidBrush dimBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(dimBrush, this.ClientRectangle); Image imgToShow = null; if (finalGameResult == MatchResult.Win) imgToShow = imgYouWin; else if (finalGameResult == MatchResult.Loss) imgToShow = imgYouLose; else if (finalGameResult == MatchResult.Draw) imgToShow = imgDraw; if (imgToShow != null) { int imgW = 800; float ratio = (float)imgToShow.Height / imgToShow.Width; int imgH = (int)(imgW * ratio); int x = (this.ClientSize.Width - imgW) / 2; int y = (this.ClientSize.Height - imgH) / 2; g.DrawImage(imgToShow, x, y, imgW, imgH); } else { string text = (finalGameResult == MatchResult.Win) ? "WIN" : "LOSE"; using (Font f = new Font("Impact", 72)) { SizeF s = g.MeasureString(text, f); g.DrawString(text, f, Brushes.White, (this.Width - s.Width) / 2, (this.Height - s.Height) / 2); } } if (!string.IsNullOrEmpty(finalReason)) { using (Font f = new Font("Arial", 24)) { SizeF s = g.MeasureString(finalReason, f); g.DrawString(finalReason, f, Brushes.White, (this.Width - s.Width) / 2, (this.Height / 2) + 150); } } }
        private void DrawDebugGrid(Graphics g) { using (Pen redPen = new Pen(Color.Red, 2)) { for (int j = 0; j < 9; j++) { float x = BoardStartX + calculatedOffsetX + j * CellSize; g.DrawLine(redPen, x, BoardStartY, x, BoardStartY + BoardPixelHeight); } for (int i = 0; i < 10; i++) { float y = BoardStartY + calculatedOffsetY + i * CellSize; g.DrawLine(redPen, BoardStartX, y, BoardStartX + BoardPixelWidth, y); } } }
    }
}
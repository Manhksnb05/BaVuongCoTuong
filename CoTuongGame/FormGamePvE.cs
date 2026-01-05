using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.Json;
using CoTuongGame.Models;

namespace CoTuongGame
{
    public enum MatchResult { None, Win, Loss, Draw }

    public class PieceAnimation
    {
        public Point FromGrid { get; set; }
        public Point ToGrid { get; set; }
        public PointF StartPixel { get; set; }
        public PointF EndPixel { get; set; }
        public PointF CurrentPixel { get; set; }
        public ChessPiece Piece { get; set; }
        public DateTime StartTime { get; set; }
        public float Duration { get; set; } = 200f; // Tốc độ bay (ms)
    }
    public partial class FormGamePvE : Form
    {
        // 1. KHAI BÁO BIẾN
        private List<MoveRecord> matchMoveHistory = new List<MoveRecord>();

        private bool ShowDebugGrid = false;
        private float OffsetRatioX = 0.48f;
        private float OffsetRatioY = 0.48f;
        private float CellSizeMultiplier = 1.0f;

        // Layout & Tài nguyên
        private int CellSize, BoardPixelWidth, BoardPixelHeight, BoardStartX, BoardStartY, calculatedOffsetX, calculatedOffsetY;
        private Image bgImage, boardImage, titleImage, avatarPlayer, avatarBot, vsImage;
        private Image imgYouWin, imgYouLose, imgDraw;
        private Dictionary<string, Image> originalPieceImages = new Dictionary<string, Image>();
        private Dictionary<string, Bitmap> scaledPieceImages = new Dictionary<string, Bitmap>();

        private Board board;
        private Point selectedCell = new Point(-1, -1);
        private List<Point> validMoves = new List<Point>();

        private Point lastMoveFrom = new Point(-1, -1);
        private Point lastMoveTo = new Point(-1, -1);

        private Player humanPlayer = Player.Red;
        private Player computerPlayer = Player.Black;
        private Player currentPlayer = Player.Red;
        private bool isComputerThinking = false;
        private bool isFlipped = false;

        private bool showResultOverlay = false;
        private MatchResult finalGameResult = MatchResult.None;
        private string finalReason = "";
        private Point kingInCheckPos = new Point(-1, -1);

        private bool isAnimating = false;
        private PieceAnimation currentAnim = null;
        private Bitmap staticLayerSnapshot = null;

        private XiangqiAI aiEngine = new XiangqiAI();
        private Timer gameTimer, animationTimer;
        private int maxTimeSeconds, playerTimeLeft, botTimeLeft;

        private Form parentForm;
        private Button btnPause, btnDraw, btnSurrender;

        // --- CÁC BIẾN CHẾ ĐỘ CHƠI ---
        private bool isBO3Mode = false;
        private bool isTournamentMatch = false;
        private bool isTrainingMode = false; // Chế độ Luyện Tập

        private List<MatchResult> playerResults = new List<MatchResult>();
        private List<MatchResult> botResults = new List<MatchResult>();
        private int currentMatchIndex = 0;
        private Image iconWinRed, iconWinBlack;

        // ==================================================================================
        // 2. CONSTRUCTOR (Đã thêm tham số isTraining)
        // ==================================================================================
        public FormGamePvE(Form parent, bool isBO3, bool isTournament = false, bool isTraining = false)
        {
            InitializeComponent();
            this.parentForm = parent;
            this.isBO3Mode = isBO3;
            this.isTournamentMatch = isTournament;
            this.isTrainingMode = isTraining;

            matchMoveHistory = new List<MoveRecord>();

            if (isTournamentMatch)
            {
                GameSettings.Difficulty = TournamentData.GetDifficultyForCurrentRound();
            }

            if (GameSettings.SideIndex == 1) { humanPlayer = Player.Black; computerPlayer = Player.Red; isFlipped = true; }
            else if (GameSettings.SideIndex == 2) { if (new Random().Next(0, 2) == 1) { humanPlayer = Player.Black; computerPlayer = Player.Red; isFlipped = true; } }
            currentPlayer = Player.Red;

            // Đổi tiêu đề
            this.Text = isTrainingMode ? "Bá Vương Cờ Tướng - Luyện Tập" : "Bá Vương Cờ Tướng - PvE";
            this.Size = new Size(1280, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;

            // Nếu Luyện tập thì không cần giới hạn thời gian (để số cực lớn)
            maxTimeSeconds = isTrainingMode ? 999999 : (GameSettings.GetMinutes() * 60);
            playerTimeLeft = maxTimeSeconds;
            botTimeLeft = maxTimeSeconds;

            LoadResources();
            if (isBO3Mode) { for (int i = 0; i < 3; i++) { playerResults.Add(MatchResult.None); botResults.Add(MatchResult.None); } }

            board = new Board();

            gameTimer = new Timer { Interval = 1000 };
            gameTimer.Tick += GameTimer_Tick;
            // Nếu Luyện tập thì không cần Start timer đếm ngược (hoặc start để update UI nhưng không trừ giờ)
            if (!isTrainingMode) gameTimer.Start();

            animationTimer = new Timer { Interval = 15 };
            animationTimer.Tick += AnimationTimer_Tick;

            InitializeButtons();

            this.Resize += (s, e) => { CalculateLayout(); if (staticLayerSnapshot != null) staticLayerSnapshot.Dispose(); this.Invalidate(); };
            CalculateLayout();

            if (computerPlayer == Player.Red) RunComputerTurn();
        }

        // ==================================================================================
        // 3. LOGIC GAME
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

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (currentAnim == null) return;
            float elapsed = (float)(DateTime.Now - currentAnim.StartTime).TotalMilliseconds;
            float t = Math.Min(1.0f, elapsed / currentAnim.Duration);
            float easedT = 1 - (float)Math.Pow(1 - t, 3);

            if (t >= 1.0f) { animationTimer.Stop(); FinalizeMove(); }
            else
            {
                float x = currentAnim.StartPixel.X + (currentAnim.EndPixel.X - currentAnim.StartPixel.X) * easedT;
                float y = currentAnim.StartPixel.Y + (currentAnim.EndPixel.Y - currentAnim.StartPixel.Y) * easedT;
                currentAnim.CurrentPixel = new PointF(x, y);
                this.Invalidate();
            }
        }

        private void FinalizeMove()
        {
            Point start = currentAnim.FromGrid;
            Point end = currentAnim.ToGrid;

            // 1. Tính toán Notation (Ký hiệu biên bản)
            string notation = ChessNotationHelper.GetNotation(
                start.X, start.Y, end.X, end.Y, currentAnim.Piece
            );

            // 2. Tạo đối tượng MoveRecord (CHỈ TẠO 1 LẦN)
            MoveRecord record = new MoveRecord
            {
                FromX = start.X,
                FromY = start.Y,
                ToX = end.X,
                ToY = end.Y,
                PieceName = currentAnim.Piece.ImageName,
                IsCapture = (board.Cells[end.X, end.Y] != null), // Kiểm tra có ăn quân không
                Notation = notation // Lưu chuỗi ký hiệu vào
            };

            // 3. Lưu vào lịch sử (CHỈ ADD 1 LẦN DUY NHẤT)
            matchMoveHistory.Add(record);

            // --- CÁC LOGIC CẬP NHẬT BÀN CỜ GIỮ NGUYÊN BÊN DƯỚI ---

            // Cập nhật vị trí quân cờ trên bàn logic
            board.Cells[end.X, end.Y] = currentAnim.Piece;
            board.Cells[start.X, start.Y] = null;

            // Lưu vết để vẽ dấu chấm đỏ/vàng
            lastMoveFrom = start;
            lastMoveTo = end;

            // Reset hoạt ảnh
            currentAnim = null;
            isAnimating = false;
            selectedCell = new Point(-1, -1);
            validMoves.Clear();
            if (staticLayerSnapshot != null) { staticLayerSnapshot.Dispose(); staticLayerSnapshot = null; }

            // Kiểm tra Chiếu / Chiếu bí
            Player opponent = (currentPlayer == Player.Red) ? Player.Black : Player.Red;
            if (ChessRules.IsKingInCheck(board.Cells, opponent))
            {
                kingInCheckPos = ChessRules.FindKing(board.Cells, opponent);
                if (ChessRules.IsCheckmate(board.Cells, opponent))
                {
                    this.Invalidate();
                    finalReason = (opponent == computerPlayer) ? "Bạn đã chiếu bí đối phương!" : "Bạn đã bị chiếu bí!";
                    EndGame(opponent == computerPlayer ? MatchResult.Win : MatchResult.Loss);
                    return;
                }
            }
            else
            {
                kingInCheckPos = new Point(-1, -1);
            }

            this.Invalidate();

            // Đổi lượt
            currentPlayer = opponent;

            // Nếu đến lượt máy thì cho máy chạy
            if (currentPlayer == computerPlayer) RunComputerTurn();
        }

        // ==================================================================================
        // 4. VẼ GIAO DIỆN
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

            if (bgImage != null) g.DrawImage(bgImage, 0, 0, BoardStartX, this.ClientSize.Height);
            else g.Clear(Color.FromArgb(20, 30, 40));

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
        // 5. CÁC HÀM HỖ TRỢ & LOGIC TRAINING
        // ==================================================================================

        private void InitializeButtons()
        {
            Button btnBack = CreateFunctionButton("↩ QUAY LẠI", Color.DimGray); btnBack.Size = new Size(120, 40); btnBack.Location = new Point(20, 20);
            btnBack.Click += (s, e) => {
                if (isTournamentMatch)
                {
                    if (MessageBox.Show("Thoát giải sẽ bị tính là thua. Tiếp tục?", "Cảnh báo", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        TournamentData.Reset(); DatabaseService.SaveTournamentState(); this.Close(); if (parentForm is FormTournamentBracket) parentForm.Close();
                        foreach (Form f in Application.OpenForms) if (f is FormTournament) { f.Show(); f.WindowState = FormWindowState.Maximized; break; }
                    }
                    return;
                }
                if (isBO3Mode && currentMatchIndex < 2 && playerResults.Count(r => r != MatchResult.None) > 0) { if (MessageBox.Show("Thoát ra sẽ bị xử thua chuỗi BO3. Tiếp tục?", "Cảnh báo", MessageBoxButtons.YesNo) == DialogResult.No) return; }
                gameTimer.Stop(); this.Hide(); if (parentForm != null) parentForm.Show();
            };
            this.Controls.Add(btnBack);

            // NÚT 2: TẠM DỪNG HOẶC ĐI LẠI
            if (isTrainingMode)
            {
                btnPause = CreateFunctionButton("⏮ ĐI LẠI", Color.DarkCyan);
                btnPause.Click += (s, e) => UndoLastRound(); // Gọi hàm Undo
            }
            else
            {
                btnPause = CreateFunctionButton("TẠM DỪNG", Color.DarkGoldenrod);
                btnPause.Click += (s, e) => { if (gameTimer.Enabled) { gameTimer.Stop(); btnPause.Text = "TIẾP TỤC"; } else { gameTimer.Start(); btnPause.Text = "TẠM DỪNG"; } };
            }
            this.Controls.Add(btnPause);

            if (!isTournamentMatch && !isTrainingMode)
            {
                btnDraw = CreateFunctionButton("CẦU HÒA", Color.Teal);
                btnDraw.Click += (s, e) => { if (showResultOverlay) return; if (MessageBox.Show("Cầu Hòa?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes) { Random rnd = new Random(); if (rnd.Next(0, 2) == 0) MessageBox.Show("Máy từ chối!"); else { MessageBox.Show("Máy chấp nhận!"); EndGame(MatchResult.Draw); } } };
                this.Controls.Add(btnDraw);
            }

            btnSurrender = CreateFunctionButton("XIN THUA", Color.Firebrick);
            btnSurrender.Click += (s, e) => { if (MessageBox.Show("Bạn muốn xin thua?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes) EndGame(MatchResult.Loss); };
            this.Controls.Add(btnSurrender);
        }

        // --- LOGIC ĐI LẠI (UNDO) CHO TRAINING ---
        private void UndoLastRound()
        {
            if (isComputerThinking || isAnimating) return; // Không undo khi máy đang nghĩ hoặc đang đi

            // Phải có ít nhất 2 nước (1 của mình, 1 của máy) mới Undo được vòng tròn
            // Hoặc nếu vừa đánh xong mà máy chưa kịp đi (hiếm), thì undo 1 nước
            if (matchMoveHistory.Count < 2)
            {
                MessageBox.Show("Không thể đi lại nữa!", "Thông báo");
                return;
            }

            // 1. Xóa 2 nước đi cuối cùng trong lịch sử
            matchMoveHistory.RemoveAt(matchMoveHistory.Count - 1); // Nước của Bot
            matchMoveHistory.RemoveAt(matchMoveHistory.Count - 1); // Nước của Player

            // 2. Reset bàn cờ về ban đầu
            board = new Board();

            // 3. Tua lại toàn bộ nước đi còn lại
            foreach (var move in matchMoveHistory)
            {
                ChessPiece p = board.Cells[move.FromX, move.FromY];
                if (p != null)
                {
                    board.Cells[move.ToX, move.ToY] = p;
                    board.Cells[move.FromX, move.FromY] = null;
                }
            }

            // 4. Cập nhật Visual (vị trí chấm đỏ)
            if (matchMoveHistory.Count > 0)
            {
                var last = matchMoveHistory.Last();
                lastMoveFrom = new Point(last.FromX, last.FromY);
                lastMoveTo = new Point(last.ToX, last.ToY);
            }
            else
            {
                lastMoveFrom = new Point(-1, -1);
                lastMoveTo = new Point(-1, -1);
            }

            // 5. Đảm bảo lượt đi về lại Người chơi
            currentPlayer = humanPlayer;
            kingInCheckPos = new Point(-1, -1);
            selectedCell = new Point(-1, -1);
            validMoves.Clear();

            this.Invalidate();
        }

        private Button CreateFunctionButton(string text, Color color) { return new Button { Text = text, Size = new Size(140, 50), BackColor = color, ForeColor = Color.White, Font = new Font("Arial", 12, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; }

        private void DrawPlayerCard(Graphics g, int centerX, int y, string name, Image avatar, int timeLeftSeconds, bool isPlayer, List<MatchResult> results)
        {
            int cardW = 550, cardH = 180, x = centerX - cardW / 2;
            Rectangle rect = new Rectangle(x, y, cardW, cardH);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(180, 0, 0, 0))) g.FillRectangle(brush, rect);
            bool isMyTurn = (isPlayer && currentPlayer == humanPlayer) || (!isPlayer && currentPlayer == computerPlayer);
            using (Pen p = new Pen(isMyTurn ? Color.Lime : Color.Gray, 3)) g.DrawRectangle(p, rect);

            int avaSize = 100, avaX = x + 20, avaY = y + 20;
            GraphicsPath path = new GraphicsPath(); path.AddEllipse(avaX, avaY, avaSize, avaSize); g.SetClip(path);
            if (avatar != null) g.DrawImage(avatar, avaX, avaY, avaSize, avaSize); else g.Clear(Color.Gray);
            g.ResetClip(); g.DrawEllipse(new Pen(Color.White, 2), avaX, avaY, avaSize, avaSize);

            if (isBO3Mode && results != null && results.Count == 3)
            {
                int circleSize = 30, circleGap = 10, circlesY = avaY + avaSize + 15;
                int totalCirclesWidth = (circleSize * 3) + (circleGap * 2);
                int circlesStartX = avaX + (avaSize - totalCirclesWidth) / 2;
                for (int i = 0; i < 3; i++)
                {
                    int circleX = circlesStartX + i * (circleSize + circleGap);
                    Rectangle circleRect = new Rectangle(circleX, circlesY, circleSize, circleSize);
                    Color circleBg = (i <= currentMatchIndex) ? Color.FromArgb(100, 255, 255, 255) : Color.FromArgb(50, 100, 100, 100);
                    using (SolidBrush b = new SolidBrush(circleBg)) g.FillEllipse(b, circleRect);
                    using (Pen p = new Pen(Color.Silver, 1)) g.DrawEllipse(p, circleRect);
                    Image iconToDraw = null;
                    if (results[i] == MatchResult.Win) iconToDraw = isPlayer ? iconWinRed : iconWinBlack;
                    else if (results[i] == MatchResult.Draw) { iconToDraw = isPlayer ? iconWinRed : iconWinBlack; circleRect.Inflate(-3, -3); }
                    if (iconToDraw != null) g.DrawImage(iconToDraw, circleRect);
                }
            }

            int textX = avaX + avaSize + 30;
            using (Font fName = new Font("Arial", 16, FontStyle.Bold)) g.DrawString(name, fName, Brushes.White, textX, y + 30);

            // --- SỬA HIỂN THỊ GIỜ CHO TRAINING ---
            using (Font fLabel = new Font("Arial", 12)) using (Font fTime = new Font("Consolas", 20, FontStyle.Bold))
            {
                int lineY = y + 80;

                if (isTrainingMode)
                {
                    g.DrawString("Thời gian: TỰ DO", fLabel, Brushes.LightGray, textX, lineY);
                    g.DrawString("∞", new Font("Arial", 30, FontStyle.Bold), Brushes.Gold, textX + 150, lineY - 10);
                }
                else
                {
                    string strMaxTime = string.Format("{0:00}:{1:00}", maxTimeSeconds / 60, maxTimeSeconds % 60);
                    if (timeLeftSeconds < 0) timeLeftSeconds = 0;
                    string strTimeLeft = string.Format("{0:00}:{1:00}", timeLeftSeconds / 60, timeLeftSeconds % 60);
                    g.DrawString("Giờ bàn: " + strMaxTime, fLabel, Brushes.LightGray, textX, lineY);
                    Brush timeBrush = (timeLeftSeconds < 30) ? Brushes.Red : (isMyTurn ? Brushes.Gold : Brushes.White);
                    g.DrawString(strTimeLeft, fTime, timeBrush, textX + 150, lineY - 5);
                }
            }
        }

        // --- CÁC HÀM KHÁC GIỮ NGUYÊN ---
        private void CalculateLayout(Graphics g = null) { BoardPixelHeight = this.ClientSize.Height; float boardRatio = (boardImage != null) ? (float)boardImage.Width / boardImage.Height : 0.9f; BoardPixelWidth = (int)(BoardPixelHeight * boardRatio); BoardStartX = this.ClientSize.Width - BoardPixelWidth; BoardStartY = 0; float totalVerticalUnits = 9.0f + (OffsetRatioY * 2); int newCellSize = (int)((BoardPixelHeight / totalVerticalUnits) * CellSizeMultiplier); if (newCellSize != CellSize) { CellSize = newCellSize; calculatedOffsetX = (int)(CellSize * OffsetRatioX); calculatedOffsetY = (int)(CellSize * OffsetRatioY); GenerateScaledImages(); } int leftPanelCenter = BoardStartX / 2; int buttonsY = this.ClientSize.Height - 60; int gap = 20; int btnWidth = 140; if (isTournamentMatch) { int totalW = (btnWidth * 2) + gap; int startX = leftPanelCenter - (totalW / 2); if (btnPause != null) btnPause.Location = new Point(startX, buttonsY); if (btnSurrender != null) btnSurrender.Location = new Point(startX + btnWidth + gap, buttonsY); if (btnDraw != null) btnDraw.Visible = false; } else if (isTrainingMode) { int totalW = (btnWidth * 2) + gap; int startX = leftPanelCenter - (totalW / 2); if (btnPause != null) btnPause.Location = new Point(startX, buttonsY); if (btnSurrender != null) btnSurrender.Location = new Point(startX + btnWidth + gap, buttonsY); if (btnDraw != null) btnDraw.Visible = false; } else { int totalW = (btnWidth * 3) + (gap * 2); int startX = leftPanelCenter - (totalW / 2); if (btnPause != null) btnPause.Location = new Point(startX, buttonsY); if (btnDraw != null) { btnDraw.Visible = true; btnDraw.Location = new Point(startX + btnWidth + gap, buttonsY); } if (btnSurrender != null) btnSurrender.Location = new Point(startX + (btnWidth + gap) * 2, buttonsY); } }
        private void DrawInfoPanel(Graphics g) { int centerX = BoardStartX / 2; if (titleImage != null) { int tW = (int)(BoardStartX * 0.8); float ratio = (float)titleImage.Height / titleImage.Width; int tH = (int)(tW * ratio); g.DrawImage(titleImage, centerX - tW / 2, (int)(this.ClientSize.Height * 0.05), tW, tH); } int startInfoY = (int)(this.ClientSize.Height * 0.25); string[] diffNames = { "TÂN THỦ", "CHUYÊN NGHIỆP", "KỲ THỦ" }; string diffName = diffNames[Math.Min(GameSettings.Difficulty, 2)]; string botDisplayName; if (isTournamentMatch) { string specificName = TournamentData.GetCurrentOpponentName(); botDisplayName = $"{specificName} ({diffName})"; } else { botDisplayName = $"MÁY TÍNH ({diffName})"; } DrawPlayerCard(g, centerX, startInfoY, botDisplayName, avatarBot, botTimeLeft, false, botResults); int cardHeight = 180, padding = 30, vsSize = 120, vsY = startInfoY + cardHeight + padding; if (vsImage != null) g.DrawImage(vsImage, centerX - vsSize / 2, vsY, vsSize, vsSize); int playerY = vsY + vsSize + padding; DrawPlayerCard(g, centerX, playerY, "BẠN (NGƯỜI CHƠI)", avatarPlayer, playerTimeLeft, true, playerResults); }
        private void CalculateValidMovesForSelection() { validMoves.Clear(); for (int i = 0; i < 10; i++) { for (int j = 0; j < 9; j++) { Point end = new Point(i, j); if (ChessRules.IsValidMove(board.Cells, selectedCell, end, humanPlayer) && ChessRules.SimulateMoveAndCheckSafe(board.Cells, selectedCell, end, humanPlayer)) { validMoves.Add(end); } } } }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (showResultOverlay) { HandlePostGameAction(); return; } if (isComputerThinking || isAnimating) return; if (currentPlayer != humanPlayer) return; int relativeX = e.X - BoardStartX - calculatedOffsetX + (CellSize / 2); int relativeY = e.Y - BoardStartY - calculatedOffsetY + (CellSize / 2); int col = relativeX / CellSize; int row = relativeY / CellSize; if (col < 0 || col > 8 || row < 0 || row > 9) return; int logicRow = isFlipped ? (9 - visualRow(e.Y)) : visualRow(e.Y); int logicCol = isFlipped ? (8 - visualCol(e.X)) : visualCol(e.X); if (selectedCell.X == -1) { ChessPiece p = board.Cells[logicRow, logicCol]; if (p != null && p.Owner == humanPlayer) { selectedCell = new Point(logicRow, logicCol); CalculateValidMovesForSelection(); this.Invalidate(); } } else { if (selectedCell.X == logicRow && selectedCell.Y == logicCol) { selectedCell = new Point(-1, -1); validMoves.Clear(); this.Invalidate(); return; } ChessPiece target = board.Cells[logicRow, logicCol]; if (target != null && target.Owner == humanPlayer) { selectedCell = new Point(logicRow, logicCol); CalculateValidMovesForSelection(); this.Invalidate(); return; } Point start = selectedCell; Point end = new Point(logicRow, logicCol); if (ChessRules.IsValidMove(board.Cells, start, end, humanPlayer)) { if (ChessRules.SimulateMoveAndCheckSafe(board.Cells, start, end, humanPlayer)) { validMoves.Clear(); StartMoveAnimation(start, end); } else MessageBox.Show("Nước đi không hợp lệ! Tướng bị chiếu.", "Lỗi"); } else { selectedCell = new Point(-1, -1); validMoves.Clear(); this.Invalidate(); } } }
        private int visualRow(int y) { return (y - BoardStartY - calculatedOffsetY + (CellSize / 2)) / CellSize; }
        private int visualCol(int x) { return (x - BoardStartX - calculatedOffsetX + (CellSize / 2)) / CellSize; }
        private PointF GetPixelFromGrid(int row, int col) { int drawRow = isFlipped ? (9 - row) : row; int drawCol = isFlipped ? (8 - col) : col; float drawX = (BoardStartX + calculatedOffsetX + drawCol * CellSize) - (CellSize / 2); float drawY = (BoardStartY + calculatedOffsetY + drawRow * CellSize) - (CellSize / 2); return new PointF(drawX, drawY); }
        private void GameTimer_Tick(object sender, EventArgs e) { if (isAnimating || showResultOverlay) return; if (currentPlayer == humanPlayer) { playerTimeLeft--; if (playerTimeLeft <= 0) HandleTimeout(humanPlayer); } else { botTimeLeft--; if (botTimeLeft <= 0) HandleTimeout(computerPlayer); } if (!showResultOverlay) this.Invalidate(new Rectangle(0, 0, BoardStartX, this.ClientSize.Height)); }
        private void HandleTimeout(Player timeoutPlayer) { gameTimer.Stop(); Player opponent = (timeoutPlayer == Player.Red) ? Player.Black : Player.Red; bool isPlayerWin = (opponent == humanPlayer); if (HasAttackingPieces(opponent)) { finalReason = isPlayerWin ? "Đối thủ hết giờ!" : "Bạn đã hết giờ!"; EndGame(isPlayerWin ? MatchResult.Win : MatchResult.Loss); } else { finalReason = "Hết giờ - HÒA"; EndGame(MatchResult.Draw); } }
        private bool HasAttackingPieces(Player player) { for (int i = 0; i < 10; i++) for (int j = 0; j < 9; j++) { ChessPiece p = board.Cells[i, j]; if (p != null && p.Owner == player) { if (p.Type == PieceType.Xe || p.Type == PieceType.Phao || p.Type == PieceType.Ma || p.Type == PieceType.Tot) return true; } } return false; }
        private void EndGame(MatchResult result) { gameTimer.Stop(); finalGameResult = result; showResultOverlay = true; try { string modeName = isTrainingMode ? "Training" : (isTournamentMatch ? "Tournament" : "PvE"); string opponentName = isTournamentMatch ? TournamentData.GetCurrentOpponentName() : "Máy Tính"; DatabaseService.SaveReplay(modeName, result.ToString(), opponentName, matchMoveHistory.Count, matchMoveHistory); } catch { } if (isBO3Mode) { playerResults[currentMatchIndex] = result; if (result == MatchResult.Win) botResults[currentMatchIndex] = MatchResult.Loss; else if (result == MatchResult.Loss) botResults[currentMatchIndex] = MatchResult.Win; else botResults[currentMatchIndex] = MatchResult.Draw; } this.Invalidate(); }
        private void HandlePostGameAction() { showResultOverlay = false; if (isBO3Mode) { int pWins = playerResults.Count(r => r == MatchResult.Win); int bWins = botResults.Count(r => r == MatchResult.Win); if (pWins >= 2 || bWins >= 2 || currentMatchIndex >= 2) { bool playerWonBO3 = pWins > bWins; if (isTournamentMatch) { if (playerWonBO3) { TournamentData.PlayerWinMatch(); DatabaseService.SaveTournamentState(); this.Close(); if (parentForm != null) parentForm.Show(); } else { MessageBox.Show("Bạn đã thất bại tại giải đấu!", "Game Over"); TournamentData.Reset(); DatabaseService.SaveTournamentState(); this.Close(); foreach (Form f in Application.OpenForms) { if (f is FormTournament) { f.Show(); break; } } } return; } string finalMsg = playerWonBO3 ? "CHIẾN THẮNG CHUNG CUỘC!" : "THẤT BẠI CHUNG CUỘC!"; MessageBox.Show(finalMsg); this.Close(); if (parentForm != null) parentForm.Show(); } else { currentMatchIndex++; board = new Board(); currentPlayer = Player.Red; playerTimeLeft = maxTimeSeconds; botTimeLeft = maxTimeSeconds; gameTimer.Start(); if (staticLayerSnapshot != null) staticLayerSnapshot.Dispose(); this.Invalidate(); if (computerPlayer == Player.Red) RunComputerTurn(); } } else { if (isTournamentMatch) { if (finalGameResult == MatchResult.Win) { TournamentData.PlayerWinMatch(); DatabaseService.SaveTournamentState(); this.Close(); if (parentForm != null) parentForm.Show(); } else if (finalGameResult == MatchResult.Loss) { MessageBox.Show("Bạn đã bị loại!", "Thất bại"); TournamentData.Reset(); DatabaseService.SaveTournamentState(); this.Close(); foreach (Form f in Application.OpenForms) { if (f is FormTournament) { f.Show(); break; } } } else { MessageBox.Show("Hòa! Đánh lại.", "Thông báo"); board = new Board(); gameTimer.Start(); this.Invalidate(); } return; } this.Close(); if (parentForm != null) parentForm.Show(); } }
        private void DrawResultOverlay(Graphics g) { using (SolidBrush dimBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(dimBrush, this.ClientRectangle); Image imgToShow = null; if (finalGameResult == MatchResult.Win) imgToShow = imgYouWin; else if (finalGameResult == MatchResult.Loss) imgToShow = imgYouLose; else if (finalGameResult == MatchResult.Draw) imgToShow = imgDraw; if (imgToShow != null) { int imgW = 800; float ratio = (float)imgToShow.Height / imgToShow.Width; int imgH = (int)(imgW * ratio); int x = (this.ClientSize.Width - imgW) / 2; int y = (this.ClientSize.Height - imgH) / 2; g.DrawImage(imgToShow, x, y, imgW, imgH); } else { string text = (finalGameResult == MatchResult.Win) ? "YOU WIN" : ((finalGameResult == MatchResult.Loss) ? "YOU LOSE" : "DRAW"); Brush b = (finalGameResult == MatchResult.Win) ? Brushes.Gold : Brushes.Red; using (Font f = new Font("Impact", 72, FontStyle.Regular)) { SizeF size = g.MeasureString(text, f); g.DrawString(text, f, b, (this.ClientSize.Width - size.Width) / 2, (this.ClientSize.Height - size.Height) / 2); } } if (!string.IsNullOrEmpty(finalReason)) { using (Font fReason = new Font("Arial", 24, FontStyle.Bold)) { SizeF sReason = g.MeasureString(finalReason, fReason); g.DrawString(finalReason, fReason, Brushes.White, (this.ClientSize.Width - sReason.Width) / 2, (this.ClientSize.Height / 2) + 150); } } string hint = "CLICK BẤT KỲ ĐÂU ĐỂ TIẾP TỤC"; using (Font fHint = new Font("Arial", 16, FontStyle.Bold)) { SizeF sHint = g.MeasureString(hint, fHint); int alpha = (DateTime.Now.Millisecond / 100) % 2 == 0 ? 255 : 100; using (SolidBrush bHint = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255))) g.DrawString(hint, fHint, bHint, (this.ClientSize.Width - sHint.Width) / 2, this.ClientSize.Height - 100); } }
        private void DrawDebugGrid(Graphics g) { using (Pen redPen = new Pen(Color.Red, 2)) { for (int j = 0; j < 9; j++) { float x = BoardStartX + calculatedOffsetX + j * CellSize; g.DrawLine(redPen, x, BoardStartY, x, BoardStartY + BoardPixelHeight); } for (int i = 0; i < 10; i++) { float y = BoardStartY + calculatedOffsetY + i * CellSize; g.DrawLine(redPen, BoardStartX, y, BoardStartX + BoardPixelWidth, y); } } }
        private void GenerateScaledImages() { foreach (var img in scaledPieceImages.Values) img.Dispose(); scaledPieceImages.Clear(); foreach (var kvp in originalPieceImages) { if (CellSize > 0) { Bitmap scaled = new Bitmap(CellSize, CellSize); using (Graphics g = Graphics.FromImage(scaled)) { g.SmoothingMode = SmoothingMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(kvp.Value, 0, 0, CellSize, CellSize); } scaledPieceImages.Add(kvp.Key, scaled); } } }
        private void CreateStaticSnapshot(Point excludePos) { if (staticLayerSnapshot != null) staticLayerSnapshot.Dispose(); staticLayerSnapshot = new Bitmap(this.ClientSize.Width, this.ClientSize.Height); using (Graphics g = Graphics.FromImage(staticLayerSnapshot)) { g.SmoothingMode = SmoothingMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; if (bgImage != null) g.DrawImage(bgImage, 0, 0, BoardStartX, this.ClientSize.Height); else g.Clear(Color.FromArgb(20, 30, 40)); if (boardImage != null) g.DrawImage(boardImage, BoardStartX, BoardStartY, BoardPixelWidth, BoardPixelHeight); if (ShowDebugGrid) DrawDebugGrid(g); for (int i = 0; i < 10; i++) { for (int j = 0; j < 9; j++) { if (i == excludePos.X && j == excludePos.Y) continue; ChessPiece piece = board.Cells[i, j]; if (piece != null) { PointF pixel = GetPixelFromGrid(i, j); if (scaledPieceImages.ContainsKey(piece.ImageName)) g.DrawImage(scaledPieceImages[piece.ImageName], pixel.X, pixel.Y); } } } DrawInfoPanel(g); } }
        private async void RunComputerTurn() { isComputerThinking = true; await Task.Delay(400); MoveRecord bestMove = await Task.Run(() => aiEngine.GetBestMove(board, computerPlayer)); if (bestMove != null)
                StartMoveAnimation(new Point(bestMove.FromX, bestMove.FromY), new Point(bestMove.ToX, bestMove.ToY));
            else EndGame(MatchResult.Win); isComputerThinking = false; }
        private void LoadResources() { string assetsPath = Path.Combine(Application.StartupPath, "Assets"); try { string bgPath = Path.Combine(assetsPath, "game_bg.jpg"); if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath); string boardPath = Path.Combine(assetsPath, "board.jpg"); if (File.Exists(boardPath)) boardImage = Image.FromFile(boardPath); string titlePath = Path.Combine(assetsPath, "title_text.png"); if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath); string vsPath = Path.Combine(assetsPath, "vs_icon.png"); if (!File.Exists(vsPath)) vsPath = Path.Combine(assetsPath, "vs_icon.jpg"); if (File.Exists(vsPath)) vsImage = Image.FromFile(vsPath); string pAvatarPath = Path.Combine(assetsPath, "avatar_player.png"); if (File.Exists(pAvatarPath)) avatarPlayer = Image.FromFile(pAvatarPath); string bAvatarPath = Path.Combine(assetsPath, "avatar_bot.png"); if (File.Exists(bAvatarPath)) avatarBot = Image.FromFile(bAvatarPath); string winPath = Path.Combine(assetsPath, "you_win.png"); if (File.Exists(winPath)) imgYouWin = Image.FromFile(winPath); string losePath = Path.Combine(assetsPath, "you_lose.png"); if (File.Exists(losePath)) imgYouLose = Image.FromFile(losePath); string drawPath = Path.Combine(assetsPath, "draw.png"); if (!File.Exists(drawPath)) drawPath = Path.Combine(assetsPath, "you_draw.png"); if (File.Exists(drawPath)) imgDraw = Image.FromFile(drawPath); string redWinPath = Path.Combine(assetsPath, "Red_Tuong.png"); if (File.Exists(redWinPath)) iconWinRed = Image.FromFile(redWinPath); string blackWinPath = Path.Combine(assetsPath, "Black_Tuong.png"); if (File.Exists(blackWinPath)) iconWinBlack = Image.FromFile(blackWinPath); foreach (Player p in new[] { Player.Red, Player.Black }) { foreach (PieceType t in Enum.GetValues(typeof(PieceType))) { if (t == PieceType.None) continue; string imageName = $"{p}_{t}"; string path = Path.Combine(assetsPath, imageName + ".png"); if (File.Exists(path)) originalPieceImages[imageName] = Image.FromFile(path); } } } catch { } }
    }
}
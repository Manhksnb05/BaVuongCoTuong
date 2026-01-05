using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using System.IO;

namespace CoTuongGame
{
    public partial class FormReplayPlayer : Form
    {
        // --- 1. BIẾN DỮ LIỆU ---
        private Form parentForm;
        private int replayId;
        private List<MoveRecord> fullMoveHistory;
        private int currentMoveIndex = -1;

        // --- 2. BIẾN GIAO DIỆN & BÀN CỜ ---
        private Board board;
        private Image bgImage, boardImage;
        private Dictionary<string, Image> originalPieceImages = new Dictionary<string, Image>();
        private Dictionary<string, Bitmap> scaledPieceImages = new Dictionary<string, Bitmap>();

        // Layout
        private int CellSize, BoardPixelWidth, BoardPixelHeight, BoardStartX, BoardStartY, calculatedOffsetX, calculatedOffsetY;
        private float OffsetRatioX = 0.48f;
        private float OffsetRatioY = 0.48f;
        private float CellSizeMultiplier = 1.0f;

        // Controls
        private DataGridView dgvMoves;
        private Label lblMatchTitle;
        private Button btnBack, btnFirst, btnPrev, btnNext, btnLast, btnSearch;

        // Visual Markers
        private Point lastMoveFrom = new Point(-1, -1);
        private Point lastMoveTo = new Point(-1, -1);

        // --- CONSTRUCTOR 1: MỞ TỪ LỊCH SỬ ĐẤU (DB) ---
        public FormReplayPlayer(Form parent, int replayId)
        {
            InitializeComponent();
            this.parentForm = parent;
            this.replayId = replayId;
            InitCommon();
            LoadReplayData();
        }

        // --- CONSTRUCTOR 2: MỞ TỪ IMPORT HOẶC TÌM KIẾM (CÓ JUMP) ---
        public FormReplayPlayer(Form parent, List<MoveRecord> importedMoves, string p1Name, string p2Name, int jumpToIndex = -1)
        {
            InitializeComponent();
            this.parentForm = parent;
            this.replayId = -1; // Không có ID trong DB (hoặc không quan trọng)
            InitCommon();

            // Gán dữ liệu trực tiếp
            this.fullMoveHistory = importedMoves;
            lblMatchTitle.Text = $"{p1Name.ToUpper()}  ⚡  {p2Name.ToUpper()}";

            FillGrid();
            CalculateLayout();

            // Nếu có yêu cầu nhảy đến nước cụ thể (từ tính năng Tìm kiếm)
            if (jumpToIndex >= 0)
            {
                // Dùng sự kiện Shown để đảm bảo UI đã load xong mới nhảy
                this.Shown += (s, e) => JumpToMove(jumpToIndex);
            }
        }

        private void InitCommon()
        {
            this.Text = "Phân Tích Ván Đấu";
            this.Size = new Size(1280, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.DoubleBuffered = true;

            board = new Board();
            LoadResources();
            SetupUI();

            this.Resize += (s, e) => { CalculateLayout(); this.Invalidate(); };
            CalculateLayout();
        }

        // ====================================================================================
        // PHẦN 1: GIAO DIỆN & CONTROL
        // ====================================================================================
        private void SetupUI()
        {
            this.Controls.Clear();

            // 1. Nút Quay Lại
            btnBack = new Button();
            btnBack.Text = "↩ QUAY LẠI";
            btnBack.Size = new Size(150, 50);
            btnBack.Location = new Point(20, 20);
            btnBack.BackColor = Color.Firebrick;
            btnBack.ForeColor = Color.White;
            btnBack.Font = new Font("Arial", 12, FontStyle.Bold);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            this.Controls.Add(btnBack);

            // 2. Panel Phải (Chứa bảng)
            int rightPanelW = 450;
            Panel pnlRight = new Panel();
            pnlRight.Dock = DockStyle.Right;
            pnlRight.Width = rightPanelW;
            pnlRight.BackColor = Color.White;
            pnlRight.Paint += (s, e) => {
                using (Pen p = new Pen(Color.Silver, 2))
                    e.Graphics.DrawLine(p, 0, 0, 0, pnlRight.Height);
            };
            this.Controls.Add(pnlRight);

            // A. Tiêu đề "Biên Bản"
            Label lblHeader = new Label();
            lblHeader.Text = "📜 BIÊN BẢN TRẬN ĐẤU";
            lblHeader.Font = new Font("Arial", 14, FontStyle.Bold);
            lblHeader.ForeColor = Color.Gray;
            lblHeader.Dock = DockStyle.Top;
            lblHeader.Height = 50;
            lblHeader.TextAlign = ContentAlignment.MiddleCenter;
            pnlRight.Controls.Add(lblHeader);

            // B. Tiêu đề Trận đấu
            lblMatchTitle = new Label();
            lblMatchTitle.Text = "Đang tải dữ liệu...";
            lblMatchTitle.Font = new Font("Arial", 16, FontStyle.Bold);
            lblMatchTitle.ForeColor = Color.Firebrick;
            lblMatchTitle.Dock = DockStyle.Top;
            lblMatchTitle.Height = 60;
            lblMatchTitle.TextAlign = ContentAlignment.MiddleCenter;
            pnlRight.Controls.Add(lblMatchTitle);

            // C. Panel Nút Điều Khiển (Bottom)
            Panel pnlControls = new Panel();
            pnlControls.Dock = DockStyle.Bottom;
            pnlControls.Height = 100;
            pnlControls.BackColor = Color.WhiteSmoke;
            pnlRight.Controls.Add(pnlControls);

            int btnW = 55, btnH = 50, gap = 15;
            // Tính toán vị trí để 5 nút nằm giữa
            int totalBtnWidth = (btnW * 5) + (gap * 4);
            int startBtnX = (rightPanelW - totalBtnWidth) / 2;
            int btnY = 25;

            btnFirst = CreateNavButton("⏮", startBtnX, btnY);
            btnPrev = CreateNavButton("◀", startBtnX + btnW + gap, btnY);
            btnNext = CreateNavButton("▶", startBtnX + (btnW + gap) * 2, btnY);
            btnLast = CreateNavButton("⏭", startBtnX + (btnW + gap) * 3, btnY);

            // --- NÚT TÌM KIẾM MỚI ---
            btnSearch = CreateNavButton("🔍", startBtnX + (btnW + gap) * 4, btnY);
            btnSearch.Font = new Font("Segoe UI Symbol", 14, FontStyle.Bold); // Icon nhỏ hơn xíu cho vừa
            btnSearch.BackColor = Color.LightBlue; // Màu khác biệt

            // Gán sự kiện
            btnFirst.Click += (s, e) => JumpToMove(-1);
            btnPrev.Click += (s, e) => JumpToMove(currentMoveIndex - 1);
            btnNext.Click += (s, e) => JumpToMove(currentMoveIndex + 1);
            btnLast.Click += (s, e) => JumpToMove(fullMoveHistory.Count - 1);
            btnSearch.Click += BtnSearch_Click; // Sự kiện tìm kiếm

            pnlControls.Controls.Add(btnFirst);
            pnlControls.Controls.Add(btnPrev);
            pnlControls.Controls.Add(btnNext);
            pnlControls.Controls.Add(btnLast);
            pnlControls.Controls.Add(btnSearch);

            // D. DataGridView (Fill)
            dgvMoves = new DataGridView();
            dgvMoves.Dock = DockStyle.Fill;
            dgvMoves.BackgroundColor = Color.White;
            dgvMoves.BorderStyle = BorderStyle.None;

            dgvMoves.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvMoves.RowHeadersVisible = false;
            dgvMoves.AllowUserToAddRows = false;
            dgvMoves.AllowUserToResizeRows = false;
            dgvMoves.AllowUserToResizeColumns = false;
            dgvMoves.MultiSelect = false;
            dgvMoves.ReadOnly = true;
            dgvMoves.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvMoves.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

            // Style
            dgvMoves.EnableHeadersVisualStyles = false;
            dgvMoves.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvMoves.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvMoves.ColumnHeadersDefaultCellStyle.Font = new Font("Arial", 11, FontStyle.Bold);
            dgvMoves.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvMoves.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvMoves.ColumnHeadersHeight = 45;
            dgvMoves.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            dgvMoves.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvMoves.GridColor = Color.LightGray;
            dgvMoves.DefaultCellStyle.Font = new Font("Consolas", 13, FontStyle.Regular);
            dgvMoves.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvMoves.DefaultCellStyle.SelectionBackColor = Color.Gold;
            dgvMoves.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvMoves.RowTemplate.Height = 40;

            // Columns
            dgvMoves.Columns.Add("Index", "#");
            dgvMoves.Columns.Add("Red", "QUÂN ĐỎ");
            dgvMoves.Columns.Add("Black", "QUÂN ĐEN");

            dgvMoves.Columns[0].FillWeight = 15;
            dgvMoves.Columns[1].FillWeight = 42;
            dgvMoves.Columns[2].FillWeight = 42;

            foreach (DataGridViewColumn col in dgvMoves.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;

            dgvMoves.CellClick += DgvMoves_CellClick;

            // Panel Grid Wrapper
            Panel pnlGrid = new Panel();
            pnlGrid.Dock = DockStyle.Fill;
            pnlGrid.Padding = new Padding(0);
            pnlGrid.Controls.Add(dgvMoves);

            pnlRight.Controls.Add(pnlGrid);
            pnlGrid.BringToFront(); // Đảm bảo nằm giữa Header và Controls
        }

        private Button CreateNavButton(string text, int x, int y)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(55, 50);
            btn.Font = new Font("Segoe UI Symbol", 18, FontStyle.Bold);
            btn.BackColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        // ====================================================================================
        // PHẦN 2: LOGIC DỮ LIỆU & ĐIỀU KHIỂN
        // ====================================================================================
        private void LoadReplayData()
        {
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    var match = db.GameReplays.FirstOrDefault(x => x.Id == replayId);
                    if (match != null)
                    {
                        fullMoveHistory = JsonSerializer.Deserialize<List<MoveRecord>>(match.MoveListJson);
                        if (fullMoveHistory == null) fullMoveHistory = new List<MoveRecord>();

                        string playerName = "BẠN";
                        if (UserSession.CurrentUser != null) playerName = UserSession.CurrentUser.DisplayName;
                        string opponentName = match.OpponentName ?? "MÁY TÍNH";

                        lblMatchTitle.Text = $"{playerName.ToUpper()}  ⚡  {opponentName.ToUpper()}";

                        FillGrid();
                    }
                }
            }
            catch { }
        }

        private void FillGrid()
        {
            dgvMoves.Rows.Clear();

            for (int i = 0; i < fullMoveHistory.Count; i += 2)
            {
                string redMove = fullMoveHistory[i].Notation;
                if (string.IsNullOrEmpty(redMove)) redMove = "...";

                string blackMove = "";
                if (i + 1 < fullMoveHistory.Count)
                {
                    blackMove = fullMoveHistory[i + 1].Notation;
                    if (string.IsNullOrEmpty(blackMove)) blackMove = "...";
                }

                int rowId = dgvMoves.Rows.Add();
                dgvMoves.Rows[rowId].Cells[0].Value = (rowId + 1).ToString();
                dgvMoves.Rows[rowId].Cells[1].Value = redMove;
                dgvMoves.Rows[rowId].Cells[2].Value = blackMove;

                dgvMoves.Rows[rowId].Cells[1].Tag = i;
                dgvMoves.Rows[rowId].Cells[2].Tag = i + 1;
            }

            dgvMoves.ClearSelection();
            if (dgvMoves.Rows.Count > 0) dgvMoves.FirstDisplayedScrollingRowIndex = 0;
        }

        private void DgvMoves_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 1) return;

            if (dgvMoves.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag != null)
            {
                int targetIndex = (int)dgvMoves.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag;
                if (targetIndex >= fullMoveHistory.Count) return;

                JumpToMove(targetIndex);
            }
        }

        private void JumpToMove(int targetIndex)
        {
            if (targetIndex < -1) targetIndex = -1;
            if (targetIndex >= fullMoveHistory.Count) targetIndex = fullMoveHistory.Count - 1;

            // 1. Reset bàn cờ
            board = new Board();

            // 2. Chạy lại (Replay) đến targetIndex
            for (int i = 0; i <= targetIndex; i++)
            {
                MoveRecord move = fullMoveHistory[i];
                ChessPiece piece = board.Cells[move.FromX, move.FromY];
                if (piece != null)
                {
                    board.Cells[move.ToX, move.ToY] = piece;
                    board.Cells[move.FromX, move.FromY] = null;
                }
            }

            // 3. Cập nhật Marker
            if (targetIndex >= 0)
            {
                MoveRecord last = fullMoveHistory[targetIndex];
                lastMoveFrom = new Point(last.FromX, last.FromY);
                lastMoveTo = new Point(last.ToX, last.ToY);
            }
            else
            {
                lastMoveFrom = new Point(-1, -1);
                lastMoveTo = new Point(-1, -1);
            }

            currentMoveIndex = targetIndex;
            HighlightGridCell(targetIndex);
            this.Invalidate();
        }

        private void HighlightGridCell(int moveIndex)
        {
            dgvMoves.ClearSelection();
            if (moveIndex >= 0)
            {
                int rowIndex = moveIndex / 2;
                int colIndex = (moveIndex % 2) + 1;

                if (rowIndex < dgvMoves.Rows.Count)
                {
                    dgvMoves.CurrentCell = dgvMoves.Rows[rowIndex].Cells[colIndex];
                    dgvMoves.Rows[rowIndex].Cells[colIndex].Selected = true;

                    try
                    {
                        int firstVisible = dgvMoves.FirstDisplayedScrollingRowIndex;
                        int displayedCount = dgvMoves.DisplayedRowCount(false);
                        if (rowIndex < firstVisible || rowIndex >= firstVisible + displayedCount)
                        {
                            dgvMoves.FirstDisplayedScrollingRowIndex = rowIndex;
                        }
                    }
                    catch { }
                }
            }
            else
            {
                if (dgvMoves.Rows.Count > 0) dgvMoves.FirstDisplayedScrollingRowIndex = 0;
            }
        }

        // ====================================================================================
        // PHẦN 3: LOGIC TÌM KIẾM (SEARCH)
        // ====================================================================================
        // Trong FormReplayPlayer.cs

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            string currentFen = FenHelper.GetFen(this.board);
            this.Cursor = Cursors.WaitCursor;
            List<SearchResult> foundMatches = new List<SearchResult>();

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    // Lấy danh sách trận đấu
                    var allMatches = db.GameReplays.ToList();

                    foreach (var match in allMatches)
                    {
                        if (match.Id == this.replayId && this.replayId != -1) continue;
                        if (string.IsNullOrEmpty(match.MoveListJson)) continue;

                        List<MoveRecord> moves = JsonSerializer.Deserialize<List<MoveRecord>>(match.MoveListJson);
                        if (moves == null) continue;

                        // --- LOGIC MỚI: LẤY TÊN NGƯỜI CHƠI TỪ DATABASE ---
                        string p1Name = "Unknown";

                        // Tìm User sở hữu trận đấu này dựa vào UserId
                        var ownerUser = db.Users.FirstOrDefault(u => u.Id == match.UserId);
                        if (ownerUser != null)
                        {
                            p1Name = ownerUser.DisplayName; // Lấy tên thật (Ví dụ: Nguyen B)
                        }
                        else
                        {
                            p1Name = "Người chơi ẩn danh";
                        }

                        string p2Name = match.OpponentName; // Tên đối thủ (Ví dụ: Máy Tính)
                                                            // ----------------------------------------------------

                        // Tạo bàn cờ ảo để kiểm tra FEN
                        Board virtualBoard = new Board();

                        // 1. Kiểm tra thế cờ ban đầu
                        if (FenHelper.GetFen(virtualBoard) == currentFen)
                        {
                            foundMatches.Add(CreateResult(match, -1, moves, p1Name, p2Name)); // Truyền tên vào
                            continue;
                        }

                        // 2. Duyệt qua các nước đi
                        for (int i = 0; i < moves.Count; i++)
                        {
                            MoveRecord m = moves[i];
                            var piece = virtualBoard.Cells[m.FromX, m.FromY];
                            if (piece != null)
                            {
                                virtualBoard.Cells[m.ToX, m.ToY] = piece;
                                virtualBoard.Cells[m.FromX, m.FromY] = null;
                            }

                            if (FenHelper.GetFen(virtualBoard) == currentFen)
                            {
                                foundMatches.Add(CreateResult(match, i, moves, p1Name, p2Name)); // Truyền tên vào
                                break;
                            }
                        }
                    }
                }

                this.Cursor = Cursors.Default;
                if (foundMatches.Count > 0)
                {
                    FormSimilarMatches frm = new FormSimilarMatches(this, foundMatches);
                    frm.ShowDialog();
                }
                else
                {
                    MessageBox.Show("Không tìm thấy trận đấu nào tương tự!", "Kết quả");
                }
            }
            catch (Exception ex)
            {
                this.Cursor = Cursors.Default;
                MessageBox.Show("Lỗi: " + ex.Message);
            }
        }

        // CẬP NHẬT HÀM CreateResult ĐỂ NHẬN THÊM TÊN
        private SearchResult CreateResult(GameReplay match, int moveIndex, List<MoveRecord> moves, string p1, string p2)
        {
            return new SearchResult
            {
                ReplayId = match.Id,
                MatchName = $"{p1} VS {p2}", // Hiển thị đẹp luôn ở đây: "Nguyen B VS Máy Tính"
                Result = match.Result,
                MoveIndex = moveIndex,
                MoveList = moves,
                Player1Name = p1, // Lưu lại để dùng sau
                Player2Name = p2
            };
        }

        // ====================================================================================
        // PHẦN 4: VẼ BÀN CỜ
        // ====================================================================================
        private void CalculateLayout()
        {
            int availableWidth = this.ClientSize.Width - 450;
            BoardPixelHeight = this.ClientSize.Height;
            float boardRatio = (boardImage != null) ? (float)boardImage.Width / boardImage.Height : 0.9f;

            int potentialWidth = (int)(BoardPixelHeight * boardRatio);
            if (potentialWidth > availableWidth)
            {
                BoardPixelWidth = availableWidth;
                BoardPixelHeight = (int)(BoardPixelWidth / boardRatio);
            }
            else
            {
                BoardPixelWidth = potentialWidth;
            }

            BoardStartX = (availableWidth - BoardPixelWidth) / 2;
            BoardStartY = (this.ClientSize.Height - BoardPixelHeight) / 2;

            float totalVerticalUnits = 9.0f + (OffsetRatioY * 2);
            CellSize = (int)((BoardPixelHeight / totalVerticalUnits) * CellSizeMultiplier);
            calculatedOffsetX = (int)(CellSize * OffsetRatioX);
            calculatedOffsetY = (int)(CellSize * OffsetRatioY);

            GenerateScaledImages();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (bgImage != null) g.DrawImage(bgImage, 0, 0, this.ClientSize.Width - 450, this.ClientSize.Height);
            else g.Clear(Color.FromArgb(20, 30, 40));

            if (boardImage != null) g.DrawImage(boardImage, BoardStartX, BoardStartY, BoardPixelWidth, BoardPixelHeight);

            DrawChessBoard(g);
        }

        private void DrawChessBoard(Graphics g)
        {
            // Vẽ dấu chấm đỏ (Vị trí đi)
            if (lastMoveFrom.X != -1)
            {
                PointF oldPos = GetPixelFromGrid(lastMoveFrom.X, lastMoveFrom.Y);
                using (SolidBrush b = new SolidBrush(Color.Red))
                    g.FillEllipse(b, oldPos.X + (CellSize - 14) / 2, oldPos.Y + (CellSize - 14) / 2, 14, 14);
            }

            // Vẽ quân cờ
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    ChessPiece piece = board.Cells[i, j];
                    if (piece != null)
                    {
                        PointF p = GetPixelFromGrid(i, j);
                        if (scaledPieceImages.ContainsKey(piece.ImageName))
                            g.DrawImage(scaledPieceImages[piece.ImageName], p.X, p.Y);
                    }
                }
            }

            // Vẽ vòng tròn vàng (Vị trí đến)
            if (lastMoveTo.X != -1)
            {
                PointF newPos = GetPixelFromGrid(lastMoveTo.X, lastMoveTo.Y);
                using (Pen p = new Pen(Color.Gold, 4))
                    g.DrawEllipse(p, newPos.X - 3, newPos.Y - 3, CellSize + 6, CellSize + 6);
            }
        }

        private PointF GetPixelFromGrid(int row, int col)
        {
            float x = (BoardStartX + calculatedOffsetX + col * CellSize) - (CellSize / 2);
            float y = (BoardStartY + calculatedOffsetY + row * CellSize) - (CellSize / 2);
            return new PointF(x, y);
        }

        private void GenerateScaledImages()
        {
            foreach (var img in scaledPieceImages.Values) img.Dispose();
            scaledPieceImages.Clear();
            if (CellSize <= 0) return;

            foreach (var kvp in originalPieceImages)
            {
                Bitmap scaled = new Bitmap(CellSize, CellSize);
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(kvp.Value, 0, 0, CellSize, CellSize);
                }
                scaledPieceImages.Add(kvp.Key, scaled);
            }
        }

        private void LoadResources()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                string bgPath = Path.Combine(assetsPath, "game_bg.jpg");
                if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);
                string bPath = Path.Combine(assetsPath, "board.jpg");
                if (File.Exists(bPath)) boardImage = Image.FromFile(bPath);

                foreach (Player p in new[] { Player.Red, Player.Black })
                {
                    foreach (PieceType t in Enum.GetValues(typeof(PieceType)))
                    {
                        if (t == PieceType.None) continue;
                        string imgName = $"{p}_{t}";
                        string path = Path.Combine(assetsPath, imgName + ".png");
                        if (File.Exists(path)) originalPieceImages[imgName] = Image.FromFile(path);
                    }
                }
            }
            catch { }
        }
    }
}
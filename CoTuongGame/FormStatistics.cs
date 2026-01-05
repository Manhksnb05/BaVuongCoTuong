using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D; // Cần thêm cái này để vẽ bo tròn
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using System.IO;

namespace CoTuongGame
{
    public partial class FormStatistics : Form
    {
        private Form parentForm;
        private Image bgImage;

        // Màu sắc chủ đạo
        private Color colorGold = Color.FromArgb(255, 215, 0);
        private Color colorDark = Color.FromArgb(200, 30, 30, 30); // Nền đen mờ
        private Color colorCardBg = Color.FromArgb(100, 255, 255, 255); // Nền card mờ

        public FormStatistics(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Thống Kê Chiến Tích";
            this.Size = new Size(1280, 800); // Kích thước chuẩn HD
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.DoubleBuffered = true;

            LoadImages();
            SetupUI();
        }

        private void LoadImages()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "Assets", "menu_bg.jpg");
                if (File.Exists(path)) bgImage = Image.FromFile(path);
            }
            catch { }
        }

        private void SetupUI()
        {
            this.Controls.Clear();

            // 1. Nút Quay Lại (Góc trên trái)
            Button btnBack = new Button();
            btnBack.Text = "↩ QUAY LẠI";
            btnBack.Size = new Size(140, 45);
            btnBack.Location = new Point(30, 30);
            btnBack.BackColor = Color.Firebrick;
            btnBack.ForeColor = Color.White;
            btnBack.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Cursor = Cursors.Hand;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            this.Controls.Add(btnBack);

            // 2. Tiêu đề chính (Có bóng đổ)
            Label lblTitle = new Label();
            lblTitle.Text = "THỐNG KÊ CHIẾN TÍCH";
            lblTitle.Font = new Font("Segoe UI", 36, FontStyle.Bold);
            lblTitle.ForeColor = colorGold;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point((this.Width - 500) / 2, 40);
            lblTitle.Tag = "Title";
            this.Controls.Add(lblTitle);

            // 3. Main Container (Panel chính ở giữa)
            Panel pnlMain = new Panel();
            pnlMain.Size = new Size(1000, 600);
            pnlMain.Location = new Point((this.Width - 1000) / 2, 120);
            pnlMain.BackColor = Color.FromArgb(220, 20, 20, 30); // Đen xanh đậm, mờ
            pnlMain.Tag = "MainPanel";
            // Vẽ viền vàng cho Panel chính
            pnlMain.Paint += (s, e) => {
                ControlPaint.DrawBorder(e.Graphics, pnlMain.ClientRectangle, colorGold, 3, ButtonBorderStyle.Solid, colorGold, 3, ButtonBorderStyle.Solid, colorGold, 3, ButtonBorderStyle.Solid, colorGold, 3, ButtonBorderStyle.Solid);
            };
            this.Controls.Add(pnlMain);

            // --- TÍNH TOÁN & HIỂN THỊ DỮ LIỆU ---
            CalculateAndDisplayStats(pnlMain);
        }

        private void CalculateAndDisplayStats(Panel pnl)
        {
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    int userId = UserSession.CurrentUser != null ? UserSession.CurrentUser.Id : -1;
                    var matches = db.GameReplays.Where(x => x.UserId == userId).ToList();

                    int total = matches.Count;
                    int wins = matches.Count(x => x.Result == "Win");
                    int losses = matches.Count(x => x.Result == "Loss");
                    int draws = matches.Count(x => x.Result == "Draw");
                    double winRate = total > 0 ? (double)wins / total * 100 : 0;

                    // --- CHIA BỐ CỤC BÊN TRONG PANEL ---
                    // Bên Trái: Chỉ số tổng quan (60%)
                    // Bên Phải: Khai cuộc (40%)

                    Panel pnlLeft = new Panel { Dock = DockStyle.Left, Width = 600, BackColor = Color.Transparent };
                    Panel pnlRight = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }; // Phần còn lại

                    // Thêm đường kẻ dọc ngăn cách
                    Panel separator = new Panel { Dock = DockStyle.Left, Width = 2, BackColor = Color.DimGray };

                    pnl.Controls.Add(pnlRight);
                    pnl.Controls.Add(separator);
                    pnl.Controls.Add(pnlLeft);

                    // ==================== CỘT TRÁI: CHỈ SỐ ====================

                    // 1. Tỷ lệ thắng (Vẽ thanh Progress Bar tròn hoặc ngang)
                    Label lblWinRateTitle = CreateLabel("TỶ LỆ CHIẾN THẮNG", 14, Color.Silver);
                    lblWinRateTitle.Location = new Point(50, 30);
                    pnlLeft.Controls.Add(lblWinRateTitle);

                    Label lblWinRateValue = CreateLabel($"{winRate:0.0}%", 48, colorGold, true);
                    lblWinRateValue.Location = new Point(50, 60);
                    pnlLeft.Controls.Add(lblWinRateValue);

                    // Thanh đệm (Background bar)
                    Panel pnlBarBg = new Panel { Size = new Size(500, 15), Location = new Point(55, 140), BackColor = Color.FromArgb(60, 60, 60) };
                    pnlLeft.Controls.Add(pnlBarBg);

                    // Thanh giá trị (Value bar)
                    int valueWidth = (int)((500 * winRate) / 100);
                    if (valueWidth == 0) valueWidth = 1;
                    Panel pnlBarVal = new Panel { Size = new Size(valueWidth, 15), Location = new Point(55, 140), BackColor = colorGold };
                    pnlLeft.Controls.Add(pnlBarVal);

                    // 2. Tổng số trận
                    AddStatBox(pnlLeft, "TỔNG SỐ TRẬN", total.ToString(), 50, 190, 500, Color.White);

                    // 3. Grid kết quả (Thắng - Thua - Hòa)
                    int boxW = 150;
                    int startX = 50;
                    int gap = 25;
                    int yStats = 320;

                    AddResultBox(pnlLeft, "THẮNG", wins.ToString(), startX, yStats, Color.LimeGreen);
                    AddResultBox(pnlLeft, "THUA", losses.ToString(), startX + boxW + gap, yStats, Color.Firebrick);
                    AddResultBox(pnlLeft, "HÒA", draws.ToString(), startX + (boxW + gap) * 2, yStats, Color.Silver);


                    // ==================== CỘT PHẢI: KHAI CUỘC ====================

                    Label lblOpeningHeader = CreateLabel("KHAI CUỘC SỞ TRƯỜNG", 16, colorGold, true);
                    lblOpeningHeader.Location = new Point(30, 30);
                    pnlRight.Controls.Add(lblOpeningHeader);

                    // Tính toán khai cuộc
                    Dictionary<string, int> openings = new Dictionary<string, int>();
                    foreach (var match in matches)
                    {
                        if (string.IsNullOrEmpty(match.MoveListJson)) continue;
                        try
                        {
                            var moveList = JsonSerializer.Deserialize<List<MoveRecord>>(match.MoveListJson);
                            if (moveList != null && moveList.Count > 0)
                            {
                                string name = IdentifyOpening(moveList[0].Notation);
                                if (openings.ContainsKey(name)) openings[name]++; else openings.Add(name, 1);
                            }
                        }
                        catch { }
                    }
                    var topOpenings = openings.OrderByDescending(x => x.Value).Take(5).ToList();

                    int yOp = 90;
                    if (topOpenings.Count > 0)
                    {
                        foreach (var op in topOpenings)
                        {
                            double percent = (double)op.Value / total * 100;
                            AddOpeningRow(pnlRight, op.Key, op.Value, percent, 30, yOp);
                            yOp += 80; // Khoảng cách giữa các dòng
                        }
                    }
                    else
                    {
                        Label lblNoData = CreateLabel("(Chưa có dữ liệu)", 12, Color.Gray);
                        lblNoData.Location = new Point(30, 90);
                        pnlRight.Controls.Add(lblNoData);
                    }
                }
            }
            catch { }
        }

        // --- CÁC HÀM HỖ TRỢ GIAO DIỆN (UI HELPERS) ---

        private void AddStatBox(Panel parent, string title, string value, int x, int y, int w, Color color)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, 100);
            p.BackColor = Color.FromArgb(50, 255, 255, 255); // Nền kính
            // Sự kiện vẽ bo tròn
            p.Paint += (s, e) => DrawRoundedPanel(s, e, Color.Gray, 1);

            Label lblT = CreateLabel(title, 10, Color.LightGray);
            lblT.Dock = DockStyle.Top;
            lblT.TextAlign = ContentAlignment.TopLeft;
            lblT.Padding = new Padding(15, 10, 0, 0);

            Label lblV = CreateLabel(value, 36, color, true);
            lblV.Dock = DockStyle.Fill;
            lblV.TextAlign = ContentAlignment.MiddleRight;
            lblV.Padding = new Padding(0, 0, 20, 0);

            p.Controls.Add(lblV);
            p.Controls.Add(lblT);
            parent.Controls.Add(p);
        }

        private void AddResultBox(Panel parent, string title, string value, int x, int y, Color color)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(150, 120);
            p.BackColor = Color.FromArgb(40, 0, 0, 0); // Nền tối

            // Vẽ viền màu theo kết quả
            p.Paint += (s, e) => {
                // Vẽ bo tròn
                GraphicsPath path = RoundedRect(new Rectangle(0, 0, p.Width, p.Height), 10);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(color, 2)) e.Graphics.DrawPath(pen, path);
            };

            Label lblV = CreateLabel(value, 28, color, true);
            lblV.Dock = DockStyle.Fill;
            lblV.TextAlign = ContentAlignment.MiddleCenter;

            Label lblT = CreateLabel(title, 11, Color.White);
            lblT.Dock = DockStyle.Bottom;
            lblT.Height = 30;
            lblT.TextAlign = ContentAlignment.MiddleCenter;
            lblT.BackColor = Color.FromArgb(100, color); // Nền header nhỏ ở dưới

            p.Controls.Add(lblV);
            p.Controls.Add(lblT);
            parent.Controls.Add(p);
        }

        private void AddOpeningRow(Panel parent, string name, int count, double percent, int x, int y)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(350, 60);
            p.BackColor = Color.Transparent;

            // Tên khai cuộc
            Label lblName = CreateLabel(name, 12, Color.White, true);
            lblName.Location = new Point(0, 0);
            p.Controls.Add(lblName);

            // Số lượng
            Label lblCount = CreateLabel($"{count} trận", 10, Color.Silver);
            lblCount.Location = new Point(0, 25);
            p.Controls.Add(lblCount);

            // Phần trăm (Bên phải)
            Label lblPercent = CreateLabel($"{percent:0}%", 18, colorGold, true);
            lblPercent.AutoSize = false;
            lblPercent.Size = new Size(80, 60);
            lblPercent.TextAlign = ContentAlignment.MiddleRight;
            lblPercent.Dock = DockStyle.Right;
            p.Controls.Add(lblPercent);

            // Đường kẻ mờ dưới cùng
            Panel line = new Panel { Size = new Size(350, 1), Location = new Point(0, 59), BackColor = Color.FromArgb(50, 255, 255, 255) };
            p.Controls.Add(line);

            parent.Controls.Add(p);
        }

        // Hàm tạo Label nhanh
        private Label CreateLabel(string text, float size, Color color, bool bold = false)
        {
            return new Label()
            {
                Text = text,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                AutoSize = true,
                BackColor = Color.Transparent
            };
        }

        // Logic vẽ bo tròn
        private void DrawRoundedPanel(object sender, PaintEventArgs e, Color borderColor, int borderSize)
        {
            Panel p = sender as Panel;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, p.Width - 1, p.Height - 1);
            GraphicsPath path = RoundedRect(rect, 15); // Bo tròn 15px

            // Vẽ nền (nếu cần custom) hoặc để default
            // Vẽ viền
            using (Pen pen = new Pen(borderColor, borderSize))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius == 0) { path.AddRectangle(bounds); return path; }

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private string IdentifyOpening(string notation)
        {
            if (string.IsNullOrEmpty(notation)) return "Không rõ";
            if (notation.StartsWith("P2-5") || notation.StartsWith("P8-5")) return "Pháo Đầu (Trung Pháo)";
            if (notation.StartsWith("T3.5") || notation.StartsWith("T7.5")) return "Phi Tượng Cuộc";
            if (notation.StartsWith("M2.3") || notation.StartsWith("M8.7")) return "Khởi Mã Cuộc";
            if (notation.StartsWith("C3.1") || notation.StartsWith("C7.1")) return "Tiên Nhân Chỉ Lộ";
            return "Khai cuộc khác";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (bgImage != null) e.Graphics.DrawImage(bgImage, this.ClientRectangle);
            else e.Graphics.Clear(Color.Black);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            foreach (Control c in this.Controls)
            {
                if (c.Tag?.ToString() == "MainPanel")
                    c.Location = new Point((this.Width - c.Width) / 2, 120);
                if (c.Tag?.ToString() == "Title")
                    c.Location = new Point((this.Width - c.Width) / 2, 40);
            }
        }
    }
}
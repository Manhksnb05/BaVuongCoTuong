using CoTuongGame.Models; // Để dùng UserSession
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace CoTuongGame
{
    public partial class FormPlayerStats : Form
    {
        private Form parentForm;
        private Image bgImage, avatarImage;

        // Các chỉ số thống kê
        private int totalMatches = 0;
        private int wins = 0;
        private int losses = 0;
        private int draws = 0;
        private double winRate = 0;
        private int bestGameMoves = 0;
        private string nemesis = "Không có"; // Đối thủ thua nhiều nhất

        // Tên người chơi
        private string playerName = "NGƯỜI CHƠI";

        public FormPlayerStats(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Hồ Sơ Kỳ Thủ";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.DoubleBuffered = true;

            // Lấy tên người dùng hiện tại
            if (UserSession.CurrentUser != null)
            {
                playerName = UserSession.CurrentUser.DisplayName.ToUpper();
            }

            LoadResources();
            CalculateStats();
            SetupUI();
        }

        private void LoadResources()
        {
            try
            {
                string assets = Path.Combine(Application.StartupPath, "Assets");
                string bgPath = Path.Combine(assets, "menu_bg.jpg");
                if (!File.Exists(bgPath)) bgPath = Path.Combine(assets, "home_bg_4k.jpg");
                if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);

                string avaPath = Path.Combine(assets, "avatar_player.png");
                if (File.Exists(avaPath)) avatarImage = Image.FromFile(avaPath);
            }
            catch { }
        }

        private void CalculateStats()
        {
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    int uid = UserSession.CurrentUser != null ? UserSession.CurrentUser.Id : -1;

                    // Chỉ lấy các trận đấu trong chế độ Tournament CỦA USER NÀY
                    var matches = db.GameReplays
                                    .Where(x => x.GameMode == "Tournament" && x.UserId == uid)
                                    .ToList();

                    totalMatches = matches.Count;
                    if (totalMatches > 0)
                    {
                        wins = matches.Count(x => x.Result == "Win");
                        losses = matches.Count(x => x.Result == "Loss");
                        draws = matches.Count(x => x.Result == "Draw");

                        winRate = Math.Round(((double)wins / totalMatches) * 100, 1);

                        // Tìm trận thắng nhanh nhất
                        var wonMatches = matches.Where(x => x.Result == "Win" && x.TotalMoves > 0);
                        if (wonMatches.Any())
                            bestGameMoves = (int)wonMatches.Min(x => x.TotalMoves);

                        // Tìm đối thủ hay thua nhất (Kỵ dơ)
                        var lostMatches = matches.Where(x => x.Result == "Loss");
                        if (lostMatches.Any())
                        {
                            nemesis = lostMatches.GroupBy(x => x.OpponentName)
                                                 .OrderByDescending(g => g.Count())
                                                 .First().Key;
                        }
                    }
                }
            }
            catch { }
        }

        private void SetupUI()
        {
            // Nút Quay lại
            Button btnBack = new Button();
            btnBack.Text = "↩ QUAY LẠI";
            btnBack.Size = new Size(150, 50);
            btnBack.Location = new Point(30, 30);
            btnBack.BackColor = Color.Firebrick;
            btnBack.ForeColor = Color.White;
            btnBack.Font = new Font("Arial", 12, FontStyle.Bold);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Cursor = Cursors.Hand;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            this.Controls.Add(btnBack);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;

            // 1. Vẽ nền
            if (bgImage != null) g.DrawImage(bgImage, this.ClientRectangle);
            else g.Clear(Color.FromArgb(30, 30, 30));

            // 2. Vẽ Khung chứa thông tin (Panel chính giữa)
            int panelW = 800;
            int panelH = 500;
            int x = (this.Width - panelW) / 2;
            int y = (this.Height - panelH) / 2;
            Rectangle rect = new Rectangle(x, y, panelW, panelH);

            using (SolidBrush brush = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
            {
                g.FillRectangle(brush, rect);
            }
            using (Pen p = new Pen(Color.Gold, 3)) g.DrawRectangle(p, rect);

            // 3. Vẽ Avatar & Tên
            int avaSize = 120;
            Rectangle avaRect = new Rectangle(x + 50, y + 50, avaSize, avaSize);

            // Vẽ Avatar tròn (Clip)
            GraphicsPath path = new GraphicsPath();
            path.AddEllipse(avaRect);
            g.SetClip(path);
            if (avatarImage != null) g.DrawImage(avatarImage, avaRect);
            else g.FillEllipse(Brushes.Gray, avaRect);
            g.ResetClip();

            using (Pen p = new Pen(Color.White, 2)) g.DrawEllipse(p, avaRect);

            // --- VẼ TÊN NGƯỜI CHƠI (DYNAMIC) ---
            g.DrawString(playerName, new Font("Arial", 24, FontStyle.Bold), Brushes.Gold, x + 200, y + 60);

            // Danh hiệu tự động
            string rankTitle = "Kỳ Thủ Tập Sự";
            if (totalMatches >= 10 && winRate > 50) rankTitle = "Cao Thủ Cờ Tướng";
            if (totalMatches >= 20 && winRate > 70) rankTitle = "Đại Kiện Tướng";
            if (totalMatches >= 50 && winRate > 80) rankTitle = "Độc Cô Cầu Bại";

            g.DrawString($"Danh hiệu: {rankTitle}", new Font("Arial", 14, FontStyle.Italic), Brushes.LightGray, x + 200, y + 110);

            // 4. Vẽ Các Chỉ Số (Chia làm 2 cột)
            int col1X = x + 50;
            int col2X = x + 400;
            int startY = y + 220;
            int gapY = 60;

            DrawStatItem(g, "TỔNG SỐ TRẬN", totalMatches.ToString(), col1X, startY);
            DrawStatItem(g, "TỈ LỆ THẮNG", $"{winRate}%", col2X, startY);

            DrawStatItem(g, "TRẬN THẮNG", wins.ToString(), col1X, startY + gapY);
            DrawStatItem(g, "TRẬN THUA", losses.ToString(), col2X, startY + gapY);

            DrawStatItem(g, "THẮNG NHANH NHẤT", $"{bestGameMoves} nước", col1X, startY + gapY * 2);
            DrawStatItem(g, "KHẮC TINH", nemesis, col2X, startY + gapY * 2);

            // 5. Vẽ Biểu đồ thanh ngang tỉ lệ thắng
            int barY = y + 420;
            int barH = 20;
            int barW = 700;
            int barX = x + 50;

            // Thanh nền (Thua/Hòa) - Màu xám tối hoặc đỏ nhạt
            using (SolidBrush b = new SolidBrush(Color.FromArgb(80, 80, 80)))
                g.FillRectangle(b, barX, barY, barW, barH);

            // Thanh thắng (Vàng)
            int winW = (int)(barW * (winRate / 100));
            if (winW > 0)
                g.FillRectangle(Brushes.Gold, barX, barY, winW, barH);

            g.DrawRectangle(Pens.Gray, barX, barY, barW, barH);
            g.DrawString("Biểu đồ tỉ lệ thắng", new Font("Arial", 10), Brushes.Gray, barX, barY + 25);
        }

        private void DrawStatItem(Graphics g, string label, string value, int x, int y)
        {
            g.DrawString(label, new Font("Arial", 12), Brushes.Silver, x, y);
            g.DrawString(value, new Font("Arial", 20, FontStyle.Bold), Brushes.White, x, y + 25);
        }
    }
}
using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormTournamentBracket : Form
    {
        private Form parentForm;
        private Image bgImage;
        private Image titleImage;
        private Image trophyImage;
        private Button btnStartMatch;

        // Cấu hình kích thước
        private int teamBoxWidth = 230;
        private int teamBoxHeight = 50;
        private int gapY = 25;
        private int columnGap = 100;

        // Hiệu ứng pháo giấy (Confetti) cho màn hình vô địch
        private struct Particle { public float x, y, speed, angle; public Color color; }
        private Particle[] confetti = new Particle[100];
        private Timer confettiTimer;

        public FormTournamentBracket(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Sơ Đồ Giải Đấu";
            this.Size = new Size(1280, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            LoadResources();
            SetupUI();

            // Nếu vô địch -> Bật hiệu ứng pháo giấy
            if (TournamentData.IsChampion) InitConfetti();

            this.Resize += (s, e) => { SetupUI(); this.Invalidate(); };
        }

        private void InitConfetti()
        {
            Random rnd = new Random();
            for (int i = 0; i < confetti.Length; i++)
            {
                confetti[i] = new Particle
                {
                    x = rnd.Next(this.Width),
                    y = rnd.Next(this.Height),
                    speed = rnd.Next(5, 15),
                    angle = rnd.Next(360),
                    color = Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256))
                };
            }
            confettiTimer = new Timer { Interval = 30 };
            confettiTimer.Tick += (s, e) => {
                for (int i = 0; i < confetti.Length; i++)
                {
                    confetti[i].y += confetti[i].speed;
                    if (confetti[i].y > this.Height) confetti[i].y = 0;
                }
                this.Invalidate();
            };
            confettiTimer.Start();
        }

        private void LoadResources()
        {
            try
            {
                string assetsPath = Path.Combine(Application.StartupPath, "Assets");
                string bgPath = Path.Combine(assetsPath, "menu_bg.jpg");
                if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath); else this.BackColor = Color.FromArgb(20, 30, 40);

                string titlePath = Path.Combine(assetsPath, "title_text.png");
                if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath);

                string trophyPath = Path.Combine(assetsPath, "trophy.png");
                if (File.Exists(trophyPath)) trophyImage = Image.FromFile(trophyPath);
            }
            catch { }
        }

        private void SetupUI()
        {
            this.Controls.Clear();

            // Nếu đã vô địch -> Chỉ hiện nút Quay lại và nút Reset
            if (TournamentData.IsChampion)
            {
                Button btnReset = new Button();
                btnReset.Text = "THỬ THÁCH LẠI";
                btnReset.Size = new Size(250, 70);
                btnReset.Location = new Point((this.Width - 250) / 2, this.Height - 150);
                btnReset.Font = new Font("Arial", 16, FontStyle.Bold);
                btnReset.ForeColor = Color.White;
                btnReset.BackColor = Color.FromArgb(20, 20, 20);
                btnReset.FlatStyle = FlatStyle.Flat;
                btnReset.FlatAppearance.BorderColor = Color.Gold;
                btnReset.FlatAppearance.BorderSize = 2;
                btnReset.Click += (s, e) => {
                    TournamentData.Reset();
                    this.Hide();
                    parentForm.Show(); // Quay về menu giải đấu
                };
                this.Controls.Add(btnReset);
                return; // Không vẽ các nút khác
            }

            Button btnBack = new Button();
            btnBack.Text = "↩ QUAY LẠI";
            btnBack.Size = new Size(180, 50);
            btnBack.Location = new Point(30, 30);
            btnBack.Font = new Font("Arial", 12, FontStyle.Bold);
            btnBack.ForeColor = Color.White;
            btnBack.BackColor = Color.Firebrick;
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            this.Controls.Add(btnBack);

            btnStartMatch = new Button();
            string btnText = "VÀO TRẬN ĐẤU";
            if (TournamentData.CurrentRound == 2) btnText = "ĐẤU BÁN KẾT";
            if (TournamentData.CurrentRound == 3) btnText = "ĐẤU CHUNG KẾT";

            btnStartMatch.Text = btnText;
            btnStartMatch.Size = new Size(280, 75);
            btnStartMatch.Location = new Point(this.ClientSize.Width - 320, this.ClientSize.Height - 110);
            btnStartMatch.Font = new Font("Arial", 16, FontStyle.Bold);
            btnStartMatch.ForeColor = Color.Black;
            btnStartMatch.BackColor = Color.Gold;
            btnStartMatch.FlatStyle = FlatStyle.Flat;
            btnStartMatch.Click += BtnStartMatch_Click;
            this.Controls.Add(btnStartMatch);
        }

        private void BtnStartMatch_Click(object sender, EventArgs e)
        {
            // Vào game PvE với tham số đặc biệt cho giải đấu
            this.Hide();
            // Tham số thứ 2 là isBO3, tham số 3 là isTournamentMatch
            FormGamePvE game = new FormGamePvE(this, TournamentData.IsBO3ForCurrentRound(), true);
            game.Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;

            if (bgImage != null) g.DrawImage(bgImage, this.ClientRectangle);
            else g.Clear(Color.FromArgb(20, 30, 40));

            // Nếu vô địch -> Vẽ màn hình chúc mừng
            if (TournamentData.IsChampion)
            {
                DrawChampionScreen(g);
                return;
            }

            // Vẽ khung giải đấu bình thường
            DrawBracketContainer(g);
        }

        private void DrawChampionScreen(Graphics g)
        {
            // Vẽ lớp đen mờ
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                g.FillRectangle(b, this.ClientRectangle);

            // Vẽ Cúp to ở giữa
            if (trophyImage != null)
            {
                int cupSize = 300;
                g.DrawImage(trophyImage, (this.Width - cupSize) / 2, (this.Height - cupSize) / 2 - 50, cupSize, cupSize);
            }

            // Vẽ Vòng nguyệt quế (giả lập bằng vòng tròn trắng như ảnh)
            // Vẽ text
            using (Font f = new Font("Arial", 36, FontStyle.Bold))
            {
                string text = "Vô Địch Giải Đấu!";
                SizeF s = g.MeasureString(text, f);
                g.DrawString(text, f, Brushes.White, (this.Width - s.Width) / 2, (this.Height) / 2 + 120);
            }

            // Vẽ pháo giấy
            foreach (var p in confetti)
            {
                using (SolidBrush b = new SolidBrush(p.color))
                    g.FillRectangle(b, p.x, p.y, 8, 8);
            }
        }

        private void DrawBracketContainer(Graphics g)
        {
            int totalTreeWidth = (teamBoxWidth * 3) + (columnGap * 2) + 300;
            int totalTreeHeight = (teamBoxHeight * 8) + (gapY * 7);
            int startX = (this.ClientSize.Width - totalTreeWidth) / 2;
            int startY = (this.ClientSize.Height - totalTreeHeight) / 2 + 50;

            Rectangle containerRect = new Rectangle(startX - 40, startY - 40, totalTreeWidth + 80, totalTreeHeight + 80);

            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(220, 0, 0, 0))) g.FillRectangle(bgBrush, containerRect);
            using (Pen borderPen = new Pen(Color.Orange, 3)) g.DrawRectangle(borderPen, containerRect);

            if (titleImage != null)
            {
                int tW = (int)(this.Width * 0.4); float r = (float)titleImage.Height / titleImage.Width;
                g.DrawImage(titleImage, (this.Width - tW) / 2, 10, tW, (int)(tW * r));
            }

            DrawTournamentTree(g, startX, startY);
        }

        private void DrawTournamentTree(Graphics g, int startX, int startY)
        {
            Point[] round1Points = new Point[8];

            // --- VÒNG 1 ---
            for (int i = 0; i < 8; i++)
            {
                int y = startY + i * (teamBoxHeight + gapY);
                bool isPlayer = (i == 0);
                string teamName = TournamentData.Teams[i];
                DrawTeamBox(g, startX, y, teamName, isPlayer);
                round1Points[i] = new Point(startX + teamBoxWidth, y + teamBoxHeight / 2);
            }

            // --- VÒNG 2 (CẬP NHẬT TÊN ĐỘI) ---
            int col2X = startX + teamBoxWidth + columnGap;
            Point[] round2Points = new Point[4];
            for (int i = 0; i < 4; i++)
            {
                int y1 = round1Points[i * 2].Y;
                int y2 = round1Points[i * 2 + 1].Y;
                int midY = (y1 + y2) / 2;
                DrawConnector(g, round1Points[i * 2], round1Points[i * 2 + 1], col2X, midY);

                // Lấy tên đội thắng từ TournamentData
                string teamName = TournamentData.Round2Teams[i] ?? "???";
                // Kiểm tra xem đây có phải là slot của người chơi không
                bool isHighlight = (teamName == TournamentData.Teams[0]);

                DrawTeamBox(g, col2X, midY - teamBoxHeight / 2, teamName, isHighlight);
                round2Points[i] = new Point(col2X + teamBoxWidth, midY);
            }

            // --- VÒNG 3 (CẬP NHẬT TÊN ĐỘI) ---
            int col3X = col2X + teamBoxWidth + columnGap;
            Point[] round3Points = new Point[2];
            for (int i = 0; i < 2; i++)
            {
                int y1 = round2Points[i * 2].Y;
                int y2 = round2Points[i * 2 + 1].Y;
                int midY = (y1 + y2) / 2;
                DrawConnector(g, round2Points[i * 2], round2Points[i * 2 + 1], col3X, midY);

                string teamName = TournamentData.Round3Teams[i] ?? "???";
                bool isHighlight = (teamName == TournamentData.Teams[0]);

                DrawTeamBox(g, col3X, midY - teamBoxHeight / 2, teamName, isHighlight);
                round3Points[i] = new Point(col3X + teamBoxWidth, midY);
            }

            // --- CÚP ---
            int col4X = col3X + teamBoxWidth + columnGap;
            int finalMidY = (round3Points[0].Y + round3Points[1].Y) / 2;
            DrawConnector(g, round3Points[0], round3Points[1], col4X, finalMidY);

            int trophySize = 160;
            Rectangle trophyRect = new Rectangle(col4X - 10, finalMidY - trophySize / 2, trophySize, trophySize);
            if (trophyImage != null) g.DrawImage(trophyImage, trophyRect);
            else { using (SolidBrush b = new SolidBrush(Color.Gold)) g.FillEllipse(b, trophyRect); }
        }

        private void DrawTeamBox(Graphics g, int x, int y, string text, bool isHighlight)
        {
            Rectangle rect = new Rectangle(x, y, teamBoxWidth, teamBoxHeight);
            // Nếu là người chơi -> Xanh lá, Khác -> Xám
            Color backColor = isHighlight ? Color.FromArgb(255, 0, 100, 0) : Color.FromArgb(255, 40, 40, 40);
            if (text == "???") backColor = Color.FromArgb(200, 30, 30, 30); // Chưa đấu thì tối hơn

            using (SolidBrush brush = new SolidBrush(backColor)) g.FillRectangle(brush, rect);
            Color borderColor = isHighlight ? Color.Lime : Color.Gray;
            using (Pen pen = new Pen(borderColor, 2)) g.DrawRectangle(pen, rect);

            using (Font font = new Font("Arial", 12, FontStyle.Bold))
            using (StringFormat sf = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(text, font, Brushes.White, rect, sf);
            }
        }

        private void DrawConnector(Graphics g, Point p1, Point p2, int destX, int destY)
        {
            using (Pen p = new Pen(Color.Orange, 3))
            {
                int midX = (p1.X + destX) / 2 - 30;
                g.DrawLine(p, p1.X, p1.Y, midX, p1.Y);
                g.DrawLine(p, p2.X, p2.Y, midX, p2.Y);
                g.DrawLine(p, midX, p1.Y, midX, p2.Y);
                g.DrawLine(p, midX, destY, destX, destY);
            }
        }
    }
}
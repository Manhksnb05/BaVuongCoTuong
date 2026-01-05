using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

// Lưu ý: Nếu DatabaseService nằm ở namespace khác, hãy thêm using ở đây (ví dụ: using CoTuongDoAn;)

namespace CoTuongGame
{
    public partial class FormTournamentSettings : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        // Dữ liệu cài đặt (Giống PvP)
        private string[] times = { "15 PHÚT", "20 PHÚT", "30 PHÚT", "45 PHÚT", "60 PHÚT" };
        private string[] sides = { "QUÂN ĐỎ (ĐI TIÊN)", "QUÂN ĐEN (ĐI HẬU)", "NGẪU NHIÊN" };

        private Label lblTimeValue;
        private Label lblSideValue;

        public FormTournamentSettings(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            // 1. Cấu hình Form
            this.Text = "Cờ Tướng - Cài Đặt Giải Đấu";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();

            // --- BƯỚC 1: LOAD CÀI ĐẶT TỪ DB ---
            LoadSettingsFromDB();
            // ----------------------------------

            SetupSettingsUI();

            this.Resize += FormSettings_Resize;
            this.FormClosed += (s, e) => {
                if (parentForm != null) parentForm.Show();
            };
        }

        // --- HÀM MỚI: LOAD TỪ DB ---
        private void LoadSettingsFromDB()
        {
            try
            {
                // Lấy setting cho chế độ "Tournament"
                var setting = DatabaseService.GetSetting("Tournament");

                // Độ khó giải đấu tự động tăng theo vòng nên ở đây ta không set Difficulty
                GameSettings.MatchTimeIndex = setting.TimeIndex ?? 1;
                GameSettings.SideIndex = setting.SideIndex ?? 0;
            }
            catch { }
        }

        private void LoadImages()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                string bgPath = Path.Combine(assetsPath, "menu_bg.jpg");
                if (!File.Exists(bgPath)) bgPath = Path.Combine(assetsPath, "home_bg_4k.jpg");
                if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);

                string titlePath = Path.Combine(assetsPath, "title_text.png");
                if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath);
            }
            catch { }
        }

        private void SetupSettingsUI()
        {
            this.Controls.Clear();

            int startY = (int)(this.ClientSize.Height * 0.40);
            int rowHeight = 90;
            int labelWidth = 250;
            int valueWidth = 300;
            int arrowSize = 50;

            int totalWidth = labelWidth + arrowSize + valueWidth + arrowSize;
            int totalHeight = (rowHeight * 3) + 120;

            int startX = (this.ClientSize.Width - totalWidth) / 2;
            int currentY = startY;

            menuAreaRect = new Rectangle(startX - 50, startY - 30, totalWidth + 100, totalHeight + 60);

            // --- DÒNG 1: THỜI GIAN ---
            CreateSettingRow(startX, currentY, "THỜI GIAN", times,
                GameSettings.MatchTimeIndex,
                (val) => { GameSettings.MatchTimeIndex = val; lblTimeValue.Text = times[val]; },
                out lblTimeValue);

            // --- DÒNG 2: CHỌN PHE ---
            currentY += rowHeight;
            CreateSettingRow(startX, currentY, "CHỌN PHE", sides,
                GameSettings.SideIndex,
                (val) => { GameSettings.SideIndex = val; lblSideValue.Text = sides[val]; },
                out lblSideValue);

            // --- DÒNG 3: RESET GIẢI ĐẤU ---
            currentY += rowHeight;
            Label lblReset = new Label();
            lblReset.Text = "TIẾN TRÌNH";
            lblReset.Font = new Font("Arial", 16, FontStyle.Bold);
            lblReset.ForeColor = Color.Gold;
            lblReset.BackColor = Color.Transparent;
            lblReset.AutoSize = false;
            lblReset.Size = new Size(200, 50);
            lblReset.TextAlign = ContentAlignment.MiddleLeft;
            lblReset.Location = new Point(startX, currentY + 5);
            this.Controls.Add(lblReset);

            Button btnReset = new Button();
            btnReset.Text = "RESET GIẢI ĐẤU";
            btnReset.Size = new Size(300, 50);
            btnReset.Location = new Point(startX + 220 + 50, currentY + 5);
            btnReset.Font = new Font("Arial", 14, FontStyle.Bold);
            btnReset.ForeColor = Color.White;
            btnReset.BackColor = Color.OrangeRed;
            btnReset.FlatStyle = FlatStyle.Flat;
            btnReset.FlatAppearance.BorderSize = 0;
            btnReset.Cursor = Cursors.Hand;

            // Logic Reset
            btnReset.Click += (s, e) => {
                if (MessageBox.Show("Bạn có chắc chắn muốn Reset toàn bộ tiến trình giải đấu?\nMọi kết quả sẽ bị xóa và quay về Vòng Loại.", "Xác nhận Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    // 1. Reset dữ liệu trong RAM
                    TournamentData.Reset();

                    // 2. CẬP NHẬT DATABASE NGAY LẬP TỨC
                    // Để đảm bảo lần sau mở game lên nó biết là giải đấu đã bị reset
                    DatabaseService.SaveTournamentState();
                    // -----------------------------------

                    MessageBox.Show("Đã reset giải đấu thành công!", "Thông báo");
                }
            };

            btnReset.Paint += (s, e) => DrawRoundedButton((Button)s, e.Graphics, 20);
            this.Controls.Add(btnReset);


            // --- NÚT LƯU & QUAY LẠI ---
            currentY += 120;
            Button btnSave = new Button();
            btnSave.Text = "LƯU & QUAY LẠI";
            btnSave.Size = new Size(300, 60);
            btnSave.Location = new Point((this.ClientSize.Width - btnSave.Width) / 2, currentY);
            btnSave.Font = new Font("Arial", 16, FontStyle.Bold);
            btnSave.ForeColor = Color.White;
            btnSave.BackColor = Color.Firebrick;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Cursor = Cursors.Hand;

            btnSave.Click += (s, e) => {
                // --- BƯỚC 2: LƯU CÀI ĐẶT VÀO DB ---
                // Độ khó để 0 (vì giải đấu tự chỉnh độ khó), chỉ lưu Thời gian và Phe
                DatabaseService.SaveSetting("Tournament", 0, GameSettings.MatchTimeIndex, GameSettings.SideIndex);
                // ----------------------------------

                this.Hide();
                if (parentForm != null)
                {
                    parentForm.Show();
                    parentForm.WindowState = FormWindowState.Maximized;
                }
            };
            btnSave.Paint += (s, e) => DrawRoundedButton((Button)s, e.Graphics, 30);
            this.Controls.Add(btnSave);
        }

        // --- CÁC HÀM HỖ TRỢ (GIỮ NGUYÊN) ---

        private void CreateSettingRow(int x, int y, string labelText, string[] options, int initialIndex, Action<int> onIndexChanged, out Label lblValueOutput)
        {
            Label lblTitle = new Label();
            lblTitle.Text = labelText;
            lblTitle.Font = new Font("Arial", 16, FontStyle.Bold);
            lblTitle.ForeColor = Color.Gold;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.AutoSize = false;
            lblTitle.Size = new Size(200, 50);
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblTitle.Location = new Point(x, y + 5);
            this.Controls.Add(lblTitle);

            int controlX = x + 220;

            Button btnPrev = CreateArrowButton("<");
            btnPrev.Location = new Point(controlX, y);
            this.Controls.Add(btnPrev);

            Label lblValue = new Label();
            // Kiểm tra index hợp lệ
            if (initialIndex < 0 || initialIndex >= options.Length) initialIndex = 0;

            lblValue.Text = options[initialIndex];
            lblValue.Font = new Font("Arial", 14, FontStyle.Bold);
            lblValue.ForeColor = Color.White;
            lblValue.BackColor = Color.Transparent;
            lblValue.AutoSize = false;
            lblValue.Size = new Size(280, 50);
            lblValue.TextAlign = ContentAlignment.MiddleCenter;
            lblValue.Location = new Point(controlX + 50, y);
            this.Controls.Add(lblValue);
            lblValueOutput = lblValue;

            Button btnNext = CreateArrowButton(">");
            btnNext.Location = new Point(controlX + 50 + 280, y);
            this.Controls.Add(btnNext);

            int currentIndex = initialIndex;
            btnPrev.Click += (s, e) => { currentIndex--; if (currentIndex < 0) currentIndex = options.Length - 1; onIndexChanged(currentIndex); };
            btnNext.Click += (s, e) => { currentIndex++; if (currentIndex >= options.Length) currentIndex = 0; onIndexChanged(currentIndex); };
        }

        private Button CreateArrowButton(string text)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(50, 50);
            btn.Font = new Font("Arial", 18, FontStyle.Bold);
            btn.ForeColor = Color.White;
            btn.BackColor = Color.FromArgb(100, 255, 255, 255);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void FormSettings_Resize(object sender, EventArgs e)
        {
            SetupSettingsUI();
            this.Invalidate();
        }

        private void DrawRoundedButton(Button btn, Graphics g, int radius)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            Rectangle rect = new Rectangle(0, 0, btn.Width, btn.Height);
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.X + rect.Width - radius, rect.Y + rect.Height - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Y + rect.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            using (Brush brush = new SolidBrush(btn.BackColor)) g.FillPath(brush, path);
            SizeF textSize = g.MeasureString(btn.Text, btn.Font);
            g.DrawString(btn.Text, btn.Font, Brushes.White, (btn.Width - textSize.Width) / 2, (btn.Height - textSize.Height) / 2);
        }

        private void DrawSettingBar(Graphics g, Label lblTarget)
        {
            int x = lblTarget.Location.X - 50;
            int y = lblTarget.Location.Y;
            int width = 50 + lblTarget.Width + 50;
            int height = 50;
            Rectangle rect = new Rectangle(x, y, width, height);
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, Color.Gray, Color.DarkGray, 90f))
            {
                int r = 20; GraphicsPath path = new GraphicsPath();
                path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.X + rect.Width - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.X + rect.Width - r, rect.Y + rect.Height - r, r, r, 0, 90); path.AddArc(rect.X, rect.Y + rect.Height - r, r, r, 90, 90);
                path.CloseFigure();
                using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(100, 255, 255, 255))) g.FillPath(barBrush, path);
                using (Pen p = new Pen(Color.Silver, 1)) g.DrawPath(p, path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            if (bgImage != null) g.DrawImage(bgImage, this.ClientRectangle); else g.Clear(Color.Black);

            if (titleImage != null)
            {
                int tW = (int)(this.ClientSize.Width * 0.5); float ratio = (float)titleImage.Height / titleImage.Width; int tH = (int)(tW * ratio);
                g.DrawImage(titleImage, (this.ClientSize.Width - tW) / 2, (int)(this.ClientSize.Height * 0.05), tW, tH);
            }

            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0))) g.FillRectangle(bgBrush, menuAreaRect);
            using (Pen borderPen = new Pen(Color.Gold, 2)) g.DrawRectangle(borderPen, menuAreaRect);

            if (lblTimeValue != null) DrawSettingBar(g, lblTimeValue);
            if (lblSideValue != null) DrawSettingBar(g, lblSideValue);
        }
    }
}
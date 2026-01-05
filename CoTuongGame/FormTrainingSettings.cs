using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormTrainingSettings : Form
    {
        private Image bgImage, titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        private string[] difficulties = { "TÂN THỦ", "CHUYÊN NGHIỆP", "KỲ THỦ" };
        private string[] sides = { "QUÂN ĐỎ (ĐI TIÊN)", "QUÂN ĐEN (ĐI HẬU)", "NGẪU NHIÊN" };

        private Label lblDiffValue, lblSideValue;

        public FormTrainingSettings(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Cờ Tướng - Cài Đặt Luyện Tập";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();
            LoadSettingsFromDB();
            SetupSettingsUI();

            this.Resize += (s, e) => { SetupSettingsUI(); this.Invalidate(); };
            this.FormClosed += (s, e) => { if (parentForm != null) parentForm.Show(); };
        }

        private void LoadSettingsFromDB()
        {
            try
            {
                var setting = DatabaseService.GetSetting("Training");
                GameSettings.Difficulty = setting.Difficulty ?? 0;
                // Không cần load TimeIndex
                GameSettings.SideIndex = setting.SideIndex ?? 0;
            }
            catch { }
        }

        private void SetupSettingsUI()
        {
            this.Controls.Clear();
            int startY = (int)(this.ClientSize.Height * 0.40);
            int rowHeight = 90; // Tăng khoảng cách dòng
            int totalWidth = 250 + 50 + 300 + 50;
            int startX = (this.ClientSize.Width - totalWidth) / 2;
            int currentY = startY;

            // Chỉ còn 2 dòng + nút Lưu
            menuAreaRect = new Rectangle(startX - 50, startY - 30, totalWidth + 100, (rowHeight * 2) + 160);

            // 1. Độ khó
            CreateSettingRow(startX, currentY, "ĐỘ KHÓ", difficulties, GameSettings.Difficulty,
                (val) => { GameSettings.Difficulty = val; lblDiffValue.Text = difficulties[val]; }, out lblDiffValue);

            // 2. Chọn Phe (Bỏ qua dòng Thời gian)
            currentY += rowHeight;
            CreateSettingRow(startX, currentY, "CHỌN PHE", sides, GameSettings.SideIndex,
                (val) => { GameSettings.SideIndex = val; lblSideValue.Text = sides[val]; }, out lblSideValue);

            // 3. Nút Lưu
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
                // Lưu TimeIndex là 0 hoặc 1 (giá trị ảo) vì Luyện tập không dùng thời gian
                DatabaseService.SaveSetting("Training", GameSettings.Difficulty, 1, GameSettings.SideIndex);
                this.Hide();
                if (parentForm != null) { parentForm.Show(); parentForm.WindowState = FormWindowState.Maximized; }
            };
            btnSave.Paint += (s, e) => DrawRoundedButton((Button)s, e.Graphics);
            this.Controls.Add(btnSave);
        }

        // --- CÁC HÀM HỖ TRỢ (GIỮ NGUYÊN) ---
        private void LoadImages()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                string bgPath = Path.Combine(assetsPath, "menu_bg.jpg"); if (!File.Exists(bgPath)) bgPath = Path.Combine(assetsPath, "home_bg_4k.jpg"); if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);
                string titlePath = Path.Combine(assetsPath, "title_text.png"); if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath);
            }
            catch { }
        }
        private void CreateSettingRow(int x, int y, string label, string[] options, int idx, Action<int> onChange, out Label lblOut)
        {
            Label lblTitle = new Label { Text = label, Font = new Font("Arial", 16, FontStyle.Bold), ForeColor = Color.Gold, BackColor = Color.Transparent, AutoSize = false, Size = new Size(200, 50), TextAlign = ContentAlignment.MiddleLeft, Location = new Point(x, y + 5) }; this.Controls.Add(lblTitle);
            int cX = x + 220;
            Button btnPrev = CreateArrowButton("<"); btnPrev.Location = new Point(cX, y); this.Controls.Add(btnPrev);
            Label lblVal = new Label { Text = options[idx], Font = new Font("Arial", 14, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = false, Size = new Size(280, 50), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(cX + 50, y) }; this.Controls.Add(lblVal); lblOut = lblVal;
            Button btnNext = CreateArrowButton(">"); btnNext.Location = new Point(cX + 330, y); this.Controls.Add(btnNext);
            int curr = idx;
            btnPrev.Click += (s, e) => { curr--; if (curr < 0) curr = options.Length - 1; onChange(curr); };
            btnNext.Click += (s, e) => { curr++; if (curr >= options.Length) curr = 0; onChange(curr); };
        }
        private Button CreateArrowButton(string t) { return new Button { Text = t, Size = new Size(50, 50), Font = new Font("Arial", 18, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.FromArgb(100, 255, 255, 255), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }; }
        private void DrawRoundedButton(Button b, Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent); Rectangle r = new Rectangle(0, 0, b.Width, b.Height); GraphicsPath p = new GraphicsPath(); int d = 60; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); using (Brush br = new SolidBrush(b.BackColor)) g.FillPath(br, p); SizeF sz = g.MeasureString(b.Text, b.Font); g.DrawString(b.Text, b.Font, Brushes.White, (b.Width - sz.Width) / 2, (b.Height - sz.Height) / 2); }
        private void DrawSettingBar(Graphics g, Label l) { int x = l.Location.X - 50, y = l.Location.Y, w = 50 + l.Width + 50, h = 50; Rectangle r = new Rectangle(x, y, w, h); using (LinearGradientBrush b = new LinearGradientBrush(r, Color.Gray, Color.DarkGray, 90f)) { int rad = 20; GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, rad, rad, 180, 90); p.AddArc(r.Right - rad, r.Y, rad, rad, 270, 90); p.AddArc(r.Right - rad, r.Bottom - rad, rad, rad, 0, 90); p.AddArc(r.X, r.Bottom - rad, rad, rad, 90, 90); p.CloseFigure(); using (SolidBrush sb = new SolidBrush(Color.FromArgb(100, 255, 255, 255))) g.FillPath(sb, p); using (Pen pen = new Pen(Color.Silver, 1)) g.DrawPath(pen, p); } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.HighQuality; if (bgImage != null) g.DrawImage(bgImage, ClientRectangle); else g.Clear(Color.Black); if (titleImage != null) { int w = (int)(ClientRectangle.Width * 0.5); float r = (float)titleImage.Height / titleImage.Width; g.DrawImage(titleImage, (ClientRectangle.Width - w) / 2, (int)(ClientRectangle.Height * 0.05), w, (int)(w * r)); } using (SolidBrush b = new SolidBrush(Color.FromArgb(180, 0, 0, 0))) g.FillRectangle(b, menuAreaRect); using (Pen p = new Pen(Color.Gold, 2)) g.DrawRectangle(p, menuAreaRect); if (lblDiffValue != null) DrawSettingBar(g, lblDiffValue); if (lblSideValue != null) DrawSettingBar(g, lblSideValue); }
    }
}
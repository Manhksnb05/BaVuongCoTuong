using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

// QUAN TRỌNG: Đảm bảo namespace DatabaseService trùng với namespace ở đây (CoTuongGame)
// Nếu DatabaseService nằm ở namespace khác (VD: CoTuongDoAn), hãy thêm: using CoTuongDoAn;

namespace CoTuongGame
{
    public partial class FormPvESettings : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        // Dữ liệu hiển thị
        private string[] difficulties = { "TÂN THỦ", "CHUYÊN NGHIỆP", "KỲ THỦ" };
        private string[] times = { "15 PHÚT", "20 PHÚT", "30 PHÚT", "45 PHÚT", "60 PHÚT" };
        private string[] sides = { "QUÂN ĐỎ (ĐI TIÊN)", "QUÂN ĐEN (ĐI HẬU)", "NGẪU NHIÊN" };

        // Các Label để hiển thị giá trị hiện tại
        private Label lblDiffValue;
        private Label lblTimeValue;
        private Label lblSideValue;

        public FormPvESettings(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            // Cấu hình Form (Full màn hình, double buffer)
            this.Text = "Cờ Tướng - Cài Đặt (PvE)";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();

            // --- BƯỚC 1: LOAD CÀI ĐẶT TỪ DATABASE TRƯỚC KHI VẼ UI ---
            LoadSettingsFromDB();
            // ---------------------------------------------------------

            SetupSettingsUI();
            this.Resize += FormSettings_Resize;
            this.FormClosed += (s, e) => Application.Exit();
        }

        // --- HÀM MỚI: LẤY DỮ LIỆU TỪ DB LÊN ---
        private void LoadSettingsFromDB()
        {
            try
            {
                // Lấy setting có ModeName là "PvE"
                var setting = DatabaseService.GetSetting("PvE");

                // Cập nhật biến toàn cục GameSettings
                // Dùng ?? để phòng trường hợp null (nếu DB sinh ra int?)
                GameSettings.Difficulty = setting.Difficulty ?? 0;
                GameSettings.MatchTimeIndex = setting.TimeIndex ?? 1;
                GameSettings.SideIndex = setting.SideIndex ?? 0;
            }
            catch
            {
                // Nếu lỗi kết nối thì giữ nguyên mặc định
            }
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
            // Xóa hết control cũ nếu có
            this.Controls.Clear();

            // Tính toán vị trí bắt đầu
            int startY = (int)(this.ClientSize.Height * 0.40);
            int rowHeight = 80;
            int labelWidth = 250;
            int valueWidth = 300;
            int arrowSize = 50;

            // Tính khung chứa (Menu Area)
            int totalWidth = labelWidth + arrowSize + valueWidth + arrowSize;
            int totalHeight = rowHeight * 3 + 100;

            int startX = (this.ClientSize.Width - totalWidth) / 2;
            int currentY = startY;

            // Lưu khung nền để vẽ
            menuAreaRect = new Rectangle(startX - 50, startY - 30, totalWidth + 100, totalHeight + 60);

            // --- DÒNG 1: ĐỘ KHÓ ---
            CreateSettingRow(startX, currentY, "ĐỘ KHÓ", difficulties,
                GameSettings.Difficulty,
                (val) => { GameSettings.Difficulty = val; lblDiffValue.Text = difficulties[val]; },
                out lblDiffValue);

            // --- DÒNG 2: THỜI GIAN ---
            currentY += rowHeight;
            CreateSettingRow(startX, currentY, "THỜI GIAN", times,
                GameSettings.MatchTimeIndex,
                (val) => { GameSettings.MatchTimeIndex = val; lblTimeValue.Text = times[val]; },
                out lblTimeValue);

            // --- DÒNG 3: MÀU QUÂN ---
            currentY += rowHeight;
            CreateSettingRow(startX, currentY, "CHỌN PHE", sides,
                GameSettings.SideIndex,
                (val) => { GameSettings.SideIndex = val; lblSideValue.Text = sides[val]; },
                out lblSideValue);

            // --- DÒNG 4: NÚT LƯU & QUAY LẠI ---
            currentY += 100;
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

            // SỰ KIỆN CLICK NÚT SAVE
            btnSave.Click += (s, e) => {

                // --- BƯỚC 2: LƯU XUỐNG DATABASE ---
                DatabaseService.SaveSetting("PvE", GameSettings.Difficulty, GameSettings.MatchTimeIndex, GameSettings.SideIndex);
                // ----------------------------------

                this.Hide();
                if (parentForm != null)
                {
                    parentForm.Show();
                    parentForm.WindowState = FormWindowState.Maximized;
                }
            };

            // Vẽ bo tròn cho nút Save
            btnSave.Paint += (s, e) => DrawRoundedButton((Button)s, e.Graphics);
            this.Controls.Add(btnSave);
        }

        // Hàm tạo một dòng cài đặt hoàn chỉnh (Label trái + Mũi tên + Giá trị + Mũi tên)
        private void CreateSettingRow(int x, int y, string labelText, string[] options, int initialIndex, Action<int> onIndexChanged, out Label lblValueOutput)
        {
            // 1. Label Tiêu đề (Bên trái)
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

            // Tọa độ khu vực điều khiển (bên phải)
            int controlX = x + 220;

            // 2. Nút Mũi tên Trái (<)
            Button btnPrev = CreateArrowButton("<");
            btnPrev.Location = new Point(controlX, y);
            this.Controls.Add(btnPrev);

            // 3. Label hiển thị giá trị (Ở giữa)
            Label lblValue = new Label();
            // Đảm bảo index nằm trong giới hạn mảng (phòng hờ lỗi)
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

            // 4. Nút Mũi tên Phải (>)
            Button btnNext = CreateArrowButton(">");
            btnNext.Location = new Point(controlX + 50 + 280, y);
            this.Controls.Add(btnNext);

            // Logic bấm nút
            int currentIndex = initialIndex;
            btnPrev.Click += (s, e) => {
                currentIndex--;
                if (currentIndex < 0) currentIndex = options.Length - 1;
                onIndexChanged(currentIndex);
            };

            btnNext.Click += (s, e) => {
                currentIndex++;
                if (currentIndex >= options.Length) currentIndex = 0;
                onIndexChanged(currentIndex);
            };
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

        private void DrawRoundedButton(Button btn, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            Rectangle rect = new Rectangle(0, 0, btn.Width, btn.Height);
            int radius = 30;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            if (bgImage != null) g.DrawImage(bgImage, this.ClientRectangle);
            else g.Clear(Color.Black);

            if (titleImage != null)
            {
                int titleWidth = (int)(this.ClientSize.Width * 0.5);
                float ratio = (float)titleImage.Height / titleImage.Width;
                int titleHeight = (int)(titleWidth * ratio);
                g.DrawImage(titleImage, (this.ClientSize.Width - titleWidth) / 2, (int)(this.ClientSize.Height * 0.05), titleWidth, titleHeight);
            }

            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
            {
                g.FillRectangle(bgBrush, menuAreaRect);
            }
            using (Pen borderPen = new Pen(Color.Gold, 2))
            {
                g.DrawRectangle(borderPen, menuAreaRect);
            }

            if (lblDiffValue != null) DrawSettingBar(g, lblDiffValue);
            if (lblTimeValue != null) DrawSettingBar(g, lblTimeValue);
            if (lblSideValue != null) DrawSettingBar(g, lblSideValue);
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
                int r = 20;
                GraphicsPath path = new GraphicsPath();
                path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                path.AddArc(rect.X + rect.Width - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.X + rect.Width - r, rect.Y + rect.Height - r, r, r, 0, 90);
                path.AddArc(rect.X, rect.Y + rect.Height - r, r, r, 90, 90);
                path.CloseFigure();

                using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(100, 255, 255, 255)))
                {
                    g.FillPath(barBrush, path);
                }
                using (Pen p = new Pen(Color.Silver, 1)) g.DrawPath(p, path);
            }
        }
    }
}
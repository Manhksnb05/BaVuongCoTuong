using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormTrainingMenu : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        public FormTrainingMenu(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            // 1. Cấu hình Form (Giống hệt FormPvE)
            this.Text = "Cờ Tướng - Luyện Tập";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();
            SetupSubMenu();
            this.Resize += FormTrainingMenu_Resize;

            this.FormClosed += (s, e) => { if (parentForm != null) parentForm.Show(); };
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

        private void SetupSubMenu()
        {
            // --- THAY ĐỔI NỘI DUNG NÚT TẠI ĐÂY ---
            string[] options = {
                "BẮT ĐẦU ĐẤU LUYỆN", // Thay cho BO1/BO3
                "CÀI ĐẶT",
                "QUAY LẠI"
            };

            int startY = (int)(this.ClientSize.Height * 0.40);
            int stepY = 70;
            int buttonWidth = 400;
            int buttonHeight = 60;

            int totalHeight = options.Length * stepY;
            int menuAreaWidth = buttonWidth + 100;
            int menuAreaHeight = totalHeight + 40;

            int menuAreaX = (this.ClientSize.Width - menuAreaWidth) / 2;
            int menuAreaY = startY - 20;

            menuAreaRect = new Rectangle(menuAreaX, menuAreaY, menuAreaWidth, menuAreaHeight);

            for (int i = 0; i < options.Length; i++)
            {
                Button btn = CreateMenuButton(options[i], buttonWidth, buttonHeight);
                btn.Location = new Point((this.ClientSize.Width - btn.Width) / 2, startY + (i * stepY));
                btn.Tag = i; // Đánh dấu index để xử lý Resize
                btn.Click += SubMenuButton_Click;
                this.Controls.Add(btn);
            }
        }

        private Button CreateMenuButton(string text, int width, int height)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(width, height);
            btn.Font = new Font("Arial", 20, FontStyle.Bold);
            btn.ForeColor = Color.White;
            btn.BackColor = Color.Transparent;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btn.Cursor = Cursors.Hand;

            btn.MouseEnter += (s, e) => { btn.ForeColor = Color.Gold; };
            btn.MouseLeave += (s, e) => { btn.ForeColor = Color.White; };

            if (text == "QUAY LẠI")
            {
                btn.ForeColor = Color.LightSalmon;
                btn.MouseLeave += (s, e) => { btn.ForeColor = Color.LightSalmon; };
            }

            return btn;
        }

        private void SubMenuButton_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            string choice = btn.Text;

            if (choice == "BẮT ĐẦU ĐẤU LUYỆN")
            {
                var setting = DatabaseService.GetSetting("Training");
                GameSettings.Difficulty = setting.Difficulty ?? 0;
                // Không set thời gian, hoặc set thoải mái
                GameSettings.SideIndex = setting.SideIndex ?? 0;

                this.Hide();

                // THAY ĐỔI Ở ĐÂY: Thêm tham số 'true' ở cuối để bật chế độ Training
                // (Bạn sẽ thấy lỗi đỏ cho đến khi sửa xong Bước 3)
                FormGamePvE gameForm = new FormGamePvE(this, false, false, true);
                gameForm.Show();
            }
            else if (choice == "CÀI ĐẶT")
            {
                this.Hide();
                FormTrainingSettings settingsForm = new FormTrainingSettings(this);
                settingsForm.Show();
            }
            else if (choice == "QUAY LẠI")
            {
                this.Hide();
                if (parentForm != null)
                {
                    parentForm.Show();
                    parentForm.WindowState = FormWindowState.Maximized;
                }
            }
        }

        private void FormTrainingMenu_Resize(object sender, EventArgs e)
        {
            // Tính toán lại vị trí khi phóng to (Logic giống hệt FormPvE)
            int startY = (int)(this.ClientSize.Height * 0.40);
            int stepY = 70;
            int buttonWidth = 400;
            int totalButtons = 3; // Chỉ có 3 nút

            int totalHeight = totalButtons * stepY;
            int menuAreaWidth = buttonWidth + 100;
            int menuAreaHeight = totalHeight + 40;

            int menuAreaX = (this.ClientSize.Width - menuAreaWidth) / 2;
            int menuAreaY = startY - 20;

            menuAreaRect = new Rectangle(menuAreaX, menuAreaY, menuAreaWidth, menuAreaHeight);

            foreach (Control c in this.Controls)
            {
                if (c is Button btn && btn.Tag != null)
                {
                    int index = (int)btn.Tag;
                    btn.Location = new Point((this.ClientSize.Width - btn.Width) / 2, startY + (index * stepY));
                }
            }
            this.Invalidate();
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
                int titleX = (this.ClientSize.Width - titleWidth) / 2;
                int titleY = (int)(this.ClientSize.Height * 0.05);
                g.DrawImage(titleImage, titleX, titleY, titleWidth, titleHeight);
            }

            using (SolidBrush semiTransparentBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            {
                g.FillRectangle(semiTransparentBrush, menuAreaRect);
            }

            using (Pen borderPen = new Pen(Color.FromArgb(100, 255, 215, 0), 2))
            {
                g.DrawRectangle(borderPen, menuAreaRect);
            }
        }
    }
}
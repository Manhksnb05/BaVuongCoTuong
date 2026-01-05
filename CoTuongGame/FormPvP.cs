using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormPvP : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        public FormPvP(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            // 1. Cấu hình Form
            this.Text = "Cờ Tướng - Đánh Với Bạn"; // Đổi tiêu đề cửa sổ
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;

            // Mở toàn màn hình mặc định
            this.WindowState = FormWindowState.Maximized;

            LoadImages();
            SetupSubMenu();
            this.Resize += FormPvP_Resize;

            this.FormClosed += (s, e) => Application.Exit();
        }

        private void LoadImages()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                // Dùng chung ảnh nền và tiêu đề với các form khác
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
            // Danh sách Menu giống hệt PvE
            string[] options = {
                "ĐÁNH 1 VÁN (BO1)",
                "ĐÁNH 3 VÁN (BO3)",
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
                btn.Tag = i;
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

            if (choice.Contains("QUAY LẠI"))
            {
                this.Hide();
                if (parentForm != null)
                {
                    parentForm.Show();
                    parentForm.WindowState = FormWindowState.Maximized;
                }
            }
            else if (choice.Contains("ĐÁNH 1 VÁN") || choice.Contains("BO1"))
            {
                this.Hide();
                // SỬA LỖI: Gọi FormGamePvP thay vì Form1
                // Tham số false nghĩa là không phải BO3 (tức là BO1)
                FormGamePvP gameForm = new FormGamePvP(this, false);
                gameForm.Show();
            }
            else if (choice.Contains("ĐÁNH 3 VÁN") || choice.Contains("BO3"))
            {
                this.Hide();
                // SỬA LỖI: Gọi FormGamePvP với tham số true (BO3)
                FormGamePvP gameForm = new FormGamePvP(this, true);
                gameForm.Show();
            }
            else if (choice.Contains("CÀI ĐẶT"))
            {
                this.Hide();
                // Mở Form cài đặt PvP (Bạn đã tạo trước đó)
                FormPvPSettings settingsForm = new FormPvPSettings(this);
                settingsForm.Show();
            }
        }

        private void FormPvP_Resize(object sender, EventArgs e)
        {
            int startY = (int)(this.ClientSize.Height * 0.40);
            int stepY = 70;
            int buttonWidth = 400;
            int totalButtons = 4;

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
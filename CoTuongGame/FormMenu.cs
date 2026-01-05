using CoTuongGame.Models; // Để truy cập UserSession
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormMenu : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm; // Lưu Form cha (FormLogin)

        // --- SỬA LỖI Ở ĐÂY: Thêm tham số 'Form parent' vào Constructor ---
        public FormMenu(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent; // Lưu lại để dùng khi Đăng xuất

            this.Text = "Bá Vương Cờ Tướng - Menu Chính";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();
            SetupMenuUI();

            this.Resize += (s, e) => { SetupMenuUI(); this.Invalidate(); };

            // Nếu đóng form này mà không phải đăng xuất thì thoát hẳn App
            this.FormClosed += (s, e) => Application.Exit();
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

        private void SetupMenuUI()
        {
            this.Controls.Clear();

            // 1. Thêm nút ĐĂNG XUẤT (Góc trên trái)
            Button btnLogout = new Button();
            btnLogout.Text = "ĐĂNG XUẤT";
            btnLogout.Size = new Size(150, 50);
            btnLogout.Location = new Point(30, 30);
            btnLogout.BackColor = Color.DimGray;
            btnLogout.ForeColor = Color.White;
            btnLogout.Font = new Font("Arial", 12, FontStyle.Bold);
            btnLogout.FlatStyle = FlatStyle.Flat;
            btnLogout.Cursor = Cursors.Hand;
            btnLogout.Click += (s, e) => {
                this.Hide();
                UserSession.CurrentUser = null; // Xóa phiên đăng nhập

                // --- SỬA ĐOẠN NÀY ---
                if (parentForm is FormLogin loginForm)
                {
                    loginForm.ClearFields(); // Xóa sạch dữ liệu cũ
                    loginForm.Show();        // Hiện lại form login sạch sẽ
                }
                else
                {
                    parentForm.Show(); // Fallback (phòng hờ)
                }
            };
            this.Controls.Add(btnLogout);

            // 2. Danh sách các nút chức năng chính
            string[] options = {
                "ĐÁNH VỚI MÁY",
                "ĐÁNH VỚI BẠN",
                "GIẢI ĐẤU",
                "LUYỆN TẬP",
                "XEM LẠI TRẬN ĐẤU",
                "THOÁT GAME"
            };

            int startY = (int)(this.ClientSize.Height * 0.35);
            int stepY = 75;
            int buttonWidth = 400;
            int buttonHeight = 65;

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
                btn.Click += MenuButton_Click;
                this.Controls.Add(btn);
            }
        }

        private Button CreateMenuButton(string text, int width, int height)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(width, height);
            btn.Font = new Font("Arial", 18, FontStyle.Bold);
            btn.ForeColor = Color.White;
            btn.BackColor = Color.Transparent;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btn.Cursor = Cursors.Hand;

            btn.MouseEnter += (s, e) => { btn.ForeColor = Color.Gold; };
            btn.MouseLeave += (s, e) => { btn.ForeColor = Color.White; };

            return btn;
        }

        private void MenuButton_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            string choice = btn.Text;

            this.Hide();

            // Điều hướng
            if (choice == "ĐÁNH VỚI MÁY")
            {
                FormPvE pve = new FormPvE(this);
                pve.Show();
            }
            else if (choice == "ĐÁNH VỚI BẠN")
            {
                // Mở cài đặt PvP trước khi vào game
                FormPvP pvpMenu = new FormPvP(this);
                pvpMenu.Show();
            }
            else if (choice == "GIẢI ĐẤU")
            {
                FormTournament tour = new FormTournament(this);
                tour.Show();
            }
            else if (choice == "LUYỆN TẬP")
            {
                FormTrainingMenu training = new FormTrainingMenu(this);
                training.Show();
            }
            else if (choice == "XEM LẠI TRẬN ĐẤU")
            {
                FormReplayList replay = new FormReplayList(this);
                replay.Show();
            }
            else if (choice == "THOÁT GAME")
            {
                Application.Exit();
            }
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

            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
            {
                g.FillRectangle(bgBrush, menuAreaRect);
            }
            using (Pen borderPen = new Pen(Color.Gold, 2))
            {
                g.DrawRectangle(borderPen, menuAreaRect);
            }

            // --- HIỂN THỊ TÊN NGƯỜI DÙNG (Góc phải) ---
            if (UserSession.CurrentUser != null)
            {
                string welcome = $"Xin chào, {UserSession.CurrentUser.DisplayName}!";
                using (Font f = new Font("Arial", 16, FontStyle.Bold))
                {
                    SizeF size = g.MeasureString(welcome, f);
                    float x = this.ClientSize.Width - size.Width - 30;
                    float y = 30;

                    // Vẽ bóng chữ đen
                    g.DrawString(welcome, f, Brushes.Black, x + 2, y + 2);
                    // Vẽ chữ vàng
                    g.DrawString(welcome, f, Brushes.Gold, x, y);
                }
            }
        }
    }
}
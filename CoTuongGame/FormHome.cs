using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormHome : Form
    {
        private Image bgImage;      // Ảnh nền chất lượng cao
        private Image titleImage;   // Ảnh tiêu đề chữ trong suốt
        private Button btnPlay;

        public FormHome()
        {
            InitializeComponent();

            // 1. CẤU HÌNH FORM
            this.Text = "Cờ Tướng - Trang Chủ";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;

            // 2. Tải hình ảnh
            LoadImages();

            // 3. Tạo nút CHƠI NGAY
            CreatePlayButton();

            // 4. Đăng ký sự kiện Resize
            this.Resize += FormHome_Resize;
        }

        private void LoadImages()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                // Tải ảnh nền
                string bgPath = Path.Combine(assetsPath, "home_bg_4k.jpg");
                // Nếu không có ảnh 4k thì tìm ảnh thường
                if (!File.Exists(bgPath)) bgPath = Path.Combine(assetsPath, "home_bg.jpg");

                if (File.Exists(bgPath)) bgImage = Image.FromFile(bgPath);

                // Tải ảnh tiêu đề chữ
                string titlePath = Path.Combine(assetsPath, "title_text.png");
                if (File.Exists(titlePath)) titleImage = Image.FromFile(titlePath);
            }
            catch { }
        }

        private void CreatePlayButton()
        {
            btnPlay = new Button();
            btnPlay.Text = "CHƠI NGAY!";
            btnPlay.Font = new Font("Arial", 16, FontStyle.Bold);
            btnPlay.ForeColor = Color.White;
            btnPlay.BackColor = Color.Firebrick;
            btnPlay.FlatStyle = FlatStyle.Flat;
            btnPlay.FlatAppearance.BorderSize = 0;
            btnPlay.Cursor = Cursors.Hand;
            btnPlay.Size = new Size(200, 60);

            CenterButton();

            // Sửa lại sự kiện Click: Chuyển sang Form Menu thay vì vào thẳng bàn cờ
            btnPlay.Click += BtnPlay_Click;

            // Vẽ nút bo tròn
            btnPlay.Paint += (s, e) =>
            {
                Button btn = (Button)s;
                Graphics g = e.Graphics;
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

                using (Brush brush = new SolidBrush(btn.BackColor))
                {
                    g.FillPath(brush, path);
                }

                SizeF textSize = g.MeasureString(btn.Text, btn.Font);
                g.DrawString(btn.Text, btn.Font, Brushes.White,
                    (btn.Width - textSize.Width) / 2,
                    (btn.Height - textSize.Height) / 2);
            };

            GraphicsPath regionPath = new GraphicsPath();
            regionPath.AddArc(0, 0, 30, 30, 180, 90);
            regionPath.AddArc(btnPlay.Width - 30, 0, 30, 30, 270, 90);
            regionPath.AddArc(btnPlay.Width - 30, btnPlay.Height - 30, 30, 30, 0, 90);
            regionPath.AddArc(0, btnPlay.Height - 30, 30, 30, 90, 90);
            regionPath.CloseFigure();
            btnPlay.Region = new Region(regionPath);

            this.Controls.Add(btnPlay);
        }

        private void CenterButton()
        {
            if (btnPlay != null)
            {
                // Nút nằm ở 75% chiều cao màn hình (Dịch xuống dưới một chút cho thoáng)
                btnPlay.Location = new Point(
                    (this.ClientSize.Width - btnPlay.Width) / 2,
                    (int)(this.ClientSize.Height * 0.75)
                );
            }
        }

        private void FormHome_Resize(object sender, EventArgs e)
        {
            CenterButton();
            this.Invalidate();
        }

        private void BtnPlay_Click(object sender, EventArgs e)
        {
            this.Hide();
            // Mở FormLogin
            FormLogin loginForm = new FormLogin(this);
            loginForm.Show();
        }

        // --- PHẦN VẼ MỚI (Đã chỉnh sửa vị trí) ---
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // 1. VẼ ẢNH NỀN
            if (bgImage != null)
            {
                g.DrawImage(bgImage, this.ClientRectangle);
            }
            else
            {
                g.Clear(Color.AntiqueWhite);
            }

            // 2. VẼ ẢNH TIÊU ĐỀ (Đã chỉnh sửa vị trí)
            if (titleImage != null)
            {
                // THAY ĐỔI 1: Giảm độ rộng chữ xuống còn 50% màn hình (cũ là 60%) cho gọn
                int titleWidth = (int)(this.ClientSize.Width * 0.5);

                float ratio = (float)titleImage.Height / titleImage.Width;
                int titleHeight = (int)(titleWidth * ratio);

                int titleX = (this.ClientSize.Width - titleWidth) / 2;

                // THAY ĐỔI 2: Đẩy lên cao hơn. 
                // Chỉ cách mép trên 4% chiều cao màn hình (cũ là 10%)
                int titleY = (int)(this.ClientSize.Height * 0.04);

                // Vẽ ảnh chữ
                g.DrawImage(titleImage, titleX, titleY, titleWidth, titleHeight);
            }
        }
    }
}
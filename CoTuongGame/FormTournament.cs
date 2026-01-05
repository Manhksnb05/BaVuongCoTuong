using CoTuongGame;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormTournament : Form
    {
        private Image bgImage;
        private Image titleImage;
        private Rectangle menuAreaRect;
        private Form parentForm;

        // Biến để quản lý nút đầu tiên (để đổi màu/chữ)
        private Button btnStartContinue;

        public FormTournament(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            // --- THÊM DÒNG NÀY ---
            // Tự động tải tiến trình từ DB lên nếu có
            DatabaseService.LoadTournamentState();
            // ---------------------

            // 1. Cấu hình Form (Giống hệt FormPvP)
            this.Text = "Cờ Tướng - Giải Đấu";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.WindowState = FormWindowState.Maximized;

            LoadImages();
            SetupSubMenu();

            this.Resize += FormTournament_Resize;
            this.FormClosed += (s, e) => Application.Exit();

            // Sự kiện khi quay lại form này để cập nhật nút
            this.VisibleChanged += (s, e) => { if (this.Visible) UpdateMenuState(); };
        }

        private void LoadImages()
        {
            string assetsPath = Path.Combine(Application.StartupPath, "Assets");
            try
            {
                // Dùng chung ảnh nền và tiêu đề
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
            // Xác định text nút đầu tiên
            string firstBtnText = TournamentData.IsInProgress ? "TIẾP TỤC ĐẤU" : "BẮT ĐẦU ĐẤU GIẢI";

            // Danh sách Menu cho Giải Đấu
            string[] options = {
                firstBtnText,
                "HỒ SƠ KỲ THỦ",
                "CÀI ĐẶT",
                "QUAY LẠI"
            };

            // Tính toán vị trí giống FormPvP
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

                // Lưu tham chiếu nút đầu tiên
                if (i == 0) btnStartContinue = btn;

                this.Controls.Add(btn);
            }

            // Cập nhật màu sắc nút đầu tiên
            UpdateMenuState();
        }

        private Button CreateMenuButton(string text, int width, int height)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(width, height);
            btn.Font = new Font("Arial", 20, FontStyle.Bold); // Font giống FormPvP
            btn.ForeColor = Color.White;
            btn.BackColor = Color.Transparent;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btn.Cursor = Cursors.Hand;

            btn.MouseEnter += (s, e) => { btn.ForeColor = Color.Gold; };
            btn.MouseLeave += (s, e) => {
                // Xử lý màu khi rời chuột (Giữ màu xanh cho nút Tiếp tục)
                if (btn.Text == "TIẾP TỤC ĐẤU") btn.ForeColor = Color.Lime;
                else if (btn.Text == "QUAY LẠI") btn.ForeColor = Color.LightSalmon;
                else btn.ForeColor = Color.White;
            };

            if (text == "QUAY LẠI")
            {
                btn.ForeColor = Color.LightSalmon;
            }

            return btn;
        }

        private void SubMenuButton_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            string choice = btn.Text;

            if (choice == "QUAY LẠI")
            {
                this.Hide();
                if (parentForm != null)
                {
                    parentForm.Show();
                    parentForm.WindowState = FormWindowState.Maximized;
                }
            }
            else if (choice == "BẮT ĐẦU ĐẤU GIẢI")
            {
                if (MessageBox.Show("Bạn muốn đăng ký tham gia giải đấu mới?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    TournamentData.StartNewTournament();
                    UpdateMenuState();
                    StartRoundMatch();
                }
            }
            else if (choice == "TIẾP TỤC ĐẤU")
            {
                StartRoundMatch();
            }
            else if (choice == "HỒ SƠ KỲ THỦ")
            {
                this.Hide();
                FormPlayerStats stats = new FormPlayerStats(this);
                stats.Show();
            }
            // Trong FormTournament.cs
            else if (choice == "CÀI ĐẶT")
            {
                this.Hide();
                // Mở Form cài đặt giải đấu mới tạo
                FormTournamentSettings settingsForm = new FormTournamentSettings(this);
                settingsForm.Show();
            }
        }

        // Hàm cập nhật giao diện nút Bắt đầu/Tiếp tục
        private void UpdateMenuState()
        {
            if (btnStartContinue != null)
            {
                if (TournamentData.IsInProgress)
                {
                    btnStartContinue.Text = "TIẾP TỤC ĐẤU";
                    btnStartContinue.ForeColor = Color.Lime;
                }
                else
                {
                    btnStartContinue.Text = "BẮT ĐẦU ĐẤU GIẢI";
                    btnStartContinue.ForeColor = Color.White;
                }
            }
        }

        // Logic vào trận đấu
        private void StartRoundMatch()
        {
            this.Hide();
            FormTournamentBracket bracket = new FormTournamentBracket(this);
            bracket.Show();
        }

        private void FormTournament_Resize(object sender, EventArgs e)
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

            // Vẽ nền
            if (bgImage != null) g.DrawImage(bgImage, this.ClientRectangle);
            else g.Clear(Color.Black);

            // Vẽ tiêu đề
            if (titleImage != null)
            {
                int titleWidth = (int)(this.ClientSize.Width * 0.5);
                float ratio = (float)titleImage.Height / titleImage.Width;
                int titleHeight = (int)(titleWidth * ratio);
                int titleX = (this.ClientSize.Width - titleWidth) / 2;
                int titleY = (int)(this.ClientSize.Height * 0.05);
                g.DrawImage(titleImage, titleX, titleY, titleWidth, titleHeight);
            }

            // Vẽ khung mờ (Rect đen trong suốt)
            using (SolidBrush semiTransparentBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            {
                g.FillRectangle(semiTransparentBrush, menuAreaRect);
            }

            // Vẽ viền vàng
            using (Pen borderPen = new Pen(Color.FromArgb(100, 255, 215, 0), 2))
            {
                g.DrawRectangle(borderPen, menuAreaRect);
            }
        }
    }
}
using CoTuongGame.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormLogin : Form
    {
        private Image bgImage;
        private Form parentForm;

        // Controls
        private Panel pnlContainer;
        private TextBox txtUsername, txtPassword, txtDisplayName, txtConfirmPass;
        private Panel pnlUser, pnlPass, pnlName, pnlConfirm;
        private Button btnAction, btnSwitch, btnBack;
        private Label lblTitle;

        private bool isRegistering = false;

        // Màu sắc
        private Color colorGold = Color.FromArgb(255, 215, 0);
        private Color colorRed = Color.Firebrick;
        private Color colorGreen = Color.LimeGreen;
        private Color colorDarkOverlay = Color.FromArgb(220, 20, 20, 30);

        public FormLogin(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Đăng Nhập - Bá Vương Cờ Tướng";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.DoubleBuffered = true;

            LoadImages();
            SetupUI();

            this.Resize += (s, e) => CenterPanel();
            
        }

        private void LoadImages()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "Assets", "game_bg.jpg");
                if (File.Exists(path)) bgImage = Image.FromFile(path);
            }
            catch { }
        }

        private void SetupUI()
        {
            // 1. CONTAINER
            pnlContainer = new Panel();
            pnlContainer.Size = new Size(550, 680); // Tăng chiều cao chút để chứa đủ
            pnlContainer.BackColor = Color.Transparent;
            pnlContainer.Paint += PnlContainer_Paint;
            this.Controls.Add(pnlContainer);

            // 2. TIÊU ĐỀ
            lblTitle = new Label();
            lblTitle.Text = "ĐĂNG NHẬP";
            lblTitle.Font = new Font("Arial", 32, FontStyle.Bold);
            lblTitle.ForeColor = colorGold;
            lblTitle.AutoSize = false;
            lblTitle.Size = new Size(550, 70);
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblTitle.Location = new Point(0, 40);
            lblTitle.BackColor = Color.Transparent;
            pnlContainer.Controls.Add(lblTitle);

            // 3. INPUT FIELDS
            int startY = 140;
            int gap = 85; // Tăng khoảng cách giữa các dòng
            int centerX = (550 - 450) / 2;

            // Username
            pnlUser = CreateStyledInputPanel(centerX, startY, "👤", "Tên đăng nhập...", false, out txtUsername);
            pnlContainer.Controls.Add(pnlUser);

            // Display Name
            pnlName = CreateStyledInputPanel(centerX, startY + gap, "🏷️", "Tên hiển thị...", false, out txtDisplayName);
            pnlContainer.Controls.Add(pnlName);

            // Password
            pnlPass = CreateStyledInputPanel(centerX, startY + gap * 2, "🔒", "Mật khẩu...", true, out txtPassword);
            pnlContainer.Controls.Add(pnlPass);

            // Confirm Password
            pnlConfirm = CreateStyledInputPanel(centerX, startY + gap * 3, "🛡️", "Nhập lại mật khẩu...", true, out txtConfirmPass, txtPassword);
            pnlContainer.Controls.Add(pnlConfirm);

            // 4. BUTTONS
            btnAction = new Button();
            btnAction.Text = "VÀO GAME";
            btnAction.Size = new Size(450, 65);
            btnAction.Location = new Point(centerX, 500); // Đẩy xuống thấp hơn chút
            btnAction.ForeColor = Color.White;
            btnAction.Font = new Font("Arial", 18, FontStyle.Bold);
            btnAction.FlatStyle = FlatStyle.Flat;
            btnAction.FlatAppearance.BorderSize = 0;
            btnAction.Cursor = Cursors.Hand;
            btnAction.Paint += BtnAction_Paint;
            btnAction.Click += BtnAction_Click;
            pnlContainer.Controls.Add(btnAction);

            this.AcceptButton = btnAction;

            btnSwitch = new Button();
            btnSwitch.Text = "Chưa có tài khoản? Đăng ký ngay";
            btnSwitch.Size = new Size(450, 40);
            btnSwitch.Location = new Point(centerX, 580);
            btnSwitch.ForeColor = Color.WhiteSmoke;
            btnSwitch.BackColor = Color.Transparent;
            btnSwitch.FlatStyle = FlatStyle.Flat;
            btnSwitch.FlatAppearance.BorderSize = 0;
            btnSwitch.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnSwitch.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnSwitch.Font = new Font("Arial", 11, FontStyle.Underline);
            btnSwitch.Cursor = Cursors.Hand;
            btnSwitch.Click += (s, e) => ToggleMode();
            pnlContainer.Controls.Add(btnSwitch);

            btnBack = new Button();
            btnBack.Text = "X";
            btnBack.Size = new Size(40, 40);
            btnBack.Location = new Point(500, 10);
            btnBack.ForeColor = Color.Gray;
            btnBack.BackColor = Color.Transparent;
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Font = new Font("Arial", 14, FontStyle.Bold);
            btnBack.Cursor = Cursors.Hand;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            pnlContainer.Controls.Add(btnBack);

            // Init
            isRegistering = true;
            ToggleMode();
            CenterPanel();
        }

        // --- HÀM TẠO INPUT PANEL (ĐÃ CHỈNH SỬA TỌA ĐỘ) ---
        private Panel CreateStyledInputPanel(int x, int y, string icon, string placeholder, bool isPass, out TextBox txtOut, TextBox refPasswordBox = null)
        {
            Panel pnl = new Panel();
            pnl.Size = new Size(450, 60); // Tăng chiều cao panel lên 60 để thoáng hơn
            pnl.Location = new Point(x, y);
            pnl.BackColor = Color.Transparent;

            // 1. Icon
            Label lblIcon = new Label();
            lblIcon.Text = icon;
            lblIcon.Font = new Font("Segoe UI", 18);
            lblIcon.ForeColor = Color.Silver;
            lblIcon.AutoSize = true;
            // Đặt icon sát lề trái, căn giữa theo chiều dọc
            lblIcon.Location = new Point(10, 12);
            pnl.Controls.Add(lblIcon);

            // 2. TextBox
            TextBox txt = new TextBox();
            txt.Size = new Size(330, 30); // Giảm chiều rộng để tránh đè lên icon Mắt

            // --- SỬA LỖI Ở ĐÂY: Dời X từ 50 -> 70 để tránh bị Icon che mất chữ cái đầu ---
            txt.Location = new Point(70, 16);

            txt.Font = new Font("Arial", 14);
            txt.ForeColor = Color.Gray;
            txt.Text = placeholder;
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = Color.FromArgb(40, 40, 40);

            txt.Enter += (s, e) => {
                if (txt.Text == placeholder)
                {
                    txt.Text = "";
                    txt.ForeColor = Color.White;
                    if (isPass) txt.PasswordChar = '●'; // Mặc định là dấu chấm tròn
                }
                pnl.Invalidate();
            };
            txt.Leave += (s, e) => {
                if (string.IsNullOrWhiteSpace(txt.Text))
                {
                    txt.Text = placeholder;
                    txt.ForeColor = Color.Gray;
                    if (isPass) txt.PasswordChar = '\0';
                }
                pnl.Invalidate();
            };

            if (refPasswordBox != null)
            {
                txt.TextChanged += (s, e) => pnl.Invalidate();
            }

            pnl.Controls.Add(txt);
            txtOut = txt;

            // 3. Icon Mắt (Show/Hide Password)
            if (isPass)
            {
                Label lblEye = new Label();
                lblEye.Text = "👁";
                lblEye.Font = new Font("Segoe UI", 14);
                lblEye.ForeColor = Color.Gray;
                lblEye.AutoSize = true;
                lblEye.Location = new Point(410, 15); // Đặt ở góc phải
                lblEye.Cursor = Cursors.Hand;

                lblEye.Click += (s, e) => {
                    if (txt.Text == placeholder) return;

                    // Logic: Nếu đang là chấm tròn -> Hiện chữ. Ngược lại -> Chấm tròn.
                    if (txt.PasswordChar == '●')
                    {
                        txt.PasswordChar = '\0';
                        lblEye.ForeColor = colorGold;
                    }
                    else
                    {
                        txt.PasswordChar = '●';
                        lblEye.ForeColor = Color.Gray;
                    }
                };
                pnl.Controls.Add(lblEye);
            }

            // 4. Vẽ đường gạch chân
            pnl.Paint += (s, e) => {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.HighQuality;

                // Vẽ nền TextBox trùng màu để che đi nền form nếu cần
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(40, 40, 40)))
                    g.FillRectangle(bg, 65, 5, 380, 40);

                Color lineColor = Color.Gray;
                int lineWidth = 1;

                if (txt.Focused)
                {
                    lineColor = colorGold;
                    lineWidth = 3;
                }

                // Check mật khẩu khớp (Viền Xanh/Đỏ)
                if (refPasswordBox != null && !string.IsNullOrEmpty(txt.Text) && txt.Text != placeholder)
                {
                    if (txt.Text == refPasswordBox.Text)
                    {
                        lineColor = colorGreen;
                    }
                    else
                    {
                        lineColor = colorRed;
                    }
                    lineWidth = 3;
                }

                using (Pen p = new Pen(lineColor, lineWidth))
                {
                    // Vẽ đường kẻ ở đáy (Y = 50)
                    g.DrawLine(p, 65, 50, 445, 50);
                }
            };

            return pnl;
        }

        private void PnlContainer_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            Rectangle r = pnlContainer.ClientRectangle;
            r.Width -= 1; r.Height -= 1;
            int radius = 40;

            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, radius, radius, 180, 90);
            path.AddArc(r.Right - radius, r.Y, radius, radius, 270, 90);
            path.AddArc(r.Right - radius, r.Bottom - radius, radius, radius, 0, 90);
            path.AddArc(r.X, r.Bottom - radius, radius, radius, 90, 90);
            path.CloseFigure();

            using (SolidBrush b = new SolidBrush(colorDarkOverlay)) g.FillPath(b, path);
            using (Pen p = new Pen(colorGold, 2)) g.DrawPath(p, path);
        }

        private void BtnAction_Paint(object sender, PaintEventArgs e)
        {
            Button btn = sender as Button;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            Rectangle r = btn.ClientRectangle;
            int radius = 30;

            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, radius, radius, 180, 90);
            path.AddArc(r.Right - radius, r.Y, radius, radius, 270, 90);
            path.AddArc(r.Right - radius, r.Bottom - radius, radius, radius, 0, 90);
            path.AddArc(r.X, r.Bottom - radius, radius, radius, 90, 90);
            path.CloseFigure();

            using (LinearGradientBrush brush = new LinearGradientBrush(r, Color.OrangeRed, Color.DarkRed, 90f)) g.FillPath(brush, path);
            SizeF sz = g.MeasureString(btn.Text, btn.Font);
            g.DrawString(btn.Text, btn.Font, Brushes.White, (btn.Width - sz.Width) / 2, (btn.Height - sz.Height) / 2);
        }

        private void ToggleMode()
        {
            isRegistering = !isRegistering;

            if (isRegistering)
            {
                lblTitle.Text = "ĐĂNG KÝ";
                pnlName.Visible = true;
                pnlConfirm.Visible = true;

                // Cập nhật vị trí các panel
                pnlUser.Location = new Point(pnlUser.Location.X, 130);
                pnlName.Location = new Point(pnlName.Location.X, 215); // Tăng khoảng cách
                pnlPass.Location = new Point(pnlPass.Location.X, 300);
                pnlConfirm.Location = new Point(pnlConfirm.Location.X, 385);

                btnAction.Text = "TẠO TÀI KHOẢN";
                btnAction.Location = new Point(btnAction.Location.X, 480);
                btnSwitch.Text = "Đã có tài khoản? Đăng nhập ngay";
                btnSwitch.Location = new Point(btnSwitch.Location.X, 560);
            }
            else
            {
                lblTitle.Text = "ĐĂNG NHẬP";
                pnlName.Visible = false;
                pnlConfirm.Visible = false;

                pnlUser.Location = new Point(pnlUser.Location.X, 180);
                pnlPass.Location = new Point(pnlPass.Location.X, 280);

                btnAction.Text = "VÀO GAME";
                btnAction.Location = new Point(btnAction.Location.X, 420);
                btnSwitch.Text = "Chưa có tài khoản? Đăng ký ngay";
                btnSwitch.Location = new Point(btnSwitch.Location.X, 500);
            }
        }

        private void BtnAction_Click(object sender, EventArgs e)
        {
            string u = txtUsername.Text.Trim();
            string p = txtPassword.Text;

            if (u.Contains("...") || p.Contains("...") || string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!"); return;
            }

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    if (isRegistering)
                    {
                        string name = txtDisplayName.Text.Trim();
                        string cf = txtConfirmPass.Text;

                        if (p != cf) { MessageBox.Show("Mật khẩu nhập lại không khớp!"); return; }
                        if (name.Contains("...") || string.IsNullOrEmpty(name)) name = u;

                        if (db.Users.Any(x => x.Username == u))
                        {
                            MessageBox.Show("Tên đăng nhập đã tồn tại!"); return;
                        }

                        var newUser = new User
                        {
                            Username = u,
                            Password = UserSession.HashPassword(p),
                            DisplayName = name,
                            CreatedDate = DateTime.Now
                        };

                        db.Users.Add(newUser);
                        db.SaveChanges();

                        MessageBox.Show("Đăng ký thành công! Hãy đăng nhập.");
                        ToggleMode();
                    }
                    else
                    {
                        string hashPass = UserSession.HashPassword(p);
                        var user = db.Users.FirstOrDefault(x => x.Username == u && x.Password == hashPass);

                        if (user != null)
                        {
                            UserSession.CurrentUser = user;
                            MessageBox.Show($"Chào mừng {user.DisplayName} trở lại!");
                            this.Hide();
                            FormMenu menu = new FormMenu(this);
                            menu.Show();
                        }
                        else
                        {
                            MessageBox.Show("Sai thông tin đăng nhập!");
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void CenterPanel()
        {
            if (pnlContainer != null)
            {
                pnlContainer.Location = new Point(
                    (this.ClientSize.Width - pnlContainer.Width) / 2,
                    (this.ClientSize.Height - pnlContainer.Height) / 2
                );
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (bgImage != null) e.Graphics.DrawImage(bgImage, this.ClientRectangle);
            else e.Graphics.Clear(Color.Black);
        }

        // --- THÊM HÀM NÀY VÀO CUỐI CLASS FormLogin (nhưng trước dấu đóng ngoặc nhọn cuối cùng) ---

        public void ClearFields()
        {
            // 1. Xóa nội dung trong các TextBox
            // Ta set lại placeholder mặc định
            txtUsername.Text = "Tên đăng nhập...";
            txtUsername.ForeColor = Color.Gray;

            txtPassword.Text = "Mật khẩu...";
            txtPassword.ForeColor = Color.Gray;
            txtPassword.PasswordChar = '\0'; // Bỏ ẩn mật khẩu vì đang hiện placeholder

            txtDisplayName.Text = "Tên hiển thị...";
            txtDisplayName.ForeColor = Color.Gray;

            txtConfirmPass.Text = "Nhập lại mật khẩu...";
            txtConfirmPass.ForeColor = Color.Gray;
            txtConfirmPass.PasswordChar = '\0';

            // 2. Reset về chế độ Đăng nhập
            isRegistering = true; // Mẹo: Set thành true trước...
            ToggleMode();         // ...rồi gọi Toggle để nó chuyển về false (Đăng nhập) và cập nhật UI chuẩn xác

            // 3. Vẽ lại các panel để cập nhật màu sắc gạch chân về xám (chưa focus)
            pnlUser.Invalidate();
            pnlPass.Invalidate();
            pnlName.Invalidate();
            pnlConfirm.Invalidate();
        }
    }
}
using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

namespace CoTuongGame
{
    public partial class FormReplayList : Form
    {
        private Form parentForm;
        private FlowLayoutPanel flowPanel;
        private Image bgImage;
        private Panel pnlBottom; // Panel chứa 2 nút chức năng dưới cùng

        public FormReplayList(Form parent)
        {
            InitializeComponent();
            this.parentForm = parent;

            this.Text = "Danh Sách Lịch Sử Đấu";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.DoubleBuffered = true;

            LoadImages();
            SetupUI();
            LoadDataFromDB();
        }

        private void LoadImages()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "Assets", "menu_bg.jpg");
                if (File.Exists(path)) bgImage = Image.FromFile(path);
            }
            catch { }
        }

        private void SetupUI()
        {
            this.Controls.Clear();

            // 1. Nút Quay Lại (Góc trên trái)
            Button btnBack = new Button();
            btnBack.Text = "↩ QUAY LẠI";
            btnBack.Size = new Size(150, 50);
            btnBack.Location = new Point(30, 30);
            btnBack.BackColor = Color.Firebrick;
            btnBack.ForeColor = Color.White;
            btnBack.Font = new Font("Arial", 12, FontStyle.Bold);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Click += (s, e) => { this.Hide(); parentForm.Show(); };
            this.Controls.Add(btnBack);

            // 2. FlowLayoutPanel (Danh sách trận đấu)
            flowPanel = new FlowLayoutPanel();
            flowPanel.Location = new Point(100, 130);
            flowPanel.Size = new Size(this.Width - 200, this.Height - 250);
            flowPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            flowPanel.BackColor = Color.FromArgb(150, 0, 0, 0); // Nền đen trong suốt
            flowPanel.AutoScroll = true;
            flowPanel.FlowDirection = FlowDirection.TopDown;
            flowPanel.WrapContents = false;
            flowPanel.Padding = new Padding(20);
            this.Controls.Add(flowPanel);

            // 3. Panel Chứa Nút Chức Năng (Ở dưới đáy)
            pnlBottom = new Panel();
            pnlBottom.Height = 80;
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.BackColor = Color.Transparent;
            this.Controls.Add(pnlBottom);

            // Tính toán vị trí để 2 nút nằm cân đối
            int btnWidth = 300;
            int btnHeight = 50;
            int gap = 20; // Khoảng cách giữa 2 nút
            int totalWidth = (btnWidth * 2) + gap;

            // Tọa độ X bắt đầu để nhóm nút nằm giữa
            int startX = (this.ClientSize.Width - totalWidth) / 2;
            int btnY = 15; // Cách đáy panel một chút

            // A. NÚT THỐNG KÊ CHIẾN TÍCH
            Button btnStats = new Button();
            btnStats.Text = "📊 THỐNG KÊ CHIẾN TÍCH";
            btnStats.Size = new Size(btnWidth, btnHeight);
            btnStats.Location = new Point(startX, btnY);
            btnStats.Anchor = AnchorStyles.Top; // Để khi resize nó vẫn canh theo panel
            btnStats.BackColor = Color.FromArgb(0, 120, 215); // Màu xanh dương
            btnStats.ForeColor = Color.White;
            btnStats.Font = new Font("Arial", 12, FontStyle.Bold);
            btnStats.FlatStyle = FlatStyle.Flat;
            btnStats.Cursor = Cursors.Hand;
            btnStats.Click += (s, e) => {
                FormStatistics stats = new FormStatistics(this);
                this.Hide();
                stats.Show();
            };
            pnlBottom.Controls.Add(btnStats);

            // B. NÚT TẢI FILE BIÊN BẢN (IMPORT)
            Button btnImport = new Button();
            btnImport.Text = "📂 TẢI FILE BIÊN BẢN TRẬN ĐẤU";
            btnImport.Size = new Size(btnWidth, btnHeight);
            btnImport.Location = new Point(startX + btnWidth + gap, btnY);
            btnImport.Anchor = AnchorStyles.Top;
            btnImport.BackColor = Color.DarkGoldenrod; // Màu vàng đất
            btnImport.ForeColor = Color.White;
            btnImport.Font = new Font("Arial", 12, FontStyle.Bold);
            btnImport.FlatStyle = FlatStyle.Flat;
            btnImport.Cursor = Cursors.Hand;
            btnImport.Click += BtnImport_Click;
            pnlBottom.Controls.Add(btnImport);
        }

        private void LoadDataFromDB()
        {
            try
            {
                // Dọn dẹp dữ liệu rác (nếu có logic này trong DatabaseService)
                // DatabaseService.CleanupOldReplays(); 

                using (var db = new CoTuongDBEntities())
                {
                    int currentUserId = UserSession.CurrentUser != null ? UserSession.CurrentUser.Id : -1;

                    // Lấy dữ liệu sắp xếp theo ngày mới nhất
                    var data = db.GameReplays
                        .Where(r => r.UserId == currentUserId)
                        .OrderByDescending(r => r.DatePlayed)
                        .ToList();

                    flowPanel.Controls.Clear();

                    if (data.Count == 0)
                    {
                        Label lbl = new Label
                        {
                            Text = "Chưa có dữ liệu trận đấu nào.",
                            ForeColor = Color.White,
                            AutoSize = true,
                            Font = new Font("Arial", 14)
                        };
                        flowPanel.Controls.Add(lbl);
                        return;
                    }

                    // Tính chiều rộng thẻ để vừa vặn panel (trừ đi thanh cuộn)
                    int cardWidth = flowPanel.ClientSize.Width - 50;

                    foreach (var match in data)
                    {
                        ReplayCard card = new ReplayCard(
                            match.Id,
                            match.GameMode,
                            match.Result,
                            match.OpponentName,
                            match.DatePlayed ?? DateTime.Now,
                            match.TotalMoves ?? 0,
                            cardWidth
                        );

                        card.CardClick += Card_CardClick;     // Sự kiện Xem lại
                        card.ExportClick += Card_ExportClick; // Sự kiện Xuất file

                        flowPanel.Controls.Add(card);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message); }
        }

        // --- SỰ KIỆN: XEM LẠI TRẬN ĐẤU (DB) ---
        private void Card_CardClick(object sender, EventArgs e)
        {
            if (sender is ReplayCard card)
            {
                FormReplayPlayer player = new FormReplayPlayer(this, card.ReplayId);
                this.Hide();
                player.Show();
            }
        }

        // --- SỰ KIỆN: XUẤT FILE (EXPORT) ---
        private void Card_ExportClick(object sender, EventArgs e)
        {
            ReplayCard card = sender as ReplayCard;
            if (card == null) return;

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    var match = db.GameReplays.FirstOrDefault(x => x.Id == card.ReplayId);
                    if (match == null) return;

                    var moves = JsonSerializer.Deserialize<List<MoveRecord>>(match.MoveListJson);

                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("=== BIÊN BẢN CỜ TƯỚNG (BÁ VƯƠNG CỜ TƯỚNG) ===");
                    sb.AppendLine($"Ngày đấu: {match.DatePlayed}");
                    sb.AppendLine($"Chế độ: {match.GameMode}");
                    sb.AppendLine($"Kết quả: {match.Result}");
                    sb.AppendLine($"Người chơi (Đỏ): {UserSession.CurrentUser?.DisplayName ?? "Bạn"}");
                    sb.AppendLine($"Đối thủ (Đen): {match.OpponentName}");
                    sb.AppendLine("---------------------------------------------");
                    sb.AppendLine("DANH SÁCH NƯỚC ĐI:");
                    sb.AppendLine("");

                    for (int i = 0; i < moves.Count; i += 2)
                    {
                        int turn = (i / 2) + 1;
                        string red = moves[i].Notation;
                        string black = (i + 1 < moves.Count) ? moves[i + 1].Notation : "...";
                        sb.AppendLine($"{turn}. {red,-10} {black}");
                    }

                    sb.AppendLine("");
                    sb.AppendLine("---------------------------------------------");
                    sb.AppendLine("[SYSTEM_DATA_DO_NOT_EDIT]");
                    sb.AppendLine(match.MoveListJson); // Lưu JSON để Import lại chính xác

                    SaveFileDialog sfd = new SaveFileDialog();
                    sfd.Filter = "Text File|*.txt";
                    sfd.FileName = $"TranDau_{match.DatePlayed:yyyyMMdd_HHmm}.txt";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show("Xuất biên bản thành công!", "Thông báo");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi xuất file: " + ex.Message);
            }
        }

        // --- SỰ KIỆN: NHẬP FILE (IMPORT) - LOGIC MẠNH MẼ ---
        private void BtnImport_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Text File|*.txt";
            ofd.Title = "Chọn file biên bản trận đấu";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);

                    string jsonLine = "";
                    List<string> rawMoves = new List<string>();
                    string p1 = "Người chơi 1";
                    string p2 = "Người chơi 2";

                    foreach (var line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        string l = line.Trim();

                        // 1. Tìm JSON (Ưu tiên file game tạo)
                        if (l.StartsWith("[") && l.EndsWith("]"))
                        {
                            // Kiểm tra sơ bộ xem có giống JSON MoveRecord không
                            if (l.Contains("FromX") && l.Contains("ToY"))
                                jsonLine = l;
                        }

                        // 2. Tìm Tên (Để hiển thị)
                        if (l.Contains("Đỏ):") && l.Contains(":"))
                        {
                            var parts = l.Split(':');
                            if (parts.Length > 1) p1 = parts[1].Trim();
                        }
                        if (l.Contains("Đen):") && l.Contains(":"))
                        {
                            var parts = l.Split(':');
                            if (parts.Length > 1) p2 = parts[1].Trim();
                        }

                        // 3. Tìm nước đi Text (VD: "1. P2-5")
                        if (char.IsDigit(l[0]) && l.IndexOf('.') > 0 && l.IndexOf('.') < 5)
                        {
                            int dotIndex = l.IndexOf('.');
                            string content = l.Substring(dotIndex + 1); // Lấy sau dấu chấm

                            // Cắt chuỗi an toàn bằng Space/Tab
                            var moveParts = content.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                            if (moveParts.Length > 0) rawMoves.Add(moveParts[0]); // Nước Đỏ
                            if (moveParts.Length > 1) rawMoves.Add(moveParts[1]); // Nước Đen
                        }
                    }

                    List<MoveRecord> moves = null;

                    // Ưu tiên dùng JSON nếu có
                    if (!string.IsNullOrEmpty(jsonLine))
                    {
                        try { moves = JsonSerializer.Deserialize<List<MoveRecord>>(jsonLine); }
                        catch { /* JSON lỗi thì thử dùng text */ }
                    }

                    // Nếu không có JSON (hoặc lỗi), dùng Parser để dịch Text
                    if ((moves == null || moves.Count == 0) && rawMoves.Count > 0)
                    {
                        // Giả định NotationParser đã được cập nhật logic an toàn
                        moves = NotationParser.ParseTextToMoves(rawMoves);
                    }

                    if (moves != null && moves.Count > 0)
                    {
                        FormReplayPlayer player = new FormReplayPlayer(this, moves, p1, p2);
                        this.Hide();
                        player.Show();
                    }
                    else
                    {
                        MessageBox.Show("Không tìm thấy nước đi hợp lệ nào trong file!", "Lỗi đọc file");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi xử lý file: " + ex.Message);
                }
            }
        }

        // --- VẼ GIAO DIỆN ---
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Vẽ nền
            if (bgImage != null) e.Graphics.DrawImage(bgImage, this.ClientRectangle);
            else e.Graphics.Clear(Color.FromArgb(20, 30, 40));

            // Vẽ tiêu đề lớn
            using (Font f = new Font("Arial", 36, FontStyle.Bold))
            {
                string title = "LỊCH SỬ ĐẤU";
                SizeF s = e.Graphics.MeasureString(title, f);
                float x = (this.ClientSize.Width - s.Width) / 2;
                // Bóng đổ
                e.Graphics.DrawString(title, f, Brushes.Black, x + 3, 43);
                // Chữ chính
                e.Graphics.DrawString(title, f, Brushes.Gold, x, 40);
            }
        }

        // --- XỬ LÝ KHI THAY ĐỔI KÍCH THƯỚC CỬA SỔ ---
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            // Cập nhật lại chiều rộng các thẻ Card
            if (flowPanel != null)
            {
                int newWidth = flowPanel.ClientSize.Width - 50;
                foreach (Control c in flowPanel.Controls)
                {
                    if (c is ReplayCard card) card.Width = newWidth;
                }
            }

            // Cập nhật vị trí các nút ở dưới đáy
            if (pnlBottom != null && pnlBottom.Controls.Count >= 2)
            {
                int btnWidth = 300;
                int gap = 20;
                int totalWidth = (btnWidth * 2) + gap;
                int startX = (pnlBottom.Width - totalWidth) / 2;

                // Giả định thứ tự add controls: 0 là Stats, 1 là Import
                if (pnlBottom.Controls[0] is Button btnStats)
                    btnStats.Location = new Point(startX, 15);

                if (pnlBottom.Controls[1] is Button btnImport)
                    btnImport.Location = new Point(startX + btnWidth + gap, 15);
            }
        }
    }
}
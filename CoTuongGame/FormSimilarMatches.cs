using CoTuongGame.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

namespace CoTuongGame
{
    public partial class FormSimilarMatches : Form
    {
        private List<SearchResult> results; // Danh sách kết quả tìm được
        private Form parentForm; // Form cha (FormReplayPlayer)
        private FlowLayoutPanel flowPanel; // Panel chứa các thẻ kết quả
        private Image bgImage; // Hình nền

        public FormSimilarMatches(Form parent, List<SearchResult> foundMatches)
        {
            InitializeComponent();
            this.parentForm = parent;
            this.results = foundMatches;

            this.Text = "Kết Quả Tìm Kiếm Thế Cờ";
            // Kích thước form (rộng hơn một chút để hiển thị thẻ đẹp)
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            // Để form có thể resize được
            this.FormBorderStyle = FormBorderStyle.Sizable;
            // Không cho maximize
            this.MaximizeBox = false;
            this.DoubleBuffered = true; // Giảm hiện tượng nhấp nháy

            LoadImages();
            SetupUI();
            LoadData();
        }

        // Tải hình nền (dùng chung hình nền với các form khác)
        private void LoadImages()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "Assets", "home_bg_4k.jpg");
                if (File.Exists(path)) bgImage = Image.FromFile(path);
            }
            catch { }
        }

        private void SetupUI()
        {
            this.Controls.Clear();

            // 1. Tiêu đề (Label lớn ở trên cùng)
            Label lblTitle = new Label();
            lblTitle.Text = $"TÌM THẤY {results.Count} TRẬN ĐẤU CÓ THẾ CỜ TƯƠNG TỰ";
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 80; // Chiều cao tiêu đề
            lblTitle.Font = new Font("Arial", 24, FontStyle.Bold); // Font lớn
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblTitle.ForeColor = Color.Red; // Màu vàng nổi bật
            lblTitle.BackColor = Color.Transparent; // Nền trong suốt
            this.Controls.Add(lblTitle);

            // 2. FlowLayoutPanel (Panel chứa các thẻ)
            flowPanel = new FlowLayoutPanel();
            // Vị trí và kích thước (chừa lề)
            flowPanel.Location = new Point(50, 100);
            flowPanel.Size = new Size(this.Width - 100, this.Height - 150);
            // Neo vào 4 cạnh để resize theo form
            flowPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            // Nền đen trong suốt
            flowPanel.BackColor = Color.FromArgb(150, 0, 0, 0);
            // Cho phép cuộn dọc
            flowPanel.AutoScroll = true;
            // Xếp các thẻ từ trên xuống dưới
            flowPanel.FlowDirection = FlowDirection.TopDown;
            // Không tự động xuống dòng (để giữ 1 cột)
            flowPanel.WrapContents = false;
            // Khoảng cách đệm bên trong panel
            flowPanel.Padding = new Padding(20);
            this.Controls.Add(flowPanel);
        }

        // Tải dữ liệu và tạo các thẻ kết quả
        private void LoadData()
        {
            flowPanel.Controls.Clear();

            // Tính chiều rộng cho các thẻ (độ rộng panel - thanh cuộn - padding)
            int cardWidth = flowPanel.ClientSize.Width - 40;

            foreach (var item in results)
            {
                // Tạo thẻ kết quả mới
                MatchResultCard card = new MatchResultCard(item, cardWidth);
                // Gán sự kiện Click nút "Xem Ngay"
                card.ViewClick += Card_ViewClick;
                // Thêm thẻ vào FlowLayoutPanel
                flowPanel.Controls.Add(card);
            }
        }

        // Sự kiện khi bấm nút "XEM NGAY" trên một thẻ
        // Trong FormSimilarMatches.cs

        private void Card_ViewClick(object sender, EventArgs e)
        {
            if (sender is MatchResultCard card)
            {
                var item = card.SearchData;

                // LẤY TRỰC TIẾP TÊN ĐÃ LƯU (KHÔNG CẦN TÁCH CHUỖI NỮA)
                string p1 = item.Player1Name;
                string p2 = item.Player2Name;

                // Mở form xem lại với đúng tên của cặp đấu đó
                FormReplayPlayer player = new FormReplayPlayer(parentForm, item.MoveList, p1, p2, item.MoveIndex);
                player.Show();

                // this.Close(); // Tùy chọn đóng form tìm kiếm
            }
        }

        // Vẽ hình nền cho form
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (bgImage != null)
                e.Graphics.DrawImage(bgImage, this.ClientRectangle);
            else
                e.Graphics.Clear(Color.FromArgb(20, 30, 40)); // Nền tối dự phòng
        }

        // Xử lý khi resize form: cập nhật chiều rộng các thẻ
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (flowPanel != null)
            {
                int newWidth = flowPanel.ClientSize.Width - 40;
                foreach (Control c in flowPanel.Controls)
                {
                    if (c is MatchResultCard card)
                    {
                        card.Width = newWidth;
                    }
                }
            }
        }
    }
}
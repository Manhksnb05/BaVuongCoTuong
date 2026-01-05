using CoTuongGame.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D; // Cần để vẽ bo tròn
using System.Windows.Forms;

namespace CoTuongGame
{
    // Class này đại diện cho một thẻ kết quả tìm kiếm
    public class MatchResultCard : Panel
    {
        // Dữ liệu của kết quả tìm kiếm (để khi bấm nút Xem Ngay sẽ biết mở trận nào, nước nào)
        public SearchResult SearchData { get; private set; }

        // Sự kiện khi người dùng bấm nút "XEM NGAY"
        public event EventHandler ViewClick;

        private Button btnView; // Nút "XEM NGAY"

        public MatchResultCard(SearchResult data, int width)
        {
            this.SearchData = data;
            // Thiết lập cơ bản cho Panel
            this.Size = new Size(width, 110); // Chiều cao 110px như thẻ gốc
            this.BackColor = Color.FromArgb(200, 40, 40, 40); // Nền tối, hơi trong suốt (RGBA)
            this.Margin = new Padding(0, 0, 0, 15); // Khoảng cách dưới giữa các thẻ
            this.Cursor = Cursors.Default; // Con trỏ mặc định
            this.Padding = new Padding(20); // Khoảng cách đệm bên trong

            SetupUI();
        }

        private void SetupUI()
        {
            // 1. Tên Trận Đấu (Góc trên trái)
            Label lblTitle = new Label();
            lblTitle.Text = SearchData.MatchName; // VD: VS MÁY TÍNH
            lblTitle.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTitle.ForeColor = Color.Gold; // Màu vàng cho tên trận
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 20);
            this.Controls.Add(lblTitle);

            // 2. Thông tin chi tiết (Dưới tên trận)
            Label lblInfo = new Label();
            // Hiển thị "Tìm thấy tại nước thứ X"
            lblInfo.Text = $"Tìm thấy tại nước thứ {SearchData.MoveIndex + 1}";
            lblInfo.Font = new Font("Arial", 11, FontStyle.Regular);
            lblInfo.ForeColor = Color.Silver; // Màu bạc
            lblInfo.AutoSize = true;
            lblInfo.Location = new Point(20, 55);
            this.Controls.Add(lblInfo);

            // 3. Kết Quả Trận Đấu (Bên Phải, Chữ To)
            Label lblResult = new Label();
            string resultText = "";
            Color resultColor = Color.Gray;

            // Xác định chữ và màu dựa trên kết quả (Win/Loss/Draw)
            if (SearchData.Result == "Win")
            {
                resultText = "CHIẾN THẮNG";
                resultColor = Color.LimeGreen;
            }
            else if (SearchData.Result == "Loss")
            {
                resultText = "THẤT BẠI";
                resultColor = Color.Red;
            }
            else
            {
                resultText = "HÒA";
                resultColor = Color.Silver;
            }

            lblResult.Text = resultText;
            lblResult.Font = new Font("Arial", 16, FontStyle.Bold);
            lblResult.ForeColor = resultColor;
            lblResult.AutoSize = false; // Tắt auto-size để căn lề
            // Chiều rộng đủ lớn, căn lề phải, neo vào góc trên phải
            lblResult.Size = new Size(250, 30);
            lblResult.TextAlign = ContentAlignment.MiddleRight;
            lblResult.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            // Vị trí: Width - LabelWidth - MarginRight (20px)
            lblResult.Location = new Point(this.Width - 250 - 20, 20);
            this.Controls.Add(lblResult);

            // 4. Nút "XEM NGAY" (Bên Phải, Dưới Kết Quả)
            btnView = new Button();
            btnView.Text = "👁 XEM NGAY";
            // Kích thước nút (giống nút Xuất File)
            btnView.Size = new Size(140, 40);
            btnView.Font = new Font("Arial", 11, FontStyle.Bold);
            // Màu xanh dương cho nút Xem Ngay (để khác biệt một chút với nút Xuất)
            btnView.BackColor = Color.FromArgb(0, 122, 204);
            btnView.ForeColor = Color.White;
            btnView.FlatStyle = FlatStyle.Flat;
            btnView.FlatAppearance.BorderSize = 0; // Không viền
            btnView.Cursor = Cursors.Hand;
            // Neo vào góc phải
            btnView.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            // Vị trí: Căn thẳng hàng dọc với Label Kết Quả
            btnView.Location = new Point(this.Width - 140 - 20, 55);

            // Gán sự kiện Click: Khi bấm nút, kích hoạt sự kiện ViewClick của thẻ
            btnView.Click += (s, e) => { ViewClick?.Invoke(this, EventArgs.Empty); };
            this.Controls.Add(btnView);
        }

        // Ghi đè phương thức vẽ để tạo viền vàng và bo tròn nhẹ
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Vẽ viền vàng
            using (Pen p = new Pen(Color.Gold, 2))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; // Làm mịn nét vẽ
                // Tạo hình chữ nhật bo tròn (radius = 5)
                GraphicsPath path = RoundedRect(new Rectangle(1, 1, this.Width - 2, this.Height - 2), 5);
                e.Graphics.DrawPath(p, path);
            }
        }

        // Hàm hỗ trợ tạo hình chữ nhật bo tròn
        private GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius == 0) { path.AddRectangle(bounds); return path; }

            path.AddArc(arc, 180, 90); // Góc trên trái
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90); // Góc trên phải
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);   // Góc dưới phải
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);  // Góc dưới trái
            path.CloseFigure();
            return path;
        }
    }
}
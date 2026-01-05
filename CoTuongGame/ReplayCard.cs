using System;
using System.Drawing;
using System.Windows.Forms;

namespace CoTuongGame
{
    public class ReplayCard : Panel
    {
        public int ReplayId { get; private set; }
        public event EventHandler CardClick;
        public event EventHandler ExportClick;

        private Button btnExport;

        public ReplayCard(int id, string mode, string result, string opponent, DateTime date, int moves, int width)
        {
            this.ReplayId = id;
            this.Size = new Size(width, 110);
            this.BackColor = Color.FromArgb(40, 40, 40);
            this.Margin = new Padding(0, 0, 0, 20);
            this.Cursor = Cursors.Hand;

            // 1. Tên Đối Thủ (Bên Trái - Giữ nguyên neo Trái)
            Label lblTitle = new Label();
            lblTitle.Text = $"VS {opponent}";
            lblTitle.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTitle.ForeColor = Color.Gold;
            lblTitle.Location = new Point(20, 20);
            lblTitle.AutoSize = true;
            this.Controls.Add(lblTitle);

            // 2. Thông tin chi tiết (Bên Trái - Giữ nguyên neo Trái)
            Label lblInfo = new Label();
            lblInfo.Text = $"{mode} | {moves} nước đi | {date:dd/MM/yyyy HH:mm}";
            lblInfo.Font = new Font("Arial", 11, FontStyle.Regular);
            lblInfo.ForeColor = Color.Silver;
            lblInfo.Location = new Point(20, 55);
            lblInfo.AutoSize = true;
            this.Controls.Add(lblInfo);

            // --- PHẦN CHỈNH SỬA: ĐẨY SÁT LỀ PHẢI VÀ NEO LẠI ---

            // 3. Kết Quả (Bên Phải)
            Label lblResult = new Label();
            lblResult.Text = (result == "Win") ? "CHIẾN THẮNG" : (result == "Loss" ? "THẤT BẠI" : "HÒA");

            lblResult.Font = new Font("Arial", 16, FontStyle.Bold); // Chữ to rõ
            lblResult.ForeColor = (result == "Win") ? Color.LimeGreen : (result == "Loss" ? Color.Red : Color.Gray);

            lblResult.AutoSize = false;
            lblResult.Size = new Size(300, 35); // Khung chữ rộng để không bị cắt
            lblResult.TextAlign = ContentAlignment.MiddleRight; // Căn chữ sang phải trong khung

            // QUAN TRỌNG: Neo vào cạnh PHẢI (Right) và TRÊN (Top)
            // Khi Card dãn ra, Label này sẽ trôi theo cạnh phải
            lblResult.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            // Đặt vị trí: Width - LabelWidth - Margin (15px)
            lblResult.Location = new Point(width - 300 - 15, 15);

            this.Controls.Add(lblResult);

            // 4. Nút Xuất File (Bên Phải)
            btnExport = new Button();
            btnExport.Text = "💾 Xuất File";

            btnExport.Size = new Size(140, 40); // Nút to hơn (140x40)
            btnExport.Font = new Font("Arial", 11, FontStyle.Bold);
            btnExport.BackColor = Color.Teal;
            btnExport.ForeColor = Color.White;
            btnExport.FlatStyle = FlatStyle.Flat;
            btnExport.FlatAppearance.BorderSize = 0;
            btnExport.Cursor = Cursors.Hand;

            // QUAN TRỌNG: Neo vào cạnh PHẢI
            btnExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            // Đặt vị trí: Width - ButtonWidth - Margin (15px)
            // Căn thẳng hàng dọc bên phải với Label Kết quả
            btnExport.Location = new Point(width - 140 - 15, 55);

            btnExport.Click += (s, e) => { ExportClick?.Invoke(this, EventArgs.Empty); };
            this.Controls.Add(btnExport);

            // --- Sự kiện Click nền ---
            this.Click += (s, e) => CardClick?.Invoke(this, EventArgs.Empty);
            foreach (Control c in this.Controls)
            {
                if (c != btnExport)
                    c.Click += (s, e) => CardClick?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Color.Gold, 2))
            {
                e.Graphics.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }
}
using System.Security.Cryptography;
using System.Text;
using CoTuongGame.Models; // Dòng này quan trọng để nhận diện class User từ Model

namespace CoTuongGame
{
    public static class UserSession
    {
        // Biến toàn cục lưu người dùng đang đăng nhập
        public static User CurrentUser { get; set; } = null;

        // Hàm mã hóa mật khẩu (Để không lưu pass thô lộ liễu)
        public static string HashPassword(string password)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.ASCII.GetBytes(password);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("X2"));
                }
                return sb.ToString();
            }
        }
    }
}
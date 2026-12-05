using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;

namespace PMQLNhaTro
{
    // Người dùng đang đăng nhập (null khi chưa đăng nhập)
    public static class PhienDangNhap
    {
        public static UserInfo NguoiDung { get; set; }
    }

    public enum Quyen
    {
        XemDichVu,      // Trang Dịch vụ (bảng giá dịch vụ)
        XemThongKe,     // Trang Thống kê (doanh thu)
        QuanLyPhong,    // Thêm / sửa / xóa phòng trọ (giá thuê)
        XoaDuLieu,      // Nút Xóa trên mọi màn hình
        QuanLyTaiKhoan  // Trang Quản lý tài khoản (chỉ Admin)
    }

    public static class PhanQuyen
    {
        public const string Admin = "Admin";
        public const string QuanLy = "Quản lý";
        public const string NhanVien = "Nhân viên";

        // Bảng phân quyền: sửa ở đây nếu muốn đổi quyền của từng vai trò.
        // Vai trò không có trong bảng (hoặc chưa đăng nhập) không có quyền nào trong danh sách này.
        private static readonly Dictionary<string, HashSet<Quyen>> BangQuyen = new Dictionary<string, HashSet<Quyen>>
        {
            [Admin] = new HashSet<Quyen> { Quyen.XemDichVu, Quyen.XemThongKe, Quyen.QuanLyPhong, Quyen.XoaDuLieu, Quyen.QuanLyTaiKhoan },
            [QuanLy] = new HashSet<Quyen> { Quyen.XemDichVu, Quyen.XemThongKe, Quyen.QuanLyPhong, Quyen.XoaDuLieu },
            [NhanVien] = new HashSet<Quyen>()
        };

        public static bool Co(Quyen quyen)
        {
            string vaiTro = PhienDangNhap.NguoiDung?.VaiTro;
            return vaiTro != null && BangQuyen.TryGetValue(vaiTro, out var ds) && ds.Contains(quyen);
        }

        // Dùng ở đầu các hàm xử lý: báo cho người dùng và trả về false nếu không có quyền
        public static bool KiemTra(Quyen quyen)
        {
            if (Co(quyen)) return true;
            MessageBox.Show("Bạn không có quyền thực hiện chức năng này.\nVui lòng liên hệ quản lý.",
                            "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // Quyền cần có để mở một trang (theo Tag của nút menu)
        public static bool DuocMoTrang(string tag)
        {
            switch (tag)
            {
                case "DichVu": return Co(Quyen.XemDichVu);
                case "ThongKe": return Co(Quyen.XemThongKe);
                case "TaiKhoan": return Co(Quyen.QuanLyTaiKhoan);
                default: return PhienDangNhap.NguoiDung != null;
            }
        }

        // Ẩn nút khi không có quyền
        public static void AnNeuKhongCo(Quyen quyen, params UIElement[] cacNut)
        {
            if (Co(quyen)) return;
            foreach (var nut in cacNut)
            {
                nut.Visibility = Visibility.Collapsed;
            }
        }
    }

    // Mã hóa mật khẩu bằng BCrypt
    public static class MatKhau
    {
        private const int WorkFactor = 11;
        public const int DoDaiToiThieu = 6;
        private static readonly Regex DangBCrypt = new Regex(@"^\$2[abxy]?\$\d{2}\$[./A-Za-z0-9]{53}$");

        // Quy tắc cho mật khẩu mới. Trả về thông báo lỗi, hoặc null nếu hợp lệ.
        // (Màn hình đăng nhập tự cắt khoảng trắng hai đầu nên không cho phép khoảng trắng ở đầu/cuối.)
        public static string KiemTraMatKhauMoi(string matKhau, string nhapLai)
        {
            if (matKhau.Length < DoDaiToiThieu) return $"Mật khẩu phải có ít nhất {DoDaiToiThieu} ký tự!";
            if (matKhau.Trim() != matKhau) return "Mật khẩu không được bắt đầu hoặc kết thúc bằng khoảng trắng!";
            if (matKhau != nhapLai) return "Mật khẩu nhập lại không khớp!";
            return null;
        }

        public static string MaHoa(string matKhau) => BCrypt.Net.BCrypt.HashPassword(matKhau, WorkFactor);

        public static bool LaBanMaHoa(string giaTriLuu) => giaTriLuu != null && DangBCrypt.IsMatch(giaTriLuu);

        public static bool KiemTra(string matKhau, string giaTriLuu)
        {
            if (!LaBanMaHoa(giaTriLuu))
            {
                // Mật khẩu cũ còn lưu dạng chữ thường (dữ liệu trước khi mã hóa)
                return giaTriLuu != null && matKhau == giaTriLuu;
            }
            try
            {
                return BCrypt.Net.BCrypt.Verify(matKhau, giaTriLuu);
            }
            catch (Exception)
            {
                return false; // chuỗi lưu bị hỏng
            }
        }

        // Mã hóa tất cả mật khẩu còn lưu dạng chữ thường. Trả về số tài khoản đã mã hóa.
        public static int MaHoaMatKhauCu(SqlConnection conn)
        {
            var canMaHoa = new List<KeyValuePair<int, string>>();
            using (var cmd = new SqlCommand("SELECT MaTaiKhoan, MatKhau FROM TaiKhoan", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    string luu = reader.GetString(1);
                    if (!LaBanMaHoa(luu))
                    {
                        canMaHoa.Add(new KeyValuePair<int, string>(reader.GetInt32(0), luu));
                    }
                }
            }

            foreach (var tk in canMaHoa)
            {
                // Điều kiện MatKhau = @Cu: không ghi đè nếu mật khẩu vừa bị đổi ở nơi khác
                using (var cmd = new SqlCommand(
                    "UPDATE TaiKhoan SET MatKhau = @Moi, NgayCapNhat = GETDATE() WHERE MaTaiKhoan = @Ma AND MatKhau = @Cu", conn))
                {
                    cmd.Parameters.AddWithValue("@Moi", MaHoa(tk.Value));
                    cmd.Parameters.AddWithValue("@Ma", tk.Key);
                    cmd.Parameters.AddWithValue("@Cu", tk.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            return canMaHoa.Count;
        }
    }
}

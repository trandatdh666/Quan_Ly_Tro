using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    // Người dùng đang đăng nhập tự đổi mật khẩu của mình.
    public partial class DoiMatKhau : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;

        public bool DaDoiMatKhau { get; private set; }

        public DoiMatKhau()
        {
            InitializeComponent();
            var nguoiDung = PhienDangNhap.NguoiDung;
            if (nguoiDung != null)
            {
                txtTieuDe.Text = $"ĐỔI MẬT KHẨU — {nguoiDung.TenDangNhap}";
            }
            txtGoiY.Text = $"Mật khẩu mới tối thiểu {MatKhau.DoDaiToiThieu} ký tự và phải khác mật khẩu hiện tại.";
            Loaded += (s, e) => pwdHienTai.Focus();
        }

        private void BtnLuu_Click(object sender, RoutedEventArgs e)
        {
            var nguoiDung = PhienDangNhap.NguoiDung;
            if (nguoiDung == null)
            {
                Close();
                return;
            }

            string hienTai = pwdHienTai.Password;
            string moi = pwdMoi.Password;

            if (hienTai.Length == 0)
            {
                BaoLoi("Vui lòng nhập mật khẩu hiện tại!", pwdHienTai);
                return;
            }

            string loi = MatKhau.KiemTraMatKhauMoi(moi, pwdXacNhan.Password);
            if (loi != null)
            {
                BaoLoi(loi, pwdMoi);
                return;
            }

            if (moi == hienTai.Trim())
            {
                BaoLoi("Mật khẩu mới phải khác mật khẩu hiện tại!", pwdMoi);
                return;
            }

            try
            {
                btnLuu.IsEnabled = false;
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string luuHienTai;
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT MatKhau FROM TaiKhoan WHERE MaTaiKhoan = @Ma AND TrangThai = N'Hoạt động'", conn))
                    {
                        cmd.Parameters.AddWithValue("@Ma", nguoiDung.MaTaiKhoan);
                        luuHienTai = cmd.ExecuteScalar() as string;
                    }

                    if (luuHienTai == null)
                    {
                        BaoLoi("Tài khoản không còn hoạt động. Vui lòng liên hệ quản trị viên.", null);
                        return;
                    }

                    // Màn hình đăng nhập cắt khoảng trắng hai đầu, nên so sánh theo cùng cách
                    if (!MatKhau.KiemTra(hienTai.Trim(), luuHienTai))
                    {
                        pwdHienTai.Clear();
                        BaoLoi("Mật khẩu hiện tại không đúng!", pwdHienTai);
                        return;
                    }

                    // Điều kiện MatKhau = @Cu: không ghi đè nếu mật khẩu vừa bị đổi ở nơi khác (vd. Admin đặt lại)
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE TaiKhoan SET MatKhau = @Moi, NgayCapNhat = GETDATE() WHERE MaTaiKhoan = @Ma AND MatKhau = @Cu", conn))
                    {
                        cmd.Parameters.AddWithValue("@Moi", MatKhau.MaHoa(moi));
                        cmd.Parameters.AddWithValue("@Ma", nguoiDung.MaTaiKhoan);
                        cmd.Parameters.AddWithValue("@Cu", luuHienTai);
                        if (cmd.ExecuteNonQuery() == 0)
                        {
                            BaoLoi("Mật khẩu vừa được thay đổi ở nơi khác. Vui lòng thử lại.", pwdHienTai);
                            return;
                        }
                    }
                }

                DaDoiMatKhau = true;
                MessageBox.Show("Đổi mật khẩu thành công!\nLần đăng nhập sau hãy dùng mật khẩu mới.",
                                "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            catch (Exception ex)
            {
                BaoLoi("Lỗi kết nối cơ sở dữ liệu: " + ex.Message, null);
            }
            finally
            {
                btnLuu.IsEnabled = true;
            }
        }

        private void BaoLoi(string thongBao, Control oCanSua)
        {
            txtLoi.Text = thongBao;
            txtLoi.Visibility = Visibility.Visible;
            oCanSua?.Focus();
        }
    }
}

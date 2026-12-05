using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Configuration;

namespace PMQLNhaTro
{
    public partial class DangNhap : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;

        public DangNhap()
        {
            InitializeComponent();
            txtTenDangNhap.Text = string.Empty; // Đặt trống trường tên đăng nhập
            txtMatKhau.Password = string.Empty; // Đặt trống trường mật khẩu
            txtTenDangNhap.KeyDown += TextBox_KeyDown;
            txtMatKhau.KeyDown += PasswordBox_KeyDown;
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                txtMatKhau.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnDangNhap_Click(sender, e);
            }
        }

        private void BtnDangNhap_Click(object sender, RoutedEventArgs e)
        {
            string tenDangNhap = txtTenDangNhap.Text.Trim();
            string matKhau = txtMatKhau.Password.Trim();

            if (string.IsNullOrEmpty(tenDangNhap))
            {
                HienThiThongBao("Vui lòng nhập tên đăng nhập!", Brushes.Red);
                txtTenDangNhap.Focus();
                return;
            }

            if (string.IsNullOrEmpty(matKhau))
            {
                HienThiThongBao("Vui lòng nhập mật khẩu!", Brushes.Red);
                txtMatKhau.Focus();
                return;
            }

            btnDangNhap.IsEnabled = false;
            btnDangNhap.Content = "Đang đăng nhập...";
            HienThiThongBao("Đang xác thực...", Brushes.Orange);

            try
            {
                var thongTinNguoiDung = KiemTraDangNhap(tenDangNhap, matKhau);

                if (thongTinNguoiDung != null)
                {
                    HienThiThongBao("Đăng nhập thành công!", Brushes.Green);
                    PhienDangNhap.NguoiDung = thongTinNguoiDung;

                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                }
                else
                {
                    HienThiThongBao("Tên đăng nhập hoặc mật khẩu không chính xác!", Brushes.Red);
                    txtMatKhau.Clear();
                    txtTenDangNhap.Focus();
                }
            }
            catch (Exception ex)
            {
                HienThiThongBao("Lỗi kết nối: " + ex.Message, Brushes.Red);
            }
            finally
            {
                btnDangNhap.IsEnabled = true;
                btnDangNhap.Content = "ĐĂNG NHẬP";
            }
        }

        private UserInfo KiemTraDangNhap(string tenDangNhap, string matKhau)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"SELECT MaTaiKhoan, TenDangNhap, HoTen, Email, VaiTro, TrangThai, MatKhau 
                                   FROM TaiKhoan 
                                   WHERE TenDangNhap = @TenDangNhap AND TrangThai = N'Hoạt động'";

                    UserInfo nguoiDung = null;
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedPassword = reader.GetString(6); // MatKhau (bản mã hóa BCrypt)
                                if (MatKhau.KiemTra(matKhau, storedPassword))
                                {
                                    nguoiDung = new UserInfo
                                    {
                                        MaTaiKhoan = reader.GetInt32(0), // MaTaiKhoan
                                        TenDangNhap = reader.GetString(1), // TenDangNhap
                                        HoTen = reader.GetString(2), // HoTen
                                        Email = reader.IsDBNull(3) ? "" : reader.GetString(3), // Email
                                        VaiTro = reader.GetString(4), // VaiTro
                                        TrangThai = reader.GetString(5) // TrangThai
                                    };
                                }
                            }
                        }
                    }

                    if (nguoiDung != null)
                    {
                        // Mã hóa các mật khẩu còn lưu dạng chữ thường (dữ liệu cũ). Lỗi ở bước này không chặn đăng nhập.
                        try
                        {
                            MatKhau.MaHoaMatKhauCu(connection);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Không mã hóa được mật khẩu cũ: {ex}");
                        }
                    }
                    return nguoiDung;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Không thể kết nối đến cơ sở dữ liệu: " + ex.Message);
            }
        }

        private void HienThiThongBao(string message, Brush color)
        {
            txtThongBao.Text = message;
            txtThongBao.Foreground = color;
            txtThongBao.Visibility = Visibility.Visible;
        }

        private void BtnQuenMatKhau_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Tính năng quên mật khẩu đang được phát triển.\n\nVui lòng liên hệ quản trị viên để được hỗ trợ.",
                          "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnThoat_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc muốn thoát ứng dụng?", "Xác nhận",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }
    }

    public class UserInfo
    {
        public int MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string VaiTro { get; set; }
        public string TrangThai { get; set; }
    }
}
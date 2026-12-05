using System;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var nguoiDung = PhienDangNhap.NguoiDung;
            txtUserInfo.Text = nguoiDung != null ? $"Xin chào, {nguoiDung.HoTen} ({nguoiDung.VaiTro})" : "";

            // Ẩn các trang không có quyền
            PhanQuyen.AnNeuKhongCo(Quyen.XemDichVu, btnDichVu);
            PhanQuyen.AnNeuKhongCo(Quyen.XemThongKe, btnThongKe);
            PhanQuyen.AnNeuKhongCo(Quyen.QuanLyTaiKhoan, btnTaiKhoan);

            // Hiển thị Trang chủ mặc định
            MainContentControl.Content = new TrangChu(); // Giả sử bạn có UserControl TrangChu
            UpdateMenuButtonStyle(btnTrangChu);
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                try
                {
                    string tag = button.Tag.ToString();
                    if (!PhanQuyen.DuocMoTrang(tag))
                    {
                        MessageBox.Show("Bạn không có quyền truy cập trang này.", "Không có quyền",
                                        MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Cập nhật style cho nút được chọn
                    UpdateMenuButtonStyle(button);

                    // Cập nhật nội dung dựa vào tag

                    switch (tag)
                    {
                        case "TrangChu":
                            MainContentControl.Content = new TrangChu();
                            break;
                        case "PhongTro":
                            try
                            {
                                MainContentControl.Content = new PhongTro();
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Lỗi khi tải trang Phòng Trọ:\n{ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                                              "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);

                                // Hiển thị thông báo lỗi trong content thay vì crash
                                var errorGrid = new Grid();
                                var errorText = new TextBlock
                                {
                                    Text = $"Không thể tải trang Phòng Trọ.\nLỗi: {ex.Message}",
                                    HorizontalAlignment = HorizontalAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Center,
                                    FontSize = 16,
                                    Foreground = System.Windows.Media.Brushes.Red,
                                    TextWrapping = TextWrapping.Wrap
                                };
                                errorGrid.Children.Add(errorText);
                                MainContentControl.Content = errorGrid;
                            }
                            break;
                        case "KhachThue":
                            MainContentControl.Content = new KhachThue();
                            break;
                        case "HopDong":
                            MainContentControl.Content = new HopDong();
                            break;
                        case "DichVu":
                            MainContentControl.Content = new DichVu();
                            break;
                        case "HoaDon":
                            MainContentControl.Content = new HoaDon();
                            break;
                        case "ChiTietHoaDon":
                            MainContentControl.Content = new ChiTietHoaDon();
                            break;
                        case "ThanhToan":
                            MainContentControl.Content = new ThanhToan();
                            break;
                        case "ThongKe":
                            MainContentControl.Content = new ThongKe();
                            break;
                        case "TaiKhoan":
                            MainContentControl.Content = new QuanLyTaiKhoan();
                            break;
                        default:
                            MainContentControl.Content = new Grid(); // Nội dung mặc định
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi không xác định:\n{ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                                  "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void UpdateMenuButtonStyle(Button activeButton)
        {
            // Đặt lại style cho tất cả các nút menu
            btnTrangChu.Style = (Style)FindResource("MenuButton");
            btnPhongTro.Style = (Style)FindResource("MenuButton");
            btnKhachThue.Style = (Style)FindResource("MenuButton");
            btnHopDong.Style = (Style)FindResource("MenuButton");
            btnDichVu.Style = (Style)FindResource("MenuButton");
            btnHoaDon.Style = (Style)FindResource("MenuButton");
            btnChiTietHoaDon.Style = (Style)FindResource("MenuButton");
            btnThanhToan.Style = (Style)FindResource("MenuButton");
            btnThongKe.Style = (Style)FindResource("MenuButton");
            btnTaiKhoan.Style = (Style)FindResource("MenuButton");

            // Áp dụng style active cho nút được chọn
            activeButton.Style = (Style)FindResource("ActiveMenuButton");
        }

        private void BtnDoiMatKhau_Click(object sender, RoutedEventArgs e)
        {
            if (PhienDangNhap.NguoiDung == null) return;
            new DoiMatKhau { Owner = this }.ShowDialog();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            PhienDangNhap.NguoiDung = null;

            // Hiển thị thông báo đăng xuất
            MessageBox.Show("Đăng xuất thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

            // Mở cửa sổ đăng nhập và đóng MainWindow
            DangNhap loginWindow = new DangNhap();
            loginWindow.Show();
            this.Close();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            // Thoát ứng dụng với xác nhận
            if (MessageBox.Show("Bạn có chắc muốn thoát ứng dụng?", "Xác nhận thoát",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }
    }
}
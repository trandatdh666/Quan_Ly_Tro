// Kiểm thử tích hợp: nạp PMQLNhaTro.exe, mở các UserControl thật, điền form, gọi đúng hàm xử lý nút bấm,
// tự đóng MessageBox (bấm Yes/OK và ghi lại nội dung), rồi kiểm tra dữ liệu trong database kiểm thử.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

static class Harness
{
    static readonly string Cs = System.Configuration.ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;
    static Assembly AppAsm;
    static readonly ConcurrentQueue<string> Msgs = new ConcurrentQueue<string>();
    static int Pass, Fail;
    static Window Host;

    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        AppAsm = Assembly.LoadFrom(args[0]);
        new Thread(Watcher) { IsBackground = true }.Start();
        new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            Seed();
            TestDangNhap();
            TestNhanVien();
            TestAdmin();
            TestTaiKhoan();
            TestDoiMatKhau();
            TestHopDong();
            TestChiTietHoaDon();
            TestThanhToan();
            TestHoaDon();
            TestXoaThanhToan();
            TestDichVu();
            TestThongKe();
        }
        catch (Exception ex) { Console.WriteLine("LỖI NGOÀI DỰ KIẾN: " + ex); Fail++; }
        Console.WriteLine($"\n===== KẾT QUẢ: {Pass} đạt, {Fail} không đạt =====");
        return Fail == 0 ? 0 : 1;
    }

    // ---------- Dữ liệu ----------
    static int P1, P2, P3, K1, K2, C9;

    static void Seed()
    {
        Exec(@"INSERT PhongTro(SoPhong,DienTich,GiaThue,TrangThai) VALUES (N'02',20,1500000,N'Trống'),(N'03',25,2000000,N'Trống');
               INSERT KhachThue(HoTen,CMND_CCCD) VALUES (N'Khách Thử Hai','111222333444');");
        P1 = Int("SELECT MaPhong FROM PhongTro WHERE SoPhong=N'01'");
        P2 = Int("SELECT MaPhong FROM PhongTro WHERE SoPhong=N'02'");
        P3 = Int("SELECT MaPhong FROM PhongTro WHERE SoPhong=N'03'");
        K1 = Int("SELECT MaKhachThue FROM KhachThue WHERE CMND_CCCD='123456789'");
        K2 = Int("SELECT MaKhachThue FROM KhachThue WHERE CMND_CCCD='111222333444'");
        // Phòng 04 + hợp đồng riêng cho phần Chi tiết hóa đơn / Thanh toán (độc lập với phần Hợp đồng)
        Exec("INSERT PhongTro(SoPhong,DienTich,GiaThue,TrangThai) VALUES (N'04',30,2500000,N'Đã thuê')");
        int p4 = Int("SELECT MaPhong FROM PhongTro WHERE SoPhong=N'04'");
        C9 = Int($"INSERT HopDong(MaPhong,MaKhachThue,NgayBatDau,TienCoc,TrangThai) VALUES ({p4},{K2},'2026-01-01',0,N'Đang hiệu lực'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
    }


    // ---------- Đăng nhập + mã hóa mật khẩu ----------
    static Type T(string n) => AppAsm.GetType("PMQLNhaTro." + n);
    static object PhienNguoiDung() => T("PhienDangNhap").GetProperty("NguoiDung").GetValue(null);
    static string VaiTro() { var u = PhienNguoiDung(); return u == null ? null : (string)u.GetType().GetProperty("VaiTro").GetValue(u); }

    // Trả về thông báo trên màn hình đăng nhập; nếu thành công thì MainWindow đang mở
    static string Login(string user, string pass)
    {
        var w = (Window)Activator.CreateInstance(T("DangNhap"));
        w.Left = -3000; w.Top = -3000; w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Show(); DoEvents();
        F<TextBox>(w, "txtTenDangNhap").Text = user;
        F<PasswordBox>(w, "txtMatKhau").Password = pass;
        Click(w, "BtnDangNhap_Click");
        string msg = F<TextBlock>(w, "txtThongBao").Text;
        if (w.IsVisible) w.Close();
        return msg;
    }

    static Window MainWin() => Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.GetType().Name == "MainWindow");
    static void CloseMain() { var m = MainWin(); if (m != null) m.Close(); DoEvents(); }

    static void TestDangNhap()
    {
        Console.WriteLine("\n--- ĐĂNG NHẬP & MÃ HÓA MẬT KHẨU ---");
        Check("Dữ liệu ban đầu: 4 mật khẩu dạng chữ thường", Int("SELECT COUNT(*) FROM TaiKhoan WHERE MatKhau = N'123456'") == 4);

        string msg = Login("admin", "sai-mat-khau");
        Check("Sai mật khẩu → không đăng nhập được", PhienNguoiDung() == null && MainWin() == null && msg.Contains("không chính xác"), new[] { msg });

        msg = Login("nhanvien01", "123456");
        Check("Mật khẩu cũ (chữ thường) vẫn đăng nhập được", VaiTro() == "Nhân viên" && MainWin() != null, new[] { msg });
        Check("Sau đăng nhập: tất cả mật khẩu đã được mã hóa BCrypt",
              Int("SELECT COUNT(*) FROM TaiKhoan WHERE MatKhau LIKE '$2%' AND LEN(MatKhau) = 60") == 4 &&
              Int("SELECT COUNT(*) FROM TaiKhoan WHERE MatKhau = N'123456'") == 0);
        Check("Mỗi tài khoản có bản mã hóa khác nhau (có salt)", Int("SELECT COUNT(DISTINCT MatKhau) FROM TaiKhoan") == 4);
        CloseMain();
        T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null);

        msg = Login("nhanvien01", "123456");
        Check("Đăng nhập lại bằng mật khẩu đã mã hóa → được", VaiTro() == "Nhân viên" && MainWin() != null, new[] { msg });
        CloseMain();
        T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null);

        msg = Login("nhanvien01", "1234567");
        Check("Sai mật khẩu với tài khoản đã mã hóa → không được", PhienNguoiDung() == null, new[] { msg });

        msg = Login("nhanvien01", "$2a$11$" + new string('a', 53));
        Check("Nhập chính chuỗi dạng mã hóa làm mật khẩu → không được", PhienNguoiDung() == null, new[] { msg });
    }

    // ---------- Phân quyền ----------
    static bool Hidden(object o, string name) => F<UIElement>(o, name).Visibility == Visibility.Collapsed;

    static void TestNhanVien()
    {
        Console.WriteLine("\n--- PHÂN QUYỀN: NHÂN VIÊN ---");
        Login("nhanvien01", "123456");
        var mw = MainWin();
        Check("Menu ẩn Dịch vụ, Thống kê, Tài khoản", Hidden(mw, "btnDichVu") && Hidden(mw, "btnThongKe") && Hidden(mw, "btnTaiKhoan") && !Hidden(mw, "btnHopDong"));
        Check("Hiện tên người dùng và vai trò", F<TextBlock>(mw, "txtUserInfo").Text.Contains("Nhân viên"), new[] { F<TextBlock>(mw, "txtUserInfo").Text });

        Drain();
        mw.GetType().GetMethod("MenuButton_Click", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mw, new object[] { F<Button>(mw, "btnThongKe"), new RoutedEventArgs() });
        var m = Drain();
        var content = ((ContentControl)F<object>(mw, "MainContentControl")).Content;
        Check("Mở trang Thống kê bằng code → bị chặn", content.GetType().Name != "ThongKe" && m.Any(x => x.Contains("không có quyền")), m);
        CloseMain();

        var hd = Make("HopDong");
        Check("Hợp đồng: ẩn nút Xóa, vẫn có Thêm/Sửa", Hidden(hd, "BtnXoa") && !Hidden(hd, "BtnThem") && !Hidden(hd, "BtnSua"));
        SelectRow(hd, "DgHopDong", "MaHopDong", C9);
        m = Click(hd, "BtnXoa_Click");
        Check("Gọi Xóa hợp đồng trực tiếp → bị chặn, hợp đồng còn nguyên",
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaHopDong={C9}") == 1 && m.Any(x => x.Contains("không có quyền")), m);

        var pt = Make("PhongTro");
        Check("Phòng trọ: ẩn Thêm/Sửa/Xóa", Hidden(pt, "btnThem") && Hidden(pt, "btnSua") && Hidden(pt, "btnXoa"));
        F<TextBox>(pt, "txtSoPhong").Text = "99"; F<TextBox>(pt, "txtDienTich").Text = "10"; F<TextBox>(pt, "txtGiaThue").Text = "1000";
        m = Click(pt, "btnThem_Click");
        Check("Gọi Thêm phòng trực tiếp → bị chặn", Int("SELECT COUNT(*) FROM PhongTro WHERE SoPhong=N'99'") == 0, m);

        var tkNV = Make("QuanLyTaiKhoan");
        Check("Mở màn hình Tài khoản bằng code → bị khóa, không tải dữ liệu",
              !((UIElement)tkNV).IsEnabled && F<DataGrid>(tkNV, "dgTaiKhoan").ItemsSource == null);

        foreach (var n in new[] { "KhachThue", "HoaDon", "ChiTietHoaDon", "ThanhToan" })
        {
            var c = Make(n);
            Check($"{n}: ẩn nút Xóa, vẫn có Thêm", Hidden(c, "btnXoa") && !Hidden(c, "btnThem"));
        }
    }

    static void TestAdmin()
    {
        Console.WriteLine("\n--- PHÂN QUYỀN: QUẢN LÝ ---");
        T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null);
        Login("quanly01", "123456");
        var mwQL = MainWin();
        Check("Quản lý: thấy Dịch vụ/Thống kê nhưng không thấy Tài khoản",
              VaiTro() == "Quản lý" && !Hidden(mwQL, "btnThongKe") && Hidden(mwQL, "btnTaiKhoan"));
        CloseMain();

        Console.WriteLine("\n--- PHÂN QUYỀN: ADMIN ---");
        T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null);
        Login("admin", "123456");
        var mw = MainWin();
        Check("Admin: đủ menu (kể cả Tài khoản)", VaiTro() == "Admin" && !Hidden(mw, "btnDichVu") && !Hidden(mw, "btnThongKe") && !Hidden(mw, "btnTaiKhoan"));
        CloseMain();
        Check("Admin: Phòng trọ đủ nút", !Hidden(Make("PhongTro"), "btnXoa") && !Hidden(Make("HopDong"), "BtnXoa"));
        // Các phần kiểm thử sau chạy với quyền Admin
    }


    // ---------- Màn hình Quản lý tài khoản ----------
    static void LoginAs(string u, string p) { T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null); Login(u, p); CloseMain(); }
    static string Hash(string u) => Str($"SELECT MatKhau FROM TaiKhoan WHERE TenDangNhap=N'{u}'");
    static int SoTK(string u) => Int($"SELECT COUNT(*) FROM TaiKhoan WHERE TenDangNhap=N'{u}'");

    static void FillTK(object tk, string ten, string hoTen, string vaiTro, string trangThai, string mk, string xacNhan, string email = "", string sdt = "")
    {
        F<TextBox>(tk, "txtTenDangNhap").Text = ten;
        F<TextBox>(tk, "txtHoTen").Text = hoTen;
        F<TextBox>(tk, "txtEmail").Text = email;
        F<TextBox>(tk, "txtSoDienThoai").Text = sdt;
        F<ComboBox>(tk, "cmbVaiTro").SelectedValue = vaiTro;
        F<ComboBox>(tk, "cmbTrangThai").SelectedValue = trangThai;
        F<PasswordBox>(tk, "pwdMatKhau").Password = mk;
        F<PasswordBox>(tk, "pwdXacNhan").Password = xacNhan;
    }

    static void TestTaiKhoan()
    {
        Console.WriteLine("\n--- QUẢN LÝ TÀI KHOẢN (Admin) ---");
        int adminId = Int("SELECT MaTaiKhoan FROM TaiKhoan WHERE TenDangNhap=N'admin'");
        var tk = Make("QuanLyTaiKhoan");
        var dv = (DataView)F<DataGrid>(tk, "dgTaiKhoan").ItemsSource;
        Check("Danh sách hiện 4 tài khoản và không chứa cột mật khẩu", dv.Count == 4 && !dv.Table.Columns.Contains("MatKhau"));

        FillTK(tk, "ketoan01", "Phạm Kế Toán", "Nhân viên", "Hoạt động", "123", "123");
        var m = Click(tk, "btnThem_Click");
        Check("Thêm: mật khẩu dưới 6 ký tự → bị chặn", SoTK("ketoan01") == 0 && m.Any(x => x.Contains("ít nhất 6")), m);

        FillTK(tk, "ketoan01", "Phạm Kế Toán", "Nhân viên", "Hoạt động", "matkhau123", "matkhau124");
        m = Click(tk, "btnThem_Click");
        Check("Thêm: nhập lại mật khẩu không khớp → bị chặn", SoTK("ketoan01") == 0 && m.Any(x => x.Contains("không khớp")), m);

        FillTK(tk, "NhanVien01", "Trùng Tên", "Nhân viên", "Hoạt động", "matkhau123", "matkhau123");
        m = Click(tk, "btnThem_Click");
        Check("Thêm: tên đăng nhập trùng (khác hoa/thường) → bị chặn", Int("SELECT COUNT(*) FROM TaiKhoan") == 4 && m.Any(x => x.Contains("đã tồn tại")), m);

        FillTK(tk, "ke toan", "Phạm Kế Toán", "Nhân viên", "Hoạt động", "matkhau123", "matkhau123");
        m = Click(tk, "btnThem_Click");
        Check("Thêm: tên đăng nhập có khoảng trắng → bị chặn", Int("SELECT COUNT(*) FROM TaiKhoan") == 4, m);

        FillTK(tk, "ketoan01", "Phạm Kế Toán", "Nhân viên", "Hoạt động", "matkhau123", "matkhau123", "ketoan@nhatro.com", "0912345678");
        m = Click(tk, "btnThem_Click");
        string h1 = Hash("ketoan01");
        Check("Thêm tài khoản hợp lệ → lưu mật khẩu dạng BCrypt", SoTK("ketoan01") == 1 && h1.StartsWith("$2") && h1.Length == 60 && !h1.Contains("matkhau123"), m);

        int kt = Int("SELECT MaTaiKhoan FROM TaiKhoan WHERE TenDangNhap=N'ketoan01'");
        LoginAs("ketoan01", "matkhau123");
        Check("Tài khoản mới đăng nhập được, đúng vai trò", VaiTro() == "Nhân viên", null);
        LoginAs("admin", "123456");

        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        Check("Chọn dòng → form hiện đúng, ô mật khẩu để trống",
              F<TextBox>(tk, "txtTenDangNhap").Text == "ketoan01" && (string)F<ComboBox>(tk, "cmbVaiTro").SelectedValue == "Nhân viên" &&
              F<PasswordBox>(tk, "pwdMatKhau").Password == "");
        F<TextBox>(tk, "txtHoTen").Text = "Phạm Văn Kế Toán";
        m = Click(tk, "btnSua_Click");
        Check("Sửa thông tin, để trống mật khẩu → mật khẩu giữ nguyên",
              Str($"SELECT HoTen FROM TaiKhoan WHERE MaTaiKhoan={kt}") == "Phạm Văn Kế Toán" && Hash("ketoan01") == h1, m);

        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        F<TextBox>(tk, "txtTenDangNhap").Text = "quanly01";
        m = Click(tk, "btnSua_Click");
        Check("Sửa: đổi tên đăng nhập trùng tài khoản khác → bị chặn", SoTK("ketoan01") == 1 && m.Any(x => x.Contains("tài khoản khác")), m);

        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        F<PasswordBox>(tk, "pwdMatKhau").Password = "moi654321";
        F<PasswordBox>(tk, "pwdXacNhan").Password = "moi654321";
        m = Click(tk, "btnSua_Click");
        Check("Đặt lại mật khẩu → bản mã hóa thay đổi", Hash("ketoan01") != h1 && Hash("ketoan01").StartsWith("$2"), m);
        LoginAs("ketoan01", "matkhau123");
        bool cuBiTuChoi = PhienNguoiDung() == null;
        LoginAs("ketoan01", "moi654321");
        Check("Sau đặt lại: mật khẩu cũ bị từ chối, mật khẩu mới đăng nhập được", cuBiTuChoi && VaiTro() == "Nhân viên");
        LoginAs("admin", "123456");

        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        m = Click(tk, "btnKhoa_Click");
        Check("Khóa tài khoản → trạng thái 'Khóa'", Str($"SELECT TrangThai FROM TaiKhoan WHERE MaTaiKhoan={kt}") == "Khóa", m);
        LoginAs("ketoan01", "moi654321");
        Check("Tài khoản bị khóa không đăng nhập được", PhienNguoiDung() == null);
        LoginAs("admin", "123456");
        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        m = Click(tk, "btnKhoa_Click");
        Check("Mở khóa → trạng thái 'Hoạt động'", Str($"SELECT TrangThai FROM TaiKhoan WHERE MaTaiKhoan={kt}") == "Hoạt động", m);

        // Tự bảo vệ tài khoản đang đăng nhập
        string adminTruoc = Str($"SELECT VaiTro + '|' + TrangThai FROM TaiKhoan WHERE MaTaiKhoan={adminId}");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", adminId);
        var m1 = Click(tk, "btnKhoa_Click");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", adminId);
        F<ComboBox>(tk, "cmbVaiTro").SelectedValue = "Quản lý";
        var m2 = Click(tk, "btnSua_Click");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", adminId);
        var m3 = Click(tk, "btnXoa_Click");
        Check("Không tự khóa / tự hạ quyền / tự xóa tài khoản đang đăng nhập",
              Str($"SELECT VaiTro + '|' + TrangThai FROM TaiKhoan WHERE MaTaiKhoan={adminId}") == adminTruoc &&
              m1.Any(x => x.Contains("Không thể khóa")) && m2.Any(x => x.Contains("vai trò")) && m3.Any(x => x.Contains("Không thể xóa")),
              m1.Concat(m2).Concat(m3));

        // Luôn còn ít nhất một Admin hoạt động
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        F<ComboBox>(tk, "cmbVaiTro").SelectedValue = "Admin";
        m = Click(tk, "btnSua_Click");
        Check("Nâng ketoan01 lên Admin → được", Str($"SELECT VaiTro FROM TaiKhoan WHERE MaTaiKhoan={kt}") == "Admin", m);
        Exec($"UPDATE TaiKhoan SET TrangThai=N'Khóa' WHERE MaTaiKhoan={adminId}"); // giả lập: admin bị khóa ở máy khác
        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        m = Click(tk, "btnKhoa_Click");
        Check("Khóa Admin hoạt động cuối cùng → bị chặn",
              Str($"SELECT TrangThai FROM TaiKhoan WHERE MaTaiKhoan={kt}") == "Hoạt động" && m.Any(x => x.Contains("ít nhất một tài khoản Admin")), m);
        Exec($"UPDATE TaiKhoan SET TrangThai=N'Hoạt động' WHERE MaTaiKhoan={adminId}");

        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", kt);
        m = Click(tk, "btnXoa_Click");
        // Chụp màn hình để xem bố cục (chỉ khi đặt biến môi trường SHOT = đường dẫn file PNG)
        var tkGoc = tk;
        if (Environment.GetEnvironmentVariable("SHOT") != null)
        {
        tk = Make("QuanLyTaiKhoan");
        SelectRow(tk, "dgTaiKhoan", "MaTaiKhoan", Int("SELECT MaTaiKhoan FROM TaiKhoan WHERE TenDangNhap=N'quanly01'"));
        Host.Width = 1150; Host.Height = 760; DoEvents();
        var el = (FrameworkElement)tk; el.UpdateLayout();
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(el);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using (var fs = System.IO.File.Create(Environment.GetEnvironmentVariable("SHOT"))) enc.Save(fs);
        }
        tk = tkGoc;
        Check("Xóa tài khoản khác (vẫn còn Admin khác) → xóa được", SoTK("ketoan01") == 0 && F<TextBlock>(tk, "lblTongSo").Text == "4", m);
    }


    // ---------- Đổi mật khẩu ----------
    // Mở hộp thoại (không modal để điều khiển được), điền và bấm "Đổi mật khẩu"
    static (bool daDoi, string loi, List<string> msgs) DoiMK(string hienTai, string moi, string nhapLai)
    {
        var w = (Window)Activator.CreateInstance(T("DoiMatKhau"));
        w.Left = -3000; w.Top = -3000; w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Show(); DoEvents();
        F<PasswordBox>(w, "pwdHienTai").Password = hienTai;
        F<PasswordBox>(w, "pwdMoi").Password = moi;
        F<PasswordBox>(w, "pwdXacNhan").Password = nhapLai;
        var m = Click(w, "BtnLuu_Click");
        var loi = F<TextBlock>(w, "txtLoi");
        bool daDoi = (bool)w.GetType().GetProperty("DaDoiMatKhau").GetValue(w);
        string textLoi = loi.Visibility == Visibility.Visible ? loi.Text : "";
        var shot = Environment.GetEnvironmentVariable("SHOT2");
        if (shot != null && textLoi.Contains("không khớp") && w.IsVisible)
        {
            var el = (FrameworkElement)w.Content; el.UpdateLayout();
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(el);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder(); enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using (var fs = System.IO.File.Create(shot)) enc.Save(fs);
        }
        if (w.IsVisible) w.Close();
        return (daDoi, textLoi, m);
    }

    static void TestDoiMatKhau()
    {
        Console.WriteLine("\n--- ĐỔI MẬT KHẨU ---");
        T("PhienDangNhap").GetProperty("NguoiDung").SetValue(null, null);
        Login("nhanvien02", "123456");
        var mw = MainWin();
        Check("Nút 'Đổi mật khẩu' có trên thanh tiêu đề (mọi vai trò)", !Hidden(mw, "btnDoiMatKhau"));

        // Bấm nút trên MainWindow: hộp thoại modal mở ra -> ghi lại rồi đóng
        string tieuDe = null; object owner = null;
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            var d = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.GetType().Name == "DoiMatKhau");
            if (d != null) { tieuDe = F<TextBlock>(d, "txtTieuDe").Text; owner = d.Owner; d.Close(); }
        }));
        Click(mw, "BtnDoiMatKhau_Click");
        Check("Bấm nút → mở hộp thoại đổi mật khẩu của đúng người dùng", tieuDe != null && tieuDe.Contains("nhanvien02") && owner == mw,
              new[] { "tiêu đề = " + tieuDe });
        CloseMain();

        string h0 = Hash("nhanvien02");
        var r = DoiMK("", "doimoi789", "doimoi789");
        Check("Bỏ trống mật khẩu hiện tại → báo lỗi", !r.daDoi && r.loi.Contains("mật khẩu hiện tại"), new[] { r.loi });
        r = DoiMK("sai-mat-khau", "doimoi789", "doimoi789");
        Check("Sai mật khẩu hiện tại → báo lỗi, không đổi", !r.daDoi && r.loi.Contains("không đúng") && Hash("nhanvien02") == h0, new[] { r.loi });
        r = DoiMK("123456", "abc", "abc");
        Check("Mật khẩu mới dưới 6 ký tự → báo lỗi", !r.daDoi && r.loi.Contains("ít nhất 6"), new[] { r.loi });
        r = DoiMK("123456", "doimoi789", "doimoi788");
        Check("Nhập lại không khớp → báo lỗi", !r.daDoi && r.loi.Contains("không khớp"), new[] { r.loi });
        r = DoiMK("123456", "123456", "123456");
        Check("Mật khẩu mới trùng mật khẩu cũ → báo lỗi", !r.daDoi && r.loi.Contains("phải khác"), new[] { r.loi });
        Check("Sau các lần lỗi: mật khẩu trong DB không đổi", Hash("nhanvien02") == h0);

        Exec("UPDATE TaiKhoan SET TrangThai=N'Khóa' WHERE TenDangNhap=N'nhanvien02'");
        r = DoiMK("123456", "doimoi789", "doimoi789");
        Check("Tài khoản vừa bị khóa → không cho đổi", !r.daDoi && r.loi.Contains("không còn hoạt động") && Hash("nhanvien02") == h0, new[] { r.loi });
        Exec("UPDATE TaiKhoan SET TrangThai=N'Hoạt động' WHERE TenDangNhap=N'nhanvien02'");

        r = DoiMK("123456", "doimoi789", "doimoi789");
        string h1 = Hash("nhanvien02");
        Check("Đổi hợp lệ → thành công, lưu bản mã hóa mới", r.daDoi && r.msgs.Any(x => x.Contains("thành công")) && h1 != h0 && h1.StartsWith("$2") && h1.Length == 60,
              r.msgs.Concat(new[] { r.loi }));

        LoginAs("nhanvien02", "123456");
        bool cuBiTuChoi = PhienNguoiDung() == null;
        LoginAs("nhanvien02", "doimoi789");
        Check("Sau khi đổi: mật khẩu cũ bị từ chối, mật khẩu mới đăng nhập được", cuBiTuChoi && VaiTro() == "Nhân viên");
        Check("Các tài khoản khác không bị ảnh hưởng", Int("SELECT COUNT(DISTINCT MatKhau) FROM TaiKhoan") == Int("SELECT COUNT(*) FROM TaiKhoan"));

        LoginAs("admin", "123456"); // các phần sau chạy với quyền Admin
    }


    // ---------- Hóa đơn: phòng theo hợp đồng, hợp đồng cũ, chặn xóa ----------
    static void TestHoaDon()
    {
        Console.WriteLine("\n--- HÓA ĐƠN ---");
        int p4 = Int($"SELECT MaPhong FROM HopDong WHERE MaHopDong={C9}");
        var hd = Make("HoaDon");
        var cmbHD = F<ComboBox>(hd, "cmbMaHopDong");
        var cmbP = F<ComboBox>(hd, "cmbMaPhong");
        Check("Ô Phòng không cho chọn tay", !cmbP.IsEnabled);

        cmbHD.SelectedItem = ((DataView)cmbHD.ItemsSource).Cast<DataRowView>().First(r => Convert.ToInt32(r["MaHopDong"]) == C9);
        Check("Chọn hợp đồng → phòng tự điền theo hợp đồng, tiền = giá thuê",
              AsInt(cmbP.SelectedValue) == p4 && F<TextBox>(hd, "txtTongTien").Text.Replace(",", "") == "2500000",
              new[] { $"phòng={cmbP.SelectedValue}, tiền={F<TextBox>(hd, "txtTongTien").Text}" });
        F<DatePicker>(hd, "dpNgayLap").SelectedDate = new DateTime(2026, 5, 1);
        F<ComboBox>(hd, "cmbTrangThaiThanhToan").SelectedIndex = 1;
        int truoc = Int("SELECT COUNT(*) FROM HoaDon");
        var m = Click(hd, "btnThem_Click");
        Check("Thêm hóa đơn → lưu đúng phòng của hợp đồng",
              Int("SELECT COUNT(*) FROM HoaDon") == truoc + 1 &&
              Int($"SELECT TOP 1 MaPhong FROM HoaDon WHERE MaHopDong={C9} ORDER BY MaHoaDon DESC") == p4, m);

        // Hóa đơn của hợp đồng đã hết hiệu lực vẫn sửa được
        int cx = Int($"INSERT HopDong(MaPhong,MaKhachThue,NgayBatDau,NgayKetThuc,TienCoc,TrangThai) VALUES ({P2},{K1},'2025-01-01','2025-12-31',0,N'Hết hiệu lực'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int hx = Int($"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) VALUES ({P2},{cx},'2025-06-01',1500000,N'Chưa thanh toán'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        hd = Make("HoaDon");
        SelectRow(hd, "dgHoaDon", "MaHoaDon", hx);
        Check("Chọn hóa đơn của hợp đồng đã hết hạn → ô hợp đồng được chọn đúng",
              AsInt(F<ComboBox>(hd, "cmbMaHopDong").SelectedValue) == cx && AsInt(F<ComboBox>(hd, "cmbMaPhong").SelectedValue) == P2);
        F<TextBox>(hd, "txtTongTien").Text = "1600000";
        m = Click(hd, "btnSua_Click");
        Check("Sửa hóa đơn đó → lưu được, phòng vẫn đúng",
              Dec($"SELECT TongTien FROM HoaDon WHERE MaHoaDon={hx}") == 1600000m && Int($"SELECT MaPhong FROM HoaDon WHERE MaHoaDon={hx}") == P2, m);

        int hCoTT = Int("SELECT TOP 1 MaHoaDon FROM ThanhToan ORDER BY MaHoaDon");
        hd = Make("HoaDon");
        SelectRow(hd, "dgHoaDon", "MaHoaDon", hCoTT);
        m = Click(hd, "btnXoa_Click");
        Check("Xóa hóa đơn đã có thanh toán → bị chặn với thông báo rõ ràng",
              Int($"SELECT COUNT(*) FROM HoaDon WHERE MaHoaDon={hCoTT}") == 1 && m.Any(x => x.Contains("đã có thanh toán")), m);
    }

    // ---------- Xóa một trong nhiều khoản thanh toán ----------
    static void TestXoaThanhToan()
    {
        Console.WriteLine("\n--- XÓA THANH TOÁN ---");
        int p4 = Int($"SELECT MaPhong FROM HopDong WHERE MaHopDong={C9}");
        int h = Int($"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) VALUES ({p4},{C9},'2026-06-01',300000,N'Đã thanh toán'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int t1 = Int($"INSERT ThanhToan(MaHoaDon,NgayThanhToan,SoTienThanhToan,PhuongThucThanhToan) VALUES ({h},'2026-06-02',100000,N'Tiền mặt'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int t2 = Int($"INSERT ThanhToan(MaHoaDon,NgayThanhToan,SoTienThanhToan,PhuongThucThanhToan) VALUES ({h},'2026-06-03',200000,N'Chuyển khoản'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        var t = Make("ThanhToan");
        SelectRow(t, "dgThanhToan", "MaThanhToan", t1);
        var m = Click(t, "btnXoa_Click");
        Check("Xóa 1 trong 2 khoản thanh toán → hóa đơn vẫn 'Đã thanh toán'",
              Int($"SELECT COUNT(*) FROM ThanhToan WHERE MaHoaDon={h}") == 1 && InvStatus(h) == "Đã thanh toán", m);
        SelectRow(t, "dgThanhToan", "MaThanhToan", t2);
        m = Click(t, "btnXoa_Click");
        Check("Xóa khoản cuối cùng → hóa đơn về 'Chưa thanh toán'", InvStatus(h) == "Chưa thanh toán", m);
    }

    // ---------- Dịch vụ: đơn giá theo định dạng số của máy ----------
    static void TestDichVu()
    {
        Console.WriteLine("\n--- DỊCH VỤ ---");
        var cu = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("vi-VN");
            var dv = Make("DichVu");
            SelectRow(dv, "DgDichVu", "MaDichVu", 1);
            string hienThi = F<TextBox>(dv, "TxtDonGia").Text;
            var m = Click(dv, "BtnSua_Click");
            Check($"Máy dùng định dạng tiếng Việt: sửa dịch vụ (ô đơn giá '{hienThi}') → đơn giá giữ nguyên 3.500",
                  Dec("SELECT DonGia FROM DichVu WHERE MaDichVu=1") == 3500m, m);

            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("en-US");
            dv = Make("DichVu");
            SelectRow(dv, "DgDichVu", "MaDichVu", 1);
            F<TextBox>(dv, "TxtDonGia").Text = "3,800.5";
            m = Click(dv, "BtnSua_Click");
            Check("Máy dùng định dạng en-US: nhập '3,800.5' → lưu 3800.5", Dec("SELECT DonGia FROM DichVu WHERE MaDichVu=1") == 3800.5m, m);
        }
        finally { Thread.CurrentThread.CurrentCulture = cu; }
    }

    // ---------- Thống kê theo hóa đơn ----------
    static void TestThongKe()
    {
        Console.WriteLine("\n--- THỐNG KÊ ---");
        var tk = Make("ThongKe");
        var dv = (DataView)F<DataGrid>(tk, "dgThongKe").ItemsSource;
        Check("Liệt kê tất cả hóa đơn (kể cả chưa thanh toán)", dv.Count == Int("SELECT COUNT(*) FROM HoaDon"),
              new[] { $"lưới={dv.Count}, DB={Int("SELECT COUNT(*) FROM HoaDon")}" });
        int hCT = Int("SELECT MIN(MaHoaDon) FROM ChiTietHoaDon");
        decimal phaiThu = Convert.ToDecimal(dv.Cast<DataRowView>().First(r => Convert.ToInt32(r["MaHoaDon"]) == hCT)["TongTien"]);
        Check("Phải thu = tiền hóa đơn + chi tiết dịch vụ",
              phaiThu == Dec($"SELECT TongTien FROM HoaDon WHERE MaHoaDon={hCT}") + Dec($"SELECT SUM(ThanhTien) FROM ChiTietHoaDon WHERE MaHoaDon={hCT}"));

        F<ComboBox>(tk, "cmbTrangThai").SelectedIndex = 2; // Chưa thanh toán
        var m = Click(tk, "BtnLoc_Click");
        dv = (DataView)F<DataGrid>(tk, "dgThongKe").ItemsSource;
        int chuaTT = Int("SELECT COUNT(*) FROM HoaDon WHERE TrangThaiThanhToan=N'Chưa thanh toán'");
        Check("Lọc 'Chưa thanh toán' → ra đúng các hóa đơn chưa thanh toán", chuaTT > 0 && dv.Count == chuaTT, m);
        string st = F<TextBlock>(tk, "lblStatus").Text;
        Check("Thanh trạng thái hiện Phải thu / Đã thu / Còn nợ, không bật hộp thoại", st.Contains("Phải thu") && st.Contains("Còn nợ") && m.Count == 0,
              new[] { st }.Concat(m));
    }

    // ---------- Lỗi 1 & 2: Hợp đồng ----------
    static void TestHopDong()
    {
        Console.WriteLine("\n--- HỢP ĐỒNG ---");
        var hd = Make("HopDong");

        FillHopDong(hd, P1, K1);
        Click(hd, "BtnThem_Click");
        Check("Tạo hợp đồng cho phòng 01 → phòng 'Đã thuê'",
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaPhong={P1} AND TrangThai=N'Đang hiệu lực'") == 1 && RoomStatus(P1) == "Đã thuê");

        FillHopDong(hd, P1, K2);
        var m = Click(hd, "BtnThem_Click");
        Check("Tạo hợp đồng thứ hai cho phòng 01 đang thuê → bị chặn",
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaPhong={P1}") == 1 && m.Any(x => x.Contains("đang có hợp đồng hiệu lực")), m);

        int c1 = Int($"SELECT MaHopDong FROM HopDong WHERE MaPhong={P1}");
        SelectRow(hd, "DgHopDong", "MaHopDong", c1);
        Check("Chọn hợp đồng → form hiện đúng phòng", AsInt(F<ComboBox>(hd, "CboPhong").SelectedValue) == P1);
        F<ComboBox>(hd, "CboPhong").SelectedValue = P2;
        m = Click(hd, "BtnSua_Click");
        Check("Sửa hợp đồng: đổi phòng 01 → 02 ⇒ phòng 01 'Trống', phòng 02 'Đã thuê'",
              RoomStatus(P1) == "Trống" && RoomStatus(P2) == "Đã thuê" && Int($"SELECT MaPhong FROM HopDong WHERE MaHopDong={c1}") == P2, m);

        SelectRow(hd, "DgHopDong", "MaHopDong", c1);
        F<ComboBox>(hd, "CboTrangThai").SelectedIndex = 1; // Hết hiệu lực
        m = Click(hd, "BtnSua_Click");
        Check("Sửa hợp đồng sang 'Hết hiệu lực' ⇒ phòng 02 về 'Trống'",
              RoomStatus(P2) == "Trống" && Str($"SELECT TrangThai FROM HopDong WHERE MaHopDong={c1}") == "Hết hiệu lực", m);

        FillHopDong(hd, P3, K2);
        Click(hd, "BtnThem_Click");
        int c2 = Int($"SELECT MaHopDong FROM HopDong WHERE MaPhong={P3}");
        Check("Tạo hợp đồng cho phòng 03", RoomStatus(P3) == "Đã thuê");

        SelectRow(hd, "DgHopDong", "MaHopDong", c1);
        F<ComboBox>(hd, "CboPhong").SelectedValue = P3;
        F<ComboBox>(hd, "CboTrangThai").SelectedIndex = 0; // Đang hiệu lực
        m = Click(hd, "BtnSua_Click");
        Check("Sửa hợp đồng cũ thành hiệu lực trên phòng 03 đang có hợp đồng → bị chặn",
              Int($"SELECT MaPhong FROM HopDong WHERE MaHopDong={c1}") == P2 &&
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaPhong={P3} AND TrangThai=N'Đang hiệu lực'") == 1, m);

        // Hợp đồng 2 có hóa đơn đã thanh toán
        int h1 = Int($@"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) VALUES ({P3},{c2},'2026-02-01',2000000,N'Đã thanh toán');
                        SELECT CAST(SCOPE_IDENTITY() AS INT)");
        Exec($"INSERT ThanhToan(MaHoaDon,NgayThanhToan,SoTienThanhToan,PhuongThucThanhToan) VALUES ({h1},'2026-02-02',2000000,N'Tiền mặt')");

        SelectRow(hd, "DgHopDong", "MaHopDong", c2);
        m = Click(hd, "BtnXoa_Click");
        Check("Xóa hợp đồng đã có hóa đơn/thanh toán → bị chặn, dữ liệu thanh toán còn nguyên",
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaHopDong={c2}") == 1 &&
              Int($"SELECT COUNT(*) FROM HoaDon WHERE MaHopDong={c2}") == 1 &&
              Int($"SELECT COUNT(*) FROM ThanhToan WHERE MaHoaDon={h1}") == 1 &&
              RoomStatus(P3) == "Đã thuê", m);

        SelectRow(hd, "DgHopDong", "MaHopDong", c1);
        m = Click(hd, "BtnXoa_Click");
        Check("Xóa hợp đồng chưa có hóa đơn → xóa được",
              Int($"SELECT COUNT(*) FROM HopDong WHERE MaHopDong={c1}") == 0 && RoomStatus(P2) == "Trống", m);
    }

    static void FillHopDong(object hd, int phong, int khach)
    {
        F<ComboBox>(hd, "CboPhong").SelectedValue = phong;
        F<ComboBox>(hd, "CboKhachThue").SelectedValue = khach;
        F<DatePicker>(hd, "DpNgayBatDau").SelectedDate = new DateTime(2026, 1, 1);
        F<DatePicker>(hd, "DpNgayKetThuc").SelectedDate = null;
        F<TextBox>(hd, "TxtTienCoc").Text = "1000000";
        F<ComboBox>(hd, "CboTrangThai").SelectedIndex = 0;
    }

    // ---------- Lỗi 3a: Chi tiết hóa đơn ----------
    static void TestChiTietHoaDon()
    {
        Console.WriteLine("\n--- CHI TIẾT HÓA ĐƠN ---");
        int h1 = Int($"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) SELECT MaPhong,MaHopDong,'2026-02-01',1000000,N'Chưa thanh toán' FROM HopDong WHERE MaHopDong={C9}; SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int ct = Int($"INSERT ChiTietHoaDon(MaHoaDon,MaDichVu,SoLuong,ThanhTien) VALUES ({h1},1,10,35000); SELECT CAST(SCOPE_IDENTITY() AS INT)");

        var c = Make("ChiTietHoaDon");
        SelectRow(c, "dgChiTietHoaDon", "MaChiTiet", ct);
        var cmbHD = F<ComboBox>(c, "cmbMaHoaDon");
        var cmbDV = F<ComboBox>(c, "cmbMaDichVu");
        Check("Chọn dòng → ô Mã hóa đơn được chọn đúng", cmbHD.SelectedValue != null && AsInt(cmbHD.SelectedValue) == h1);
        Check("Chọn dòng → ô Dịch vụ được chọn đúng (Điện)", cmbDV.SelectedValue != null && AsInt(cmbDV.SelectedValue) == 1);

        cmbDV.SelectedValue = 2; // Nước: 20.000 / m3
        decimal.TryParse(F<TextBox>(c, "txtThanhTien").Text, out decimal tt);
        Check("Đổi dịch vụ sang Nước → Thành tiền tự tính lại = 200.000", tt == 200000m, new[] { "txtThanhTien = " + F<TextBox>(c, "txtThanhTien").Text });

        var m = Click(c, "btnSua_Click");
        Check("Bấm Sửa → lưu MaDichVu=2, ThanhTien=200.000",
              Int($"SELECT MaDichVu FROM ChiTietHoaDon WHERE MaChiTiet={ct}") == 2 &&
              Dec($"SELECT ThanhTien FROM ChiTietHoaDon WHERE MaChiTiet={ct}") == 200000m, m);
    }

    // ---------- Lỗi 3b: Thanh toán ----------
    static void TestThanhToan()
    {
        Console.WriteLine("\n--- THANH TOÁN ---");
        int c2 = C9; int p4 = Int($"SELECT MaPhong FROM HopDong WHERE MaHopDong={C9}");
        int h2 = Int($"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) VALUES ({p4},{c2},'2026-03-01',500000,N'Đã thanh toán'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int h3 = Int($"INSERT HoaDon(MaPhong,MaHopDong,NgayLap,TongTien,TrangThaiThanhToan) VALUES ({p4},{c2},'2026-04-01',700000,N'Chưa thanh toán'); SELECT CAST(SCOPE_IDENTITY() AS INT)");
        int t2 = Int($"INSERT ThanhToan(MaHoaDon,NgayThanhToan,SoTienThanhToan,PhuongThucThanhToan) VALUES ({h2},'2026-03-02',500000,N'Tiền mặt'); SELECT CAST(SCOPE_IDENTITY() AS INT)");

        var t = Make("ThanhToan");
        var cmb = F<ComboBox>(t, "cmbMaHoaDon");

        SelectRow(t, "dgThanhToan", "MaThanhToan", t2);
        Check("Chọn thanh toán của hóa đơn đã thanh toán → ô Mã hóa đơn được chọn đúng",
              cmb.SelectedValue != null && AsInt(cmb.SelectedValue) == h2);
        F<TextBox>(t, "txtGhiChu").Text = "sửa thử";
        var m = Click(t, "btnSua_Click");
        Check("Sửa ghi chú của thanh toán → lưu được, hóa đơn vẫn 'Đã thanh toán'",
              Str($"SELECT GhiChu FROM ThanhToan WHERE MaThanhToan={t2}") == "sửa thử" && InvStatus(h2) == "Đã thanh toán", m);

        SelectRow(t, "dgThanhToan", "MaThanhToan", t2);
        // Giống người dùng chọn một mục trong danh sách thả xuống
        cmb.SelectedItem = ((DataView)cmb.ItemsSource).Cast<DataRowView>().First(r => Convert.ToInt32(r["MaHoaDon"]) == h3);
        Check("Đổi sang hóa đơn khác → số tiền tự cập nhật 700.000", F<TextBox>(t, "txtSoTienThanhToan").Text.Replace(",", "") == "700000");
        m = Click(t, "btnSua_Click");
        Check("Chuyển thanh toán sang hóa đơn khác → hóa đơn mới 'Đã thanh toán', hóa đơn cũ về 'Chưa thanh toán'",
              Int($"SELECT MaHoaDon FROM ThanhToan WHERE MaThanhToan={t2}") == h3 &&
              InvStatus(h3) == "Đã thanh toán" && InvStatus(h2) == "Chưa thanh toán", m);

        // Sự kiện SelectionChanged chỉ được gắn một lần dù ComboBox đã nạp lại nhiều lần
        var ev = typeof(System.Windows.Controls.Primitives.Selector).GetField("SelectionChangedEvent", BindingFlags.Static | BindingFlags.Public).GetValue(null) as RoutedEvent;
        var store = typeof(UIElement).GetProperty("EventHandlersStore", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(cmb);
        var handlers = (RoutedEventHandlerInfo[])store.GetType().GetMethod("GetRoutedEventHandlers").Invoke(store, new object[] { ev });
        Check("Sự kiện chọn hóa đơn chỉ gắn 1 lần (sau nhiều lần nạp lại)", handlers.Length == 1, new[] { "số handler = " + handlers.Length });
    }

    // ---------- Tiện ích ----------
    static object Make(string type)
    {
        var uc = (UserControl)Activator.CreateInstance(AppAsm.GetType("PMQLNhaTro." + type));
        if (Host == null)
        {
            Host = new Window { Left = -3000, Top = -3000, Width = 1200, Height = 800, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual };
            Host.Show();
        }
        Host.Content = uc;
        DoEvents();
        Drain();
        return uc;
    }

    static T F<T>(object o, string name) =>
        (T)o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);

    static List<string> Click(object o, string handler)
    {
        Drain();
        o.GetType().GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Invoke(o, new object[] { null, new RoutedEventArgs() });
        DoEvents();
        return Drain();
    }

    static void SelectRow(object o, string grid, string col, int id)
    {
        var dg = F<DataGrid>(o, grid);
        dg.SelectedItem = null;
        var row = ((DataView)dg.ItemsSource).Cast<DataRowView>().First(r => Convert.ToInt32(r[col]) == id);
        dg.SelectedItem = row;
        DoEvents();
    }

    static List<string> Drain() { var l = new List<string>(); while (Msgs.TryDequeue(out var s)) l.Add(s); return l; }

    static void DoEvents()
    {
        var f = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => f.Continue = false));
        Dispatcher.PushFrame(f);
    }

    static void Check(string name, bool ok, IEnumerable<string> msgs = null)
    {
        if (ok) Pass++; else Fail++;
        Console.WriteLine((ok ? "  [ĐẠT]  " : "  [LỖI]  ") + name);
        if (!ok && msgs != null) foreach (var s in msgs) Console.WriteLine("           hộp thoại: " + s.Replace("\n", " | "));
    }

    static int AsInt(object o) { try { return Convert.ToInt32(o); } catch { return -1; } }
    static string RoomStatus(int p) => Str($"SELECT TrangThai FROM PhongTro WHERE MaPhong={p}");
    static string InvStatus(int h) => Str($"SELECT TrangThaiThanhToan FROM HoaDon WHERE MaHoaDon={h}");

    static object Scalar(string sql) { using (var c = new SqlConnection(Cs)) { c.Open(); return new SqlCommand(sql, c).ExecuteScalar(); } }
    static void Exec(string sql) { using (var c = new SqlConnection(Cs)) { c.Open(); new SqlCommand(sql, c).ExecuteNonQuery(); } }
    static int Int(string sql) => Convert.ToInt32(Scalar(sql));
    static decimal Dec(string sql) => Convert.ToDecimal(Scalar(sql));
    static string Str(string sql) => Convert.ToString(Scalar(sql));

    // ---------- Tự đóng MessageBox ----------
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern uint GetDlgItemText(IntPtr h, int id, StringBuilder sb, int n);
    [DllImport("user32")] static extern IntPtr GetDlgItem(IntPtr h, int id);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    static void Watcher()
    {
        uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        var handled = new HashSet<IntPtr>();
        while (true)
        {
            handled.RemoveWhere(h => !IsWindow(h));
            EnumWindows((h, l) =>
            {
                GetWindowThreadProcessId(h, out uint pid);
                if (pid != me || !IsWindowVisible(h) || handled.Contains(h)) return true;
                var cls = new StringBuilder(64); GetClassName(h, cls, 64);
                if (cls.ToString() != "#32770") return true;
                var text = new StringBuilder(4096); GetDlgItemText(h, 0xFFFF, text, 4096);
                var title = new StringBuilder(256); GetWindowText(h, title, 256);
                Msgs.Enqueue($"[{title}] {text}");
                int id = GetDlgItem(h, 6) != IntPtr.Zero ? 6 : 1; // Yes nếu có, ngược lại OK
                PostMessage(h, 0x0111, (IntPtr)id, IntPtr.Zero);
                handled.Add(h);
                return true;
            }, IntPtr.Zero);
            Thread.Sleep(30);
        }
    }
}

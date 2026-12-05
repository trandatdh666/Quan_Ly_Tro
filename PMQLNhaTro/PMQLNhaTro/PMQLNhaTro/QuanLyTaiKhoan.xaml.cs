using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    // Quản lý tài khoản đăng nhập — chỉ Admin được dùng.
    public partial class QuanLyTaiKhoan : UserControl
    {
        private const string HoatDong = "Hoạt động";
        private const string Khoa = "Khóa";

        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;
        private int selectedMaTaiKhoan = -1;

        public QuanLyTaiKhoan()
        {
            InitializeComponent();
            if (!PhanQuyen.Co(Quyen.QuanLyTaiKhoan))
            {
                // Không có quyền: không tải dữ liệu, khóa toàn bộ màn hình
                IsEnabled = false;
                lblStatus.Text = "Bạn không có quyền quản lý tài khoản";
                return;
            }
            ClearForm();
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Không lấy cột MatKhau
                    string query = @"SELECT MaTaiKhoan, TenDangNhap, HoTen, Email, SoDienThoai, VaiTro, TrangThai, NgayTao, NgayCapNhat
                                     FROM TaiKhoan ORDER BY MaTaiKhoan";
                    DataTable dt = new DataTable();
                    new SqlDataAdapter(query, conn).Fill(dt);
                    dgTaiKhoan.ItemsSource = dt.DefaultView;
                    lblTongSo.Text = dt.Rows.Count.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi tải dữ liệu";
            }
        }

        private void btnThem_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyTaiKhoan)) return;
            if (!ValidateInput(laThemMoi: true)) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    if (TenDangNhapDaTonTai(conn, null, txtTenDangNhap.Text.Trim(), null))
                    {
                        CanhBao("Tên đăng nhập này đã tồn tại!", txtTenDangNhap);
                        return;
                    }

                    string query = @"INSERT INTO TaiKhoan (TenDangNhap, MatKhau, HoTen, Email, SoDienThoai, VaiTro, TrangThai, NgayTao, NgayCapNhat)
                                     VALUES (@TenDangNhap, @MatKhau, @HoTen, @Email, @SoDienThoai, @VaiTro, @TrangThai, GETDATE(), GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        ThemThamSoThongTin(cmd);
                        cmd.Parameters.AddWithValue("@MatKhau", MatKhau.MaHoa(pwdMatKhau.Password));
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Thêm tài khoản thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
                ClearForm();
                lblStatus.Text = "Thêm tài khoản thành công";
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                CanhBao("Tên đăng nhập này đã tồn tại!", txtTenDangNhap);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi thêm tài khoản";
            }
        }

        private void btnSua_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyTaiKhoan)) return;
            if (selectedMaTaiKhoan == -1)
            {
                CanhBao("Vui lòng chọn tài khoản cần cập nhật!", null);
                return;
            }
            if (!ValidateInput(laThemMoi: false)) return;

            int ma = selectedMaTaiKhoan;
            bool doiMatKhau = pwdMatKhau.Password.Length > 0;
            string vaiTroMoi = cmbVaiTro.SelectedValue.ToString();
            string trangThaiMoi = cmbTrangThai.SelectedValue.ToString();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        if (TenDangNhapDaTonTai(conn, tx, txtTenDangNhap.Text.Trim(), ma))
                        {
                            tx.Rollback();
                            CanhBao("Tên đăng nhập này đã được tài khoản khác sử dụng!", txtTenDangNhap);
                            return;
                        }

                        string loi = KiemTraThayDoiQuyen(conn, tx, ma, vaiTroMoi, trangThaiMoi);
                        if (loi != null)
                        {
                            tx.Rollback();
                            CanhBao(loi, null);
                            return;
                        }

                        string query = @"UPDATE TaiKhoan SET TenDangNhap = @TenDangNhap, HoTen = @HoTen, Email = @Email,
                                             SoDienThoai = @SoDienThoai, VaiTro = @VaiTro, TrangThai = @TrangThai, NgayCapNhat = GETDATE()"
                                       + (doiMatKhau ? ", MatKhau = @MatKhau" : "")
                                       + " WHERE MaTaiKhoan = @MaTaiKhoan";
                        using (SqlCommand cmd = new SqlCommand(query, conn, tx))
                        {
                            ThemThamSoThongTin(cmd);
                            cmd.Parameters.AddWithValue("@MaTaiKhoan", ma);
                            if (doiMatKhau)
                            {
                                cmd.Parameters.AddWithValue("@MatKhau", MatKhau.MaHoa(pwdMatKhau.Password));
                            }
                            if (cmd.ExecuteNonQuery() == 0)
                            {
                                throw new Exception("Không tìm thấy tài khoản để cập nhật.");
                            }
                        }
                        tx.Commit();
                    }
                }

                // Sửa chính tài khoản đang đăng nhập: cập nhật thông tin phiên
                var toi = PhienDangNhap.NguoiDung;
                if (toi != null && toi.MaTaiKhoan == ma)
                {
                    toi.TenDangNhap = txtTenDangNhap.Text.Trim();
                    toi.HoTen = txtHoTen.Text.Trim();
                    toi.Email = txtEmail.Text.Trim();
                }

                MessageBox.Show(doiMatKhau ? "Cập nhật tài khoản và đặt lại mật khẩu thành công!" : "Cập nhật tài khoản thành công!",
                                "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
                ClearForm();
                lblStatus.Text = "Cập nhật tài khoản thành công";
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                CanhBao("Tên đăng nhập này đã được tài khoản khác sử dụng!", txtTenDangNhap);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi cập nhật tài khoản";
            }
        }

        private void btnKhoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyTaiKhoan)) return;
            if (!(dgTaiKhoan.SelectedItem is DataRowView row))
            {
                CanhBao("Vui lòng chọn tài khoản cần khóa hoặc mở khóa!", null);
                return;
            }

            int ma = Convert.ToInt32(row["MaTaiKhoan"]);
            string ten = row["TenDangNhap"].ToString();
            bool dangHoatDong = row["TrangThai"].ToString() == HoatDong;
            string trangThaiMoi = dangHoatDong ? Khoa : HoatDong;

            if (MessageBox.Show(dangHoatDong ? $"Khóa tài khoản '{ten}'? Người dùng này sẽ không đăng nhập được nữa."
                                             : $"Mở khóa tài khoản '{ten}'?",
                                "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        string loi = KiemTraThayDoiQuyen(conn, tx, ma, row["VaiTro"].ToString(), trangThaiMoi);
                        if (loi != null)
                        {
                            tx.Rollback();
                            CanhBao(loi, null);
                            return;
                        }
                        using (SqlCommand cmd = new SqlCommand(
                            "UPDATE TaiKhoan SET TrangThai = @TrangThai, NgayCapNhat = GETDATE() WHERE MaTaiKhoan = @Ma", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@TrangThai", trangThaiMoi);
                            cmd.Parameters.AddWithValue("@Ma", ma);
                            cmd.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                }
                LoadData();
                ClearForm();
                lblStatus.Text = dangHoatDong ? $"Đã khóa tài khoản {ten}" : $"Đã mở khóa tài khoản {ten}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi khóa/mở khóa tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyTaiKhoan)) return;
            if (!(dgTaiKhoan.SelectedItem is DataRowView row))
            {
                CanhBao("Vui lòng chọn tài khoản cần xóa!", null);
                return;
            }

            int ma = Convert.ToInt32(row["MaTaiKhoan"]);
            string ten = row["TenDangNhap"].ToString();
            if (MessageBox.Show($"Xóa vĩnh viễn tài khoản '{ten}'?\n\nNếu chỉ muốn tạm ngưng, hãy dùng nút Khóa.",
                                "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        string loi = KiemTraThayDoiQuyen(conn, tx, ma, null, null);
                        if (loi != null)
                        {
                            tx.Rollback();
                            CanhBao(loi, null);
                            return;
                        }
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM TaiKhoan WHERE MaTaiKhoan = @Ma", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@Ma", ma);
                            cmd.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                }
                MessageBox.Show("Xóa tài khoản thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
                ClearForm();
                lblStatus.Text = $"Đã xóa tài khoản {ten}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xóa tài khoản: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            LoadData();
            lblStatus.Text = "Đã làm mới dữ liệu";
        }

        private void dgTaiKhoan_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(dgTaiKhoan.SelectedItem is DataRowView row)) return;

            selectedMaTaiKhoan = Convert.ToInt32(row["MaTaiKhoan"]);
            txtTenDangNhap.Text = row["TenDangNhap"].ToString();
            txtHoTen.Text = row["HoTen"].ToString();
            txtEmail.Text = row["Email"]?.ToString() ?? "";
            txtSoDienThoai.Text = row["SoDienThoai"]?.ToString() ?? "";
            cmbVaiTro.SelectedValue = row["VaiTro"].ToString();
            cmbTrangThai.SelectedValue = row["TrangThai"].ToString();
            pwdMatKhau.Clear();
            pwdXacNhan.Clear();
            lblMatKhau.Text = "Mật khẩu mới:";
            lblGoiY.Text = "Để trống mật khẩu nếu không muốn đổi. Nhập mật khẩu mới để đặt lại.";
            lblStatus.Text = $"Đã chọn tài khoản: {row["TenDangNhap"]}";
        }

        // ---------- Kiểm tra ----------

        // Quy tắc an toàn khi đổi vai trò / trạng thái / xóa (vaiTroMoi == null và trangThaiMoi == null nghĩa là xóa):
        //  - không tự khóa, tự xóa hoặc tự đổi vai trò của tài khoản đang đăng nhập;
        //  - luôn còn ít nhất một tài khoản Admin đang hoạt động.
        // Trả về thông báo lỗi, hoặc null nếu được phép.
        private static string KiemTraThayDoiQuyen(SqlConnection conn, SqlTransaction tx, int ma, string vaiTroMoi, string trangThaiMoi)
        {
            bool laXoa = vaiTroMoi == null && trangThaiMoi == null;
            var toi = PhienDangNhap.NguoiDung;

            if (toi != null && toi.MaTaiKhoan == ma)
            {
                if (laXoa) return "Không thể xóa tài khoản đang đăng nhập!";
                if (trangThaiMoi != HoatDong) return "Không thể khóa tài khoản đang đăng nhập!";
                if (vaiTroMoi != toi.VaiTro) return "Không thể tự thay đổi vai trò của tài khoản đang đăng nhập!";
            }

            string vaiTroCu, trangThaiCu;
            using (SqlCommand cmd = new SqlCommand("SELECT VaiTro, TrangThai FROM TaiKhoan WITH (UPDLOCK) WHERE MaTaiKhoan = @Ma", conn, tx))
            {
                cmd.Parameters.AddWithValue("@Ma", ma);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return "Không tìm thấy tài khoản (có thể đã bị xóa).";
                    vaiTroCu = r.GetString(0);
                    trangThaiCu = r.GetString(1);
                }
            }

            bool laAdminHoatDong = vaiTroCu == PhanQuyen.Admin && trangThaiCu == HoatDong;
            bool vanLaAdminHoatDong = !laXoa && vaiTroMoi == PhanQuyen.Admin && trangThaiMoi == HoatDong;
            if (laAdminHoatDong && !vanLaAdminHoatDong)
            {
                using (SqlCommand cmd = new SqlCommand(@"SELECT COUNT(*) FROM TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                                                         WHERE VaiTro = N'Admin' AND TrangThai = N'Hoạt động' AND MaTaiKhoan <> @Ma", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@Ma", ma);
                    if ((int)cmd.ExecuteScalar() == 0)
                    {
                        return "Phải còn ít nhất một tài khoản Admin đang hoạt động!";
                    }
                }
            }
            return null;
        }

        private static bool TenDangNhapDaTonTai(SqlConnection conn, SqlTransaction tx, string ten, int? boQuaMa)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT COUNT(*) FROM TaiKhoan WHERE TenDangNhap = @Ten AND (@BoQua IS NULL OR MaTaiKhoan <> @BoQua)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@Ten", ten);
                cmd.Parameters.AddWithValue("@BoQua", (object)boQuaMa ?? DBNull.Value);
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        private bool ValidateInput(bool laThemMoi)
        {
            string ten = txtTenDangNhap.Text.Trim();
            if (!Regex.IsMatch(ten, @"^[A-Za-z0-9_.]{3,50}$"))
                return CanhBao("Tên đăng nhập phải từ 3–50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới!", txtTenDangNhap);

            if (txtHoTen.Text.Trim().Length < 2)
                return CanhBao("Họ tên phải có ít nhất 2 ký tự!", txtHoTen);

            string email = txtEmail.Text.Trim();
            if (email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return CanhBao("Email không đúng định dạng!", txtEmail);

            string sdt = txtSoDienThoai.Text.Trim();
            if (sdt.Length > 0 && !Regex.IsMatch(sdt, @"^0\d{9}$"))
                return CanhBao("Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0!", txtSoDienThoai);

            if (cmbVaiTro.SelectedValue == null) return CanhBao("Vui lòng chọn vai trò!", cmbVaiTro);
            if (cmbTrangThai.SelectedValue == null) return CanhBao("Vui lòng chọn trạng thái!", cmbTrangThai);

            string mk = pwdMatKhau.Password;
            if (laThemMoi || mk.Length > 0 || pwdXacNhan.Password.Length > 0)
            {
                string loi = MatKhau.KiemTraMatKhauMoi(mk, pwdXacNhan.Password);
                if (loi != null)
                    return CanhBao(loi, pwdMatKhau);
            }
            return true;
        }

        // ---------- Tiện ích ----------

        private void ThemThamSoThongTin(SqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@TenDangNhap", txtTenDangNhap.Text.Trim());
            cmd.Parameters.AddWithValue("@HoTen", txtHoTen.Text.Trim());
            cmd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(txtEmail.Text) ? (object)DBNull.Value : txtEmail.Text.Trim());
            cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(txtSoDienThoai.Text) ? (object)DBNull.Value : txtSoDienThoai.Text.Trim());
            cmd.Parameters.AddWithValue("@VaiTro", cmbVaiTro.SelectedValue.ToString());
            cmd.Parameters.AddWithValue("@TrangThai", cmbTrangThai.SelectedValue.ToString());
        }

        private bool CanhBao(string thongBao, Control oCanSua)
        {
            MessageBox.Show(thongBao, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            oCanSua?.Focus();
            return false;
        }

        private void ClearForm()
        {
            selectedMaTaiKhoan = -1;
            dgTaiKhoan.SelectedItem = null;
            txtTenDangNhap.Clear();
            txtHoTen.Clear();
            txtEmail.Clear();
            txtSoDienThoai.Clear();
            cmbVaiTro.SelectedIndex = 0;   // Nhân viên
            cmbTrangThai.SelectedIndex = 0; // Hoạt động
            pwdMatKhau.Clear();
            pwdXacNhan.Clear();
            lblMatKhau.Text = "Mật khẩu:";
            lblGoiY.Text = "Mật khẩu tối thiểu 6 ký tự.";
        }
    }
}

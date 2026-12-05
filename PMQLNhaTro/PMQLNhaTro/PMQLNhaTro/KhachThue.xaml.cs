using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Configuration;
using System.Text.RegularExpressions;

namespace PMQLNhaTro
{
    /// <summary>
    /// Interaction logic for KhachThue.xaml
    /// </summary>
    public partial class KhachThue : UserControl
    {
        // Connection string từ app.config
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;
        private int selectedMaKhachThue = -1;

        public KhachThue()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, btnXoa);
            LoadData();
        }

        // Load dữ liệu từ database
        private void LoadData()
        {
            try
            {
                // Kiểm tra connection string
                if (string.IsNullOrEmpty(connectionString))
                {
                    MessageBox.Show("Không tìm thấy chuỗi kết nối database!", "Lỗi",
                                   MessageBoxButton.OK, MessageBoxImage.Error);
                    lblStatus.Text = "Lỗi: Không có chuỗi kết nối";
                    return;
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT MaKhachThue, HoTen, CMND_CCCD, SoDienThoai, 
                                   NgaySinh, QueQuan FROM KhachThue ORDER BY HoTen";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dgKhachThue.ItemsSource = dt.DefaultView;
                    lblTongSo.Text = dt.Rows.Count.ToString();
                    lblStatus.Text = "Dữ liệu đã được tải thành công";
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi kết nối database:\n{sqlEx.Message}\n\nVui lòng kiểm tra:\n- SQL Server đã chạy chưa?\n- Tên server và database có đúng không?\n- Quyền truy cập database",
                               "Lỗi Database", MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi kết nối database";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi tải dữ liệu";
            }
        }

        // Thêm khách thuê mới
        private void btnThem_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
                return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Kiểm tra CMND/CCCD đã tồn tại chưa
                    string checkQuery = "SELECT COUNT(*) FROM KhachThue WHERE CMND_CCCD = @CMND_CCCD";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@CMND_CCCD", txtCMND_CCCD.Text.Trim());

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("CMND/CCCD này đã tồn tại trong hệ thống!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtCMND_CCCD.Focus();
                        return;
                    }

                    string query = @"INSERT INTO KhachThue (HoTen, CMND_CCCD, SoDienThoai, QueQuan, NgaySinh) 
                                   VALUES (@HoTen, @CMND_CCCD, @SoDienThoai, @QueQuan, @NgaySinh)";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@HoTen", txtHoTen.Text.Trim());
                    cmd.Parameters.AddWithValue("@CMND_CCCD", txtCMND_CCCD.Text.Trim());
                    cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(txtSoDienThoai.Text) ? (object)DBNull.Value : txtSoDienThoai.Text.Trim());
                    cmd.Parameters.AddWithValue("@QueQuan", string.IsNullOrWhiteSpace(txtQueQuan.Text) ? (object)DBNull.Value : txtQueQuan.Text.Trim());
                    cmd.Parameters.AddWithValue("@NgaySinh", dpNgaySinh.SelectedDate ?? (object)DBNull.Value);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm khách thuê thành công!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadData();
                    ClearForm();
                    lblStatus.Text = "Thêm khách thuê thành công";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm khách thuê: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi thêm khách thuê";
            }
        }

        // Sửa thông tin khách thuê
        private void btnSua_Click(object sender, RoutedEventArgs e)
        {
            if (selectedMaKhachThue == -1)
            {
                MessageBox.Show("Vui lòng chọn khách thuê cần sửa!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateInput())
                return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Kiểm tra CMND/CCCD đã tồn tại ở khách thuê khác chưa
                    string checkQuery = "SELECT COUNT(*) FROM KhachThue WHERE CMND_CCCD = @CMND_CCCD AND MaKhachThue != @MaKhachThue";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@CMND_CCCD", txtCMND_CCCD.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@MaKhachThue", selectedMaKhachThue);

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("CMND/CCCD này đã tồn tại ở khách thuê khác!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtCMND_CCCD.Focus();
                        return;
                    }

                    string query = @"UPDATE KhachThue SET HoTen = @HoTen, CMND_CCCD = @CMND_CCCD, 
                                   SoDienThoai = @SoDienThoai, QueQuan = @QueQuan, NgaySinh = @NgaySinh 
                                   WHERE MaKhachThue = @MaKhachThue";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@HoTen", txtHoTen.Text.Trim());
                    cmd.Parameters.AddWithValue("@CMND_CCCD", txtCMND_CCCD.Text.Trim());
                    cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(txtSoDienThoai.Text) ? (object)DBNull.Value : txtSoDienThoai.Text.Trim());
                    cmd.Parameters.AddWithValue("@QueQuan", string.IsNullOrWhiteSpace(txtQueQuan.Text) ? (object)DBNull.Value : txtQueQuan.Text.Trim());
                    cmd.Parameters.AddWithValue("@NgaySinh", dpNgaySinh.SelectedDate ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaKhachThue", selectedMaKhachThue);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Cập nhật thông tin khách thuê thành công!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadData();
                    ClearForm();
                    lblStatus.Text = "Cập nhật khách thuê thành công";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật khách thuê: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi cập nhật khách thuê";
            }
        }

        // Xóa khách thuê
        private void btnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            if (selectedMaKhachThue == -1)
            {
                MessageBox.Show("Vui lòng chọn khách thuê cần xóa!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show("Bạn có chắc chắn muốn xóa khách thuê này?\n\nLưu ý: Nếu khách thuê đang có hợp đồng hiệu lực thì không thể xóa!",
                                                     "Xác nhận xóa", MessageBoxButton.YesNo,
                                                     MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        // Kiểm tra xem khách thuê có đang thuê phòng không
                        string checkQuery = @"SELECT COUNT(*) FROM HopDong 
                                            WHERE MaKhachThue = @MaKhachThue AND TrangThai = N'Đang hiệu lực'";
                        SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                        checkCmd.Parameters.AddWithValue("@MaKhachThue", selectedMaKhachThue);

                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show("Không thể xóa khách thuê đang có hợp đồng hiệu lực!", "Thông báo",
                                           MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        string query = "DELETE FROM KhachThue WHERE MaKhachThue = @MaKhachThue";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@MaKhachThue", selectedMaKhachThue);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Xóa khách thuê thành công!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadData();
                        ClearForm();
                        lblStatus.Text = "Xóa khách thuê thành công";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xóa khách thuê: {ex.Message}", "Lỗi",
                                   MessageBoxButton.OK, MessageBoxImage.Error);
                    lblStatus.Text = "Lỗi khi xóa khách thuê";
                }
            }
        }

        // Làm mới form
        private void btnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            LoadData();
            lblStatus.Text = "Đã làm mới dữ liệu";
        }

        // Tìm kiếm khách thuê
        private void btnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT MaKhachThue, HoTen, CMND_CCCD, SoDienThoai, NgaySinh, QueQuan 
                                   FROM KhachThue WHERE 1=1";

                    List<SqlParameter> parameters = new List<SqlParameter>();

                    // Tìm theo họ tên
                    if (!string.IsNullOrWhiteSpace(txtHoTen.Text))
                    {
                        query += " AND HoTen LIKE @HoTen";
                        parameters.Add(new SqlParameter("@HoTen", "%" + txtHoTen.Text.Trim() + "%"));
                    }

                    // Tìm theo CMND/CCCD
                    if (!string.IsNullOrWhiteSpace(txtCMND_CCCD.Text))
                    {
                        query += " AND CMND_CCCD LIKE @CMND_CCCD";
                        parameters.Add(new SqlParameter("@CMND_CCCD", "%" + txtCMND_CCCD.Text.Trim() + "%"));
                    }

                    // Tìm theo số điện thoại
                    if (!string.IsNullOrWhiteSpace(txtSoDienThoai.Text))
                    {
                        query += " AND SoDienThoai LIKE @SoDienThoai";
                        parameters.Add(new SqlParameter("@SoDienThoai", "%" + txtSoDienThoai.Text.Trim() + "%"));
                    }

                    // Tìm theo quê quán
                    if (!string.IsNullOrWhiteSpace(txtQueQuan.Text))
                    {
                        query += " AND QueQuan LIKE @QueQuan";
                        parameters.Add(new SqlParameter("@QueQuan", "%" + txtQueQuan.Text.Trim() + "%"));
                    }

                    // Tìm theo ngày sinh
                    if (dpNgaySinh.SelectedDate.HasValue)
                    {
                        query += " AND CAST(NgaySinh AS DATE) = CAST(@NgaySinh AS DATE)";
                        parameters.Add(new SqlParameter("@NgaySinh", dpNgaySinh.SelectedDate.Value));
                    }

                    query += " ORDER BY HoTen";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddRange(parameters.ToArray());

                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dgKhachThue.ItemsSource = dt.DefaultView;
                    lblTongSo.Text = dt.Rows.Count.ToString();

                    if (dt.Rows.Count == 0)
                    {
                        lblStatus.Text = "Không tìm thấy khách thuê nào phù hợp";
                        MessageBox.Show("Không tìm thấy khách thuê nào phù hợp với điều kiện tìm kiếm!",
                                       "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        lblStatus.Text = $"Tìm thấy {dt.Rows.Count} khách thuê";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tìm kiếm: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi tìm kiếm";
            }
        }

        // Event khi chọn dòng trong DataGrid
        private void dgKhachThue_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgKhachThue.SelectedItem is DataRowView row)
            {
                selectedMaKhachThue = Convert.ToInt32(row["MaKhachThue"]);

                // Hiển thị thông tin lên form
                txtHoTen.Text = row["HoTen"]?.ToString() ?? "";
                txtCMND_CCCD.Text = row["CMND_CCCD"]?.ToString() ?? "";
                txtSoDienThoai.Text = row["SoDienThoai"]?.ToString() ?? "";
                txtQueQuan.Text = row["QueQuan"]?.ToString() ?? "";

                // Xử lý ngày sinh
                if (row["NgaySinh"] != DBNull.Value && row["NgaySinh"] != null)
                {
                    dpNgaySinh.SelectedDate = Convert.ToDateTime(row["NgaySinh"]);
                }
                else
                {
                    dpNgaySinh.SelectedDate = null;
                }

                lblStatus.Text = $"Đã chọn khách thuê: {row["HoTen"]}";
            }
        }

        // Validate dữ liệu đầu vào
        private bool ValidateInput()
        {
            // Kiểm tra họ tên
            if (string.IsNullOrWhiteSpace(txtHoTen.Text))
            {
                MessageBox.Show("Vui lòng nhập họ tên!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtHoTen.Focus();
                return false;
            }

            // Kiểm tra độ dài họ tên
            if (txtHoTen.Text.Trim().Length < 2)
            {
                MessageBox.Show("Họ tên phải có ít nhất 2 ký tự!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtHoTen.Focus();
                return false;
            }

            // Kiểm tra CMND/CCCD
            if (string.IsNullOrWhiteSpace(txtCMND_CCCD.Text))
            {
                MessageBox.Show("Vui lòng nhập CMND/CCCD!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtCMND_CCCD.Focus();
                return false;
            }

            // Kiểm tra định dạng CMND/CCCD (9 hoặc 12 số)
            string cmnd = txtCMND_CCCD.Text.Trim();
            if (!Regex.IsMatch(cmnd, @"^\d{9}$|^\d{12}$"))
            {
                MessageBox.Show("CMND/CCCD phải là 9 số (CMND) hoặc 12 số (CCCD)!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtCMND_CCCD.Focus();
                return false;
            }

            // Kiểm tra số điện thoại (nếu có nhập)
            if (!string.IsNullOrWhiteSpace(txtSoDienThoai.Text))
            {
                string sdt = txtSoDienThoai.Text.Trim();
                if (!Regex.IsMatch(sdt, @"^(0[3|5|7|8|9])+([0-9]{8})$"))
                {
                    MessageBox.Show("Số điện thoại không đúng định dạng!\nVí dụ: 0901234567", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtSoDienThoai.Focus();
                    return false;
                }
            }

            // Kiểm tra ngày sinh (nếu có chọn)
            if (dpNgaySinh.SelectedDate.HasValue)
            {
                DateTime ngaySinh = dpNgaySinh.SelectedDate.Value;
                DateTime ngayHienTai = DateTime.Now;

                // Kiểm tra tuổi (phải từ 16 tuổi trở lên)
                int tuoi = ngayHienTai.Year - ngaySinh.Year;
                if (ngaySinh.Date > ngayHienTai.AddYears(-tuoi)) tuoi--;

                if (tuoi < 16)
                {
                    MessageBox.Show("Khách thuê phải từ 16 tuổi trở lên!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    dpNgaySinh.Focus();
                    return false;
                }

                if (tuoi > 120)
                {
                    MessageBox.Show("Ngày sinh không hợp lệ!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    dpNgaySinh.Focus();
                    return false;
                }
            }

            return true;
        }

        // Xóa dữ liệu trên form
        private void ClearForm()
        {
            txtHoTen.Text = "";
            txtCMND_CCCD.Text = "";
            txtSoDienThoai.Text = "";
            txtQueQuan.Text = "";
            dpNgaySinh.SelectedDate = null;
            selectedMaKhachThue = -1;
            dgKhachThue.SelectedItem = null;
        }
    }
}
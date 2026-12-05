using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Configuration;

namespace PMQLNhaTro
{
    /// <summary>
    /// Interaction logic for PhongTro.xaml
    /// </summary>
    public partial class PhongTro : UserControl
    {
        // Connection string từ app.config
        private string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;
        private int selectedMaPhong = -1;

        public PhongTro()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.QuanLyPhong, btnThem, btnSua, btnXoa);
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, btnXoa);
            LoadData();
            cmbTrangThai.SelectedIndex = 0; // Mặc định chọn "Trống"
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
                    string query = "SELECT MaPhong, SoPhong, DienTich, GiaThue, TrangThai, MoTa FROM PhongTro ORDER BY SoPhong";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dgPhongTro.ItemsSource = dt.DefaultView;
                    lblTongSo.Text = $"Tổng số phòng: {dt.Rows.Count}";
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

        // Thêm phòng trọ mới
        private void btnThem_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyPhong)) return;
            if (!ValidateInput())
                return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Kiểm tra số phòng đã tồn tại chưa
                    string checkQuery = "SELECT COUNT(*) FROM PhongTro WHERE SoPhong = @SoPhong";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@SoPhong", txtSoPhong.Text.Trim());

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("Số phòng này đã tồn tại!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string query = @"INSERT INTO PhongTro (SoPhong, DienTich, GiaThue, TrangThai, MoTa) 
                                   VALUES (@SoPhong, @DienTich, @GiaThue, @TrangThai, @MoTa)";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@SoPhong", txtSoPhong.Text.Trim());
                    cmd.Parameters.AddWithValue("@DienTich", Convert.ToDouble(txtDienTich.Text));
                    cmd.Parameters.AddWithValue("@GiaThue", Convert.ToDecimal(txtGiaThue.Text));
                    cmd.Parameters.AddWithValue("@TrangThai", ((ComboBoxItem)cmbTrangThai.SelectedItem).Content.ToString());
                    cmd.Parameters.AddWithValue("@MoTa", txtMoTa.Text.Trim());

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm phòng trọ thành công!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadData();
                    ClearForm();
                    lblStatus.Text = "Thêm phòng trọ thành công";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm phòng trọ: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi thêm phòng trọ";
            }
        }

        // Sửa thông tin phòng trọ
        private void btnSua_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyPhong)) return;
            if (selectedMaPhong == -1)
            {
                MessageBox.Show("Vui lòng chọn phòng trọ cần sửa!", "Thông báo",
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

                    // Kiểm tra số phòng đã tồn tại ở phòng khác chưa
                    string checkQuery = "SELECT COUNT(*) FROM PhongTro WHERE SoPhong = @SoPhong AND MaPhong != @MaPhong";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@SoPhong", txtSoPhong.Text.Trim());
                    checkCmd.Parameters.AddWithValue("@MaPhong", selectedMaPhong);

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("Số phòng này đã tồn tại ở phòng khác!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string query = @"UPDATE PhongTro SET SoPhong = @SoPhong, DienTich = @DienTich, 
                                   GiaThue = @GiaThue, TrangThai = @TrangThai, MoTa = @MoTa 
                                   WHERE MaPhong = @MaPhong";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@SoPhong", txtSoPhong.Text.Trim());
                    cmd.Parameters.AddWithValue("@DienTich", Convert.ToDouble(txtDienTich.Text));
                    cmd.Parameters.AddWithValue("@GiaThue", Convert.ToDecimal(txtGiaThue.Text));
                    cmd.Parameters.AddWithValue("@TrangThai", ((ComboBoxItem)cmbTrangThai.SelectedItem).Content.ToString());
                    cmd.Parameters.AddWithValue("@MoTa", txtMoTa.Text.Trim());
                    cmd.Parameters.AddWithValue("@MaPhong", selectedMaPhong);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Cập nhật phòng trọ thành công!", "Thông báo",
                                   MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadData();
                    ClearForm();
                    lblStatus.Text = "Cập nhật phòng trọ thành công";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật phòng trọ: {ex.Message}", "Lỗi",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                lblStatus.Text = "Lỗi khi cập nhật phòng trọ";
            }
        }

        // Xóa phòng trọ
        private void btnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.QuanLyPhong)) return;
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            if (selectedMaPhong == -1)
            {
                MessageBox.Show("Vui lòng chọn phòng trọ cần xóa!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show("Bạn có chắc chắn muốn xóa phòng trọ này?",
                                                     "Xác nhận xóa", MessageBoxButton.YesNo,
                                                     MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        // Kiểm tra xem phòng có đang được thuê không
                        string checkQuery = @"SELECT COUNT(*) FROM HopDong 
                                            WHERE MaPhong = @MaPhong AND TrangThai = N'Đang hiệu lực'";
                        SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                        checkCmd.Parameters.AddWithValue("@MaPhong", selectedMaPhong);

                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show("Không thể xóa phòng đang có hợp đồng hiệu lực!", "Thông báo",
                                           MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        string query = "DELETE FROM PhongTro WHERE MaPhong = @MaPhong";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@MaPhong", selectedMaPhong);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Xóa phòng trọ thành công!", "Thông báo",
                                       MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadData();
                        ClearForm();
                        lblStatus.Text = "Xóa phòng trọ thành công";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xóa phòng trọ: {ex.Message}", "Lỗi",
                                   MessageBoxButton.OK, MessageBoxImage.Error);
                    lblStatus.Text = "Lỗi khi xóa phòng trọ";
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

        // Sự kiện chọn dòng trong DataGrid
        private void dgPhongTro_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPhongTro.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgPhongTro.SelectedItem;
                selectedMaPhong = Convert.ToInt32(row["MaPhong"]);

                txtSoPhong.Text = row["SoPhong"].ToString();
                txtDienTich.Text = row["DienTich"].ToString();
                txtGiaThue.Text = row["GiaThue"].ToString();
                txtMoTa.Text = row["MoTa"].ToString();

                // Set trạng thái cho ComboBox
                string trangThai = row["TrangThai"].ToString();
                foreach (ComboBoxItem item in cmbTrangThai.Items)
                {
                    if (item.Content.ToString() == trangThai)
                    {
                        cmbTrangThai.SelectedItem = item;
                        break;
                    }
                }

                lblStatus.Text = $"Đã chọn phòng: {row["SoPhong"]}";
            }
        }

        // Validate dữ liệu đầu vào
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtSoPhong.Text))
            {
                MessageBox.Show("Vui lòng nhập số phòng!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtSoPhong.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtDienTich.Text))
            {
                MessageBox.Show("Vui lòng nhập diện tích!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDienTich.Focus();
                return false;
            }

            if (!double.TryParse(txtDienTich.Text, out double dienTich) || dienTich <= 0)
            {
                MessageBox.Show("Diện tích phải là số dương!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDienTich.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtGiaThue.Text))
            {
                MessageBox.Show("Vui lòng nhập giá thuê!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtGiaThue.Focus();
                return false;
            }

            if (!decimal.TryParse(txtGiaThue.Text, out decimal giaThue) || giaThue <= 0)
            {
                MessageBox.Show("Giá thuê phải là số dương!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                txtGiaThue.Focus();
                return false;
            }

            if (cmbTrangThai.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn trạng thái!", "Thông báo",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbTrangThai.Focus();
                return false;
            }

            return true;
        }

        // Xóa dữ liệu trên form
        private void ClearForm()
        {
            txtSoPhong.Clear();
            txtDienTich.Clear();
            txtGiaThue.Clear();
            txtMoTa.Clear();
            cmbTrangThai.SelectedIndex = 0;
            selectedMaPhong = -1;
            dgPhongTro.SelectedItem = null;
        }
    }
}
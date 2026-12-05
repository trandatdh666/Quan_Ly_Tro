using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class ChiTietHoaDon : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;
        private DataTable chiTietHoaDonTable = new DataTable();

        public ChiTietHoaDon()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, btnXoa);
            LoadComboBoxes();
            LoadChiTietHoaDon();
        }

        // Load danh sách Mã Hóa Đơn và Dịch Vụ vào ComboBox
        private void LoadComboBoxes()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Load Mã Hóa Đơn
                    SqlCommand cmdHoaDon = new SqlCommand("SELECT MaHoaDon FROM HoaDon", conn);
                    SqlDataAdapter adapterHoaDon = new SqlDataAdapter(cmdHoaDon);
                    DataTable dtHoaDon = new DataTable();
                    adapterHoaDon.Fill(dtHoaDon);
                    cmbMaHoaDon.ItemsSource = dtHoaDon.DefaultView;
                    cmbMaHoaDon.DisplayMemberPath = "MaHoaDon";

                    // Load Dịch Vụ
                    SqlCommand cmdDichVu = new SqlCommand("SELECT MaDichVu, TenDichVu FROM DichVu", conn);
                    SqlDataAdapter adapterDichVu = new SqlDataAdapter(cmdDichVu);
                    DataTable dtDichVu = new DataTable();
                    adapterDichVu.Fill(dtDichVu);
                    cmbMaDichVu.ItemsSource = dtDichVu.DefaultView;
                    cmbMaDichVu.DisplayMemberPath = "TenDichVu";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load ComboBox: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Load danh sách Chi Tiết Hóa Đơn vào DataGrid
        private void LoadChiTietHoaDon(string searchText = "")
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT ct.MaChiTiet, ct.MaHoaDon, ct.MaDichVu, dv.TenDichVu, ct.SoLuong, ct.ThanhTien
                        FROM ChiTietHoaDon ct
                        JOIN DichVu dv ON ct.MaDichVu = dv.MaDichVu
                        WHERE dv.TenDichVu LIKE @searchText OR CAST(ct.MaHoaDon AS NVARCHAR) LIKE @searchText";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@searchText", $"%{searchText}%");
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    chiTietHoaDonTable.Clear();
                    adapter.Fill(chiTietHoaDonTable);
                    dgChiTietHoaDon.ItemsSource = chiTietHoaDonTable.DefaultView;
                    lblTongSo.Text = $"Tổng số chi tiết: {chiTietHoaDonTable.Rows.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Tính Thành Tiền khi thay đổi Số Lượng hoặc Dịch Vụ
        private void txtSoLuong_TextChanged(object sender, TextChangedEventArgs e)
        {
            CalculateThanhTien();
        }

        // Đổi dịch vụ thì tính lại Thành Tiền theo đơn giá mới
        private void cmbMaDichVu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CalculateThanhTien();
        }

        private void CalculateThanhTien()
        {
            try
            {
                if (float.TryParse(txtSoLuong.Text, out float soLuong) && cmbMaDichVu.SelectedItem != null)
                {
                    DataRowView selectedDichVu = (DataRowView)cmbMaDichVu.SelectedItem;
                    int maDichVu = Convert.ToInt32(selectedDichVu["MaDichVu"]);

                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        SqlCommand cmd = new SqlCommand("SELECT DonGia FROM DichVu WHERE MaDichVu = @MaDichVu", conn);
                        cmd.Parameters.AddWithValue("@MaDichVu", maDichVu);
                        decimal donGia = Convert.ToDecimal(cmd.ExecuteScalar());
                        decimal thanhTien = (decimal)soLuong * donGia;
                        txtThanhTien.Text = thanhTien.ToString("N0");
                    }
                }
                else
                {
                    txtThanhTien.Text = "0";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tính thành tiền: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Xử lý nút Thêm
        private void btnThem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput()) return;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        INSERT INTO ChiTietHoaDon (MaHoaDon, MaDichVu, SoLuong, ThanhTien)
                        VALUES (@MaHoaDon, @MaDichVu, @SoLuong, @ThanhTien)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaHoaDon", Convert.ToInt32(((DataRowView)cmbMaHoaDon.SelectedItem)["MaHoaDon"]));
                    cmd.Parameters.AddWithValue("@MaDichVu", Convert.ToInt32(((DataRowView)cmbMaDichVu.SelectedItem)["MaDichVu"]));
                    cmd.Parameters.AddWithValue("@SoLuong", float.Parse(txtSoLuong.Text));
                    cmd.Parameters.AddWithValue("@ThanhTien", decimal.Parse(txtThanhTien.Text));
                    cmd.ExecuteNonQuery();
                    lblStatus.Text = "Thêm chi tiết hóa đơn thành công!";
                    LoadChiTietHoaDon();
                    ClearForm();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Xử lý nút Sửa
        private void btnSua_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgChiTietHoaDon.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một chi tiết hóa đơn để sửa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!ValidateInput()) return;

                DataRowView selectedRow = (DataRowView)dgChiTietHoaDon.SelectedItem;
                int maChiTiet = Convert.ToInt32(selectedRow["MaChiTiet"]);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE ChiTietHoaDon
                        SET MaHoaDon = @MaHoaDon, MaDichVu = @MaDichVu, SoLuong = @SoLuong, ThanhTien = @ThanhTien
                        WHERE MaChiTiet = @MaChiTiet";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaChiTiet", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaHoaDon", Convert.ToInt32(((DataRowView)cmbMaHoaDon.SelectedItem)["MaHoaDon"]));
                    cmd.Parameters.AddWithValue("@MaDichVu", Convert.ToInt32(((DataRowView)cmbMaDichVu.SelectedItem)["MaDichVu"]));
                    cmd.Parameters.AddWithValue("@SoLuong", float.Parse(txtSoLuong.Text));
                    cmd.Parameters.AddWithValue("@ThanhTien", decimal.Parse(txtThanhTien.Text));
                    cmd.ExecuteNonQuery();
                    lblStatus.Text = "Sửa chi tiết hóa đơn thành công!";
                    LoadChiTietHoaDon();
                    ClearForm();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sửa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Xử lý nút Xóa
        private void btnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            try
            {
                if (dgChiTietHoaDon.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một chi tiết hóa đơn để xóa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)dgChiTietHoaDon.SelectedItem;
                int maChiTiet = Convert.ToInt32(selectedRow["MaChiTiet"]);

                if (MessageBox.Show("Bạn có chắc muốn xóa chi tiết hóa đơn này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "DELETE FROM ChiTietHoaDon WHERE MaChiTiet = @MaChiTiet";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@MaChiTiet", maChiTiet);
                        cmd.ExecuteNonQuery();
                        lblStatus.Text = "Xóa chi tiết hóa đơn thành công!";
                        LoadChiTietHoaDon();
                        ClearForm();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xóa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Xử lý nút Làm Mới
        private void btnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            LoadChiTietHoaDon();
            lblStatus.Text = "Sẵn sàng";
        }

        // Xử lý sự kiện chọn hàng trong DataGrid
        private void dgChiTietHoaDon_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgChiTietHoaDon.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgChiTietHoaDon.SelectedItem;
                cmbMaHoaDon.SelectedValue = row["MaHoaDon"];
                cmbMaDichVu.SelectedValue = row["MaDichVu"];
                txtSoLuong.Text = row["SoLuong"].ToString();
                txtThanhTien.Text = row["ThanhTien"].ToString();
            }
        }

        // Xử lý tìm kiếm
        private void btnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            LoadChiTietHoaDon(txtTimKiem.Text);
        }

        private void txtTimKiem_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadChiTietHoaDon(txtTimKiem.Text);
        }

        // Xóa trắng form
        private void ClearForm()
        {
            cmbMaHoaDon.SelectedIndex = -1;
            cmbMaDichVu.SelectedIndex = -1;
            txtSoLuong.Text = "";
            txtThanhTien.Text = "";
            txtTimKiem.Text = "";
            dgChiTietHoaDon.SelectedItem = null;
        }

        // Kiểm tra đầu vào
        private bool ValidateInput()
        {
            if (cmbMaHoaDon.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Mã Hóa Đơn!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (cmbMaDichVu.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Dịch Vụ!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!float.TryParse(txtSoLuong.Text, out float soLuong) || soLuong <= 0)
            {
                MessageBox.Show("Số lượng phải là số dương!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }
    }
}
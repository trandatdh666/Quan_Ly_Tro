using System;
using System.Globalization;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class DichVu : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;
        private int selectedMaDichVu = -1;

        public DichVu()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, BtnXoa);
            try
            {
                if (string.IsNullOrEmpty(connectionString))
                {
                    MessageBox.Show("Chuỗi kết nối rỗng! Vui lòng kiểm tra tệp App.config.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    LblStatus.Text = "Lỗi chuỗi kết nối";
                    return;
                }
                LoadDichVu();
                UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khởi tạo: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi khởi tạo";
            }
        }

        private void LoadDichVu()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT MaDichVu, TenDichVu, DonGia, DonViTinh FROM DichVu ORDER BY TenDichVu";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    DgDichVu.ItemsSource = dt.DefaultView;
                    UpdateStatusBar();
                    LblStatus.Text = "Đã tải danh sách dịch vụ";
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi SQL khi tải dữ liệu: {sqlEx.Message}\nKiểm tra lại chuỗi kết nối hoặc cơ sở dữ liệu!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi tải dữ liệu";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khác khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi tải dữ liệu";
            }
        }

        private void UpdateStatusBar()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Đếm tổng số dịch vụ
                    string countQuery = "SELECT COUNT(*) FROM DichVu";
                    using (SqlCommand countCmd = new SqlCommand(countQuery, conn))
                    {
                        int totalCount = (int)countCmd.ExecuteScalar();
                        LblTongSo.Text = totalCount.ToString();

                        // Tính giá trung bình
                        if (totalCount > 0)
                        {
                            string avgQuery = "SELECT AVG(DonGia) FROM DichVu";
                            using (SqlCommand avgCmd = new SqlCommand(avgQuery, conn))
                            {
                                object avgResult = avgCmd.ExecuteScalar();
                                LblGiaTrungBinh.Text = avgResult != DBNull.Value
                                    ? $"{Convert.ToDecimal(avgResult):N0} VND"
                                    : "0 VND";
                            }
                        }
                        else
                        {
                            LblGiaTrungBinh.Text = "0 VND";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LblTongSo.Text = "0";
                LblGiaTrungBinh.Text = "0 VND";
                LblStatus.Text = $"Lỗi cập nhật trạng thái: {ex.Message}";
            }
        }

        private void DgDichVu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (DgDichVu.SelectedItem is DataRowView row)
                {
                    selectedMaDichVu = Convert.ToInt32(row["MaDichVu"]);
                    TxtTenDichVu.Text = row["TenDichVu"]?.ToString() ?? "";
                    TxtDonGia.Text = row["DonGia"]?.ToString() ?? "";
                    CboDonViTinh.Text = row["DonViTinh"]?.ToString() ?? "";
                    LblStatus.Text = $"Đã chọn dịch vụ: {row["TenDichVu"]}";
                }
                else
                {
                    ClearForm();
                    LblStatus.Text = "Không có dịch vụ được chọn";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi chọn dịch vụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi chọn dịch vụ";
            }
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XemDichVu)) return;
            if (!ValidateInput()) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO DichVu (TenDichVu, DonGia, DonViTinh) VALUES (@TenDichVu, @DonGia, @DonViTinh)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@TenDichVu", SqlDbType.NVarChar).Value = TxtTenDichVu.Text.Trim();
                        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = DocDonGia();
                        cmd.Parameters.Add("@DonViTinh", SqlDbType.NVarChar).Value = CboDonViTinh.Text.Trim();

                        int result = cmd.ExecuteNonQuery();
                        if (result > 0)
                        {
                            MessageBox.Show("Thêm dịch vụ thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadDichVu();
                            ClearForm();
                            LblStatus.Text = "Thêm dịch vụ thành công";
                        }
                        else
                        {
                            MessageBox.Show("Không thể thêm dịch vụ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            LblStatus.Text = "Lỗi thêm dịch vụ";
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi SQL khi thêm dịch vụ: {sqlEx.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi thêm dịch vụ";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khác khi thêm dịch vụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi thêm dịch vụ";
            }
        }

        private void BtnSua_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XemDichVu)) return;
            if (selectedMaDichVu == -1)
            {
                MessageBox.Show("Vui lòng chọn dịch vụ cần cập nhật!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateInput()) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE DichVu SET TenDichVu = @TenDichVu, DonGia = @DonGia, DonViTinh = @DonViTinh WHERE MaDichVu = @MaDichVu";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@MaDichVu", SqlDbType.Int).Value = selectedMaDichVu;
                        cmd.Parameters.Add("@TenDichVu", SqlDbType.NVarChar).Value = TxtTenDichVu.Text.Trim();
                        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = DocDonGia();
                        cmd.Parameters.Add("@DonViTinh", SqlDbType.NVarChar).Value = CboDonViTinh.Text.Trim();

                        int result = cmd.ExecuteNonQuery();
                        if (result > 0)
                        {
                            MessageBox.Show("Cập nhật dịch vụ thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadDichVu();
                            ClearForm();
                            LblStatus.Text = "Cập nhật dịch vụ thành công";
                        }
                        else
                        {
                            MessageBox.Show("Không thể cập nhật dịch vụ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            LblStatus.Text = "Lỗi cập nhật dịch vụ";
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi SQL khi cập nhật dịch vụ: {sqlEx.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi cập nhật dịch vụ";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khác khi cập nhật dịch vụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi cập nhật dịch vụ";
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XemDichVu)) return;
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            if (selectedMaDichVu == -1)
            {
                MessageBox.Show("Vui lòng chọn dịch vụ cần xóa!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Bạn có chắc chắn muốn xóa dịch vụ này?\nLưu ý: Không thể xóa nếu dịch vụ đã được sử dụng trong hóa đơn.",
                "Xác nhận xóa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Kiểm tra xem dịch vụ đã được sử dụng trong hóa đơn chưa
                    string checkQuery = "SELECT COUNT(*) FROM ChiTietHoaDon WHERE MaDichVu = @MaDichVu";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.Add("@MaDichVu", SqlDbType.Int).Value = selectedMaDichVu;
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show("Không thể xóa dịch vụ này vì đã được sử dụng trong hóa đơn!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            LblStatus.Text = "Không thể xóa dịch vụ";
                            return;
                        }
                    }

                    // Xóa dịch vụ
                    string deleteQuery = "DELETE FROM DichVu WHERE MaDichVu = @MaDichVu";
                    using (SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn))
                    {
                        deleteCmd.Parameters.Add("@MaDichVu", SqlDbType.Int).Value = selectedMaDichVu;
                        int deleteResult = deleteCmd.ExecuteNonQuery();
                        if (deleteResult > 0)
                        {
                            MessageBox.Show("Xóa dịch vụ thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadDichVu();
                            ClearForm();
                            LblStatus.Text = "Xóa dịch vụ thành công";
                        }
                        else
                        {
                            MessageBox.Show("Không thể xóa dịch vụ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            LblStatus.Text = "Lỗi xóa dịch vụ";
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi SQL khi xóa dịch vụ: {sqlEx.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi xóa dịch vụ";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khác khi xóa dịch vụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi xóa dịch vụ";
            }
        }

        private void BtnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ClearForm();
                LoadDichVu();
                LblStatus.Text = "Đã làm mới dữ liệu";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi làm mới: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi làm mới dữ liệu";
            }
        }

        private void BtnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            string searchTerm = TxtTenDichVu.Text.Trim();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT MaDichVu, TenDichVu, DonGia, DonViTinh 
                                   FROM DichVu 
                                   WHERE TenDichVu LIKE @SearchTerm OR DonViTinh LIKE @SearchTerm
                                   ORDER BY TenDichVu";
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.Add("@SearchTerm", SqlDbType.NVarChar).Value = "%" + searchTerm + "%";
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        DgDichVu.ItemsSource = dt.DefaultView;
                        LblStatus.Text = $"Tìm thấy {dt.Rows.Count} dịch vụ phù hợp";
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Lỗi SQL khi tìm kiếm: {sqlEx.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi tìm kiếm";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khác khi tìm kiếm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi tìm kiếm";
            }
        }

        // Đọc đơn giá theo định dạng số của máy (vd. en-US "3,500.5" hoặc vi-VN "3.500,5").
        // Trước đây code xóa mọi dấu phẩy, nên với định dạng tiếng Việt "3500,00" bị đọc thành 350000.
        private decimal DocDonGia() => decimal.Parse(TxtDonGia.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture);

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(TxtTenDichVu.Text))
            {
                MessageBox.Show("Vui lòng nhập tên dịch vụ!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtTenDichVu.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(TxtDonGia.Text))
            {
                MessageBox.Show("Vui lòng nhập đơn giá!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtDonGia.Focus();
                return false;
            }

            if (!decimal.TryParse(TxtDonGia.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal donGia) || donGia <= 0)
            {
                MessageBox.Show("Đơn giá phải là số dương hợp lệ!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtDonGia.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(CboDonViTinh.Text))
            {
                MessageBox.Show("Vui lòng nhập đơn vị tính!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                CboDonViTinh.Focus();
                return false;
            }

            return true;
        }

        private void ClearForm()
        {
            TxtTenDichVu.Clear();
            TxtDonGia.Clear();
            CboDonViTinh.SelectedIndex = -1;
            CboDonViTinh.Text = "";
            selectedMaDichVu = -1;
            DgDichVu.SelectedItem = null;
        }
    }
}
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class ThanhToan : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;
        private readonly DataTable thanhToanTable = new DataTable();

        public ThanhToan()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, btnXoa);
            // Gắn sự kiện một lần duy nhất (trước đây bị gắn lại mỗi lần tải ComboBox)
            cmbMaHoaDon.SelectionChanged += CmbMaHoaDon_SelectionChanged;
            LoadComboBox();
            LoadThanhToan();
            txtSoTienThanhToan.IsReadOnly = true;
        }

        // Danh sách hóa đơn chưa thanh toán; kemMaHoaDon: thêm hóa đơn của thanh toán đang được chọn
        // (hóa đơn đó đã thanh toán nên bình thường không có trong danh sách, khiến không sửa được).
        private void LoadComboBox(int? kemMaHoaDon = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand(@"
                        SELECT MaHoaDon FROM HoaDon
                        WHERE TrangThaiThanhToan = N'Chưa thanh toán' OR MaHoaDon = @KemMaHoaDon
                        ORDER BY MaHoaDon", conn);
                    cmd.Parameters.AddWithValue("@KemMaHoaDon", (object)kemMaHoaDon ?? DBNull.Value);
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    cmbMaHoaDon.ItemsSource = dt.DefaultView;
                    cmbMaHoaDon.DisplayMemberPath = "MaHoaDon";
                    cmbMaHoaDon.SelectedValuePath = "MaHoaDon";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load ComboBox: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbMaHoaDon_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbMaHoaDon.SelectedValue != null)
            {
                int maHoaDon = Convert.ToInt32(cmbMaHoaDon.SelectedValue);
                decimal totalPayment = CalculateTotalPayment(maHoaDon);
                txtSoTienThanhToan.Text = totalPayment.ToString("N0");
            }
            else
            {
                txtSoTienThanhToan.Text = "";
            }
        }

        private decimal CalculateTotalPayment(int maHoaDon)
        {
            decimal total = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Lấy TongTien từ HoaDon
                    string queryHoaDon = "SELECT TongTien FROM HoaDon WHERE MaHoaDon = @MaHoaDon";
                    SqlCommand cmdHoaDon = new SqlCommand(queryHoaDon, conn);
                    cmdHoaDon.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                    object tongTienHoaDon = cmdHoaDon.ExecuteScalar();
                    if (tongTienHoaDon != null && tongTienHoaDon != DBNull.Value)
                    {
                        total = Convert.ToDecimal(tongTienHoaDon);
                    }

                    // Lấy tổng ThanhTien từ ChiTietHoaDon
                    string queryChiTiet = "SELECT SUM(ThanhTien) FROM ChiTietHoaDon WHERE MaHoaDon = @MaHoaDon";
                    SqlCommand cmdChiTiet = new SqlCommand(queryChiTiet, conn);
                    cmdChiTiet.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                    object sumThanhTien = cmdChiTiet.ExecuteScalar();
                    if (sumThanhTien != null && sumThanhTien != DBNull.Value)
                    {
                        total += Convert.ToDecimal(sumThanhTien);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tính tổng tiền thanh toán: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return total;
        }

        private void LoadThanhToan(string searchText = "")
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT tt.MaThanhToan, tt.MaHoaDon, tt.NgayThanhToan, tt.SoTienThanhToan, 
                               tt.PhuongThucThanhToan, tt.GhiChu
                        FROM ThanhToan tt
                        WHERE CAST(tt.MaHoaDon AS NVARCHAR) LIKE @searchText";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@searchText", $"%{searchText}%");
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    thanhToanTable.Clear();
                    adapter.Fill(thanhToanTable);
                    dgThanhToan.ItemsSource = thanhToanTable.DefaultView;
                    lblTongSo.Text = $"Tổng số thanh toán: {thanhToanTable.Rows.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnThem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput()) return;

                int maHoaDon = Convert.ToInt32(cmbMaHoaDon.SelectedValue);
                decimal expectedTotal = CalculateTotalPayment(maHoaDon);
                decimal soTienThanhToan = decimal.Parse(txtSoTienThanhToan.Text);

                if (soTienThanhToan != expectedTotal)
                {
                    MessageBox.Show($"Số tiền thanh toán phải bằng tổng tiền hóa đơn và chi tiết hóa đơn ({expectedTotal:N0})!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            string query = @"
                                INSERT INTO ThanhToan (MaHoaDon, NgayThanhToan, SoTienThanhToan, PhuongThucThanhToan, GhiChu)
                                VALUES (@MaHoaDon, @NgayThanhToan, @SoTienThanhToan, @PhuongThucThanhToan, @GhiChu)";
                            SqlCommand cmd = new SqlCommand(query, conn, transaction);
                            cmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                            cmd.Parameters.AddWithValue("@NgayThanhToan", dpNgayThanhToan.SelectedDate.Value);
                            cmd.Parameters.AddWithValue("@SoTienThanhToan", soTienThanhToan);
                            cmd.Parameters.AddWithValue("@PhuongThucThanhToan", ((ComboBoxItem)cmbPhuongThucThanhToan.SelectedItem).Content.ToString());
                            cmd.Parameters.AddWithValue("@GhiChu", txtGhiChu.Text ?? (object)DBNull.Value);
                            cmd.ExecuteNonQuery();

                            UpdateHoaDonStatus(conn, transaction, maHoaDon, soTienThanhToan, expectedTotal);

                            transaction.Commit();
                            lblStatus.Text = "Thêm thanh toán thành công!";
                            LoadThanhToan();
                            LoadComboBox();
                            ClearForm();
                        }
                        catch
                        {
                            if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thêm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnSua_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgThanhToan.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một thanh toán để sửa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!ValidateInput()) return;

                DataRowView selectedRow = (DataRowView)dgThanhToan.SelectedItem;
                int maThanhToan = Convert.ToInt32(selectedRow["MaThanhToan"]);
                int maHoaDonCu = Convert.ToInt32(selectedRow["MaHoaDon"]);
                int maHoaDon = Convert.ToInt32(cmbMaHoaDon.SelectedValue);
                decimal expectedTotal = CalculateTotalPayment(maHoaDon);
                decimal soTienThanhToan = decimal.Parse(txtSoTienThanhToan.Text);

                if (soTienThanhToan != expectedTotal)
                {
                    MessageBox.Show($"Số tiền thanh toán phải bằng tổng tiền hóa đơn và chi tiết hóa đơn ({expectedTotal:N0})!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            string query = @"
                                UPDATE ThanhToan
                                SET MaHoaDon = @MaHoaDon, NgayThanhToan = @NgayThanhToan, 
                                    SoTienThanhToan = @SoTienThanhToan, PhuongThucThanhToan = @PhuongThucThanhToan, 
                                    GhiChu = @GhiChu
                                WHERE MaThanhToan = @MaThanhToan";
                            SqlCommand cmd = new SqlCommand(query, conn, transaction);
                            cmd.Parameters.AddWithValue("@MaThanhToan", maThanhToan);
                            cmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                            cmd.Parameters.AddWithValue("@NgayThanhToan", dpNgayThanhToan.SelectedDate.Value);
                            cmd.Parameters.AddWithValue("@SoTienThanhToan", soTienThanhToan);
                            cmd.Parameters.AddWithValue("@PhuongThucThanhToan", ((ComboBoxItem)cmbPhuongThucThanhToan.SelectedItem).Content.ToString());
                            cmd.Parameters.AddWithValue("@GhiChu", txtGhiChu.Text ?? (object)DBNull.Value);
                            cmd.ExecuteNonQuery();

                            UpdateHoaDonStatus(conn, transaction, maHoaDon, soTienThanhToan, expectedTotal);

                            // Nếu chuyển thanh toán sang hóa đơn khác: hóa đơn cũ không còn thanh toán nào thì trở về "Chưa thanh toán"
                            if (maHoaDonCu != maHoaDon)
                            {
                                SqlCommand resetCmd = new SqlCommand(@"
                                    UPDATE HoaDon SET TrangThaiThanhToan = N'Chưa thanh toán'
                                    WHERE MaHoaDon = @MaHoaDonCu
                                      AND NOT EXISTS (SELECT 1 FROM ThanhToan WHERE MaHoaDon = @MaHoaDonCu)", conn, transaction);
                                resetCmd.Parameters.AddWithValue("@MaHoaDonCu", maHoaDonCu);
                                resetCmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            lblStatus.Text = "Sửa thanh toán thành công!";
                            LoadThanhToan();
                            LoadComboBox();
                            ClearForm();
                        }
                        catch
                        {
                            if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sửa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            try
            {
                if (dgThanhToan.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một thanh toán để xóa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)dgThanhToan.SelectedItem;
                int maThanhToan = Convert.ToInt32(selectedRow["MaThanhToan"]);
                int maHoaDon = Convert.ToInt32(selectedRow["MaHoaDon"]);

                if (MessageBox.Show("Bạn có chắc muốn xóa thanh toán này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlTransaction transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                string query = "DELETE FROM ThanhToan WHERE MaThanhToan = @MaThanhToan";
                                SqlCommand cmd = new SqlCommand(query, conn, transaction);
                                cmd.Parameters.AddWithValue("@MaThanhToan", maThanhToan);
                                cmd.ExecuteNonQuery();

                                string updateHoaDon = @"UPDATE HoaDon SET TrangThaiThanhToan = N'Chưa thanh toán'
                                                         WHERE MaHoaDon = @MaHoaDon AND NOT EXISTS (SELECT 1 FROM ThanhToan WHERE MaHoaDon = @MaHoaDon)";
                                SqlCommand updateCmd = new SqlCommand(updateHoaDon, conn, transaction);
                                updateCmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                                updateCmd.ExecuteNonQuery();

                                transaction.Commit();
                                lblStatus.Text = "Xóa thanh toán thành công!";
                                LoadThanhToan();
                                LoadComboBox();
                                ClearForm();
                            }
                            catch
                            {
                                if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                                throw;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xóa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            LoadThanhToan();
            lblStatus.Text = "Sẵn sàng";
        }

        private void dgThanhToan_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgThanhToan.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgThanhToan.SelectedItem;
                // Nạp lại danh sách để có cả hóa đơn của thanh toán này rồi mới chọn
                LoadComboBox(Convert.ToInt32(row["MaHoaDon"]));
                cmbMaHoaDon.SelectedValue = row["MaHoaDon"];
                dpNgayThanhToan.SelectedDate = DateTime.Parse(row["NgayThanhToan"].ToString());
                txtSoTienThanhToan.Text = Convert.ToDecimal(row["SoTienThanhToan"]).ToString("N0");
                cmbPhuongThucThanhToan.Text = row["PhuongThucThanhToan"].ToString();
                txtGhiChu.Text = row["GhiChu"]?.ToString();
            }
        }

        private void btnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            LoadThanhToan(txtTimKiem.Text);
        }

        private void txtTimKiem_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadThanhToan(txtTimKiem.Text);
        }

        // totalPayment được tính trước khi mở transaction (trước đây hàm này mở thêm một kết nối riêng ngay trong transaction)
        private void UpdateHoaDonStatus(SqlConnection conn, SqlTransaction transaction, int maHoaDon, decimal soTienThanhToan, decimal totalPayment)
        {
            string trangThai = soTienThanhToan >= totalPayment ? "Đã thanh toán" : "Chưa thanh toán";
            string updateQuery = "UPDATE HoaDon SET TrangThaiThanhToan = @TrangThai WHERE MaHoaDon = @MaHoaDon";
            SqlCommand updateCmd = new SqlCommand(updateQuery, conn, transaction);
            updateCmd.Parameters.AddWithValue("@TrangThai", trangThai);
            updateCmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
            updateCmd.ExecuteNonQuery();
        }

        private void ClearForm()
        {
            cmbMaHoaDon.SelectedIndex = -1;
            dpNgayThanhToan.SelectedDate = null;
            txtSoTienThanhToan.Text = "";
            cmbPhuongThucThanhToan.SelectedIndex = -1;
            txtGhiChu.Text = "";
            txtTimKiem.Text = "";
            dgThanhToan.SelectedItem = null;
        }

        private bool ValidateInput()
        {
            if (cmbMaHoaDon.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Mã Hóa Đơn!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!dpNgayThanhToan.SelectedDate.HasValue)
            {
                MessageBox.Show("Vui lòng chọn Ngày Thanh Toán!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!decimal.TryParse(txtSoTienThanhToan.Text, out decimal soTienThanhToan) || soTienThanhToan <= 0)
            {
                MessageBox.Show("Số tiền thanh toán phải là số dương!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (cmbPhuongThucThanhToan.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Phương Thức Thanh Toán!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }
    }
}
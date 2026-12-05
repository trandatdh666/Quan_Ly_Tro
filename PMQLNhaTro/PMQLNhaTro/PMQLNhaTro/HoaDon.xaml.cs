using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class HoaDon : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;
        private readonly DataTable hoaDonTable = new DataTable();

        public HoaDon()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, btnXoa);
            // Phòng luôn lấy theo hợp đồng nên không cho chọn tay (tránh hóa đơn phòng A gắn hợp đồng phòng B)
            cmbMaPhong.IsEnabled = false;
            cmbMaHopDong.SelectionChanged += CmbMaHopDong_SelectionChanged;
            LoadComboBoxes();
            LoadHoaDon();
        }

        // kemMaHopDong: thêm hợp đồng của hóa đơn đang chọn (có thể đã hết hiệu lực) để sửa được hóa đơn cũ
        private void LoadComboBoxes(int? kemMaHopDong = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    SqlCommand cmdPhong = new SqlCommand("SELECT MaPhong, SoPhong FROM PhongTro", conn);
                    SqlDataAdapter adapterPhong = new SqlDataAdapter(cmdPhong);
                    DataTable dtPhong = new DataTable();
                    adapterPhong.Fill(dtPhong);
                    cmbMaPhong.ItemsSource = dtPhong.DefaultView;
                    cmbMaPhong.DisplayMemberPath = "SoPhong";
                    cmbMaPhong.SelectedValuePath = "MaPhong";

                    SqlCommand cmdHopDong = new SqlCommand(@"
                        SELECT MaHopDong, MaPhong FROM HopDong
                        WHERE TrangThai = N'Đang hiệu lực' OR MaHopDong = @KemMaHopDong
                        ORDER BY MaHopDong", conn);
                    cmdHopDong.Parameters.AddWithValue("@KemMaHopDong", (object)kemMaHopDong ?? DBNull.Value);
                    SqlDataAdapter adapterHopDong = new SqlDataAdapter(cmdHopDong);
                    DataTable dtHopDong = new DataTable();
                    adapterHopDong.Fill(dtHopDong);
                    cmbMaHopDong.ItemsSource = dtHopDong.DefaultView;
                    cmbMaHopDong.DisplayMemberPath = "MaHopDong";
                    cmbMaHopDong.SelectedValuePath = "MaHopDong";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load ComboBox: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbMaHopDong_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Dùng SelectedItem: khi gán SelectedValue bằng code, SelectedValue chưa kịp cập nhật lúc sự kiện chạy
            if (cmbMaHopDong.SelectedItem is DataRowView hopDong)
            {
                int maHopDong = Convert.ToInt32(hopDong["MaHopDong"]);
                cmbMaPhong.SelectedValue = hopDong["MaPhong"];
                decimal giaThue = GetGiaThueFromHopDong(maHopDong);
                txtTongTien.Text = giaThue.ToString("N0");
            }
            else
            {
                cmbMaPhong.SelectedIndex = -1;
                txtTongTien.Text = "";
            }
        }

        private decimal GetGiaThueFromHopDong(int maHopDong)
        {
            decimal giaThue = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT pt.GiaThue
                        FROM HopDong hd
                        JOIN PhongTro pt ON hd.MaPhong = pt.MaPhong
                        WHERE hd.MaHopDong = @MaHopDong";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        giaThue = Convert.ToDecimal(result);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi lấy giá thuê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return giaThue;
        }

        private void LoadHoaDon(string searchText = "")
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT hd.MaHoaDon, hd.MaPhong, pt.SoPhong, hd.MaHopDong, hd.NgayLap, hd.TongTien, hd.TrangThaiThanhToan
                        FROM HoaDon hd
                        JOIN PhongTro pt ON hd.MaPhong = pt.MaPhong
                        WHERE (CAST(hd.MaHoaDon AS NVARCHAR) LIKE @searchText OR pt.SoPhong LIKE @searchText)
                        ORDER BY hd.MaHoaDon, hd.NgayLap";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@searchText", $"%{searchText}%");
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    hoaDonTable.Clear();
                    adapter.Fill(hoaDonTable);
                    dgHoaDon.ItemsSource = hoaDonTable.DefaultView;
                    lblTongSo.Text = $"Tổng số hóa đơn: {hoaDonTable.Rows.Count}";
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

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        INSERT INTO HoaDon (MaPhong, MaHopDong, NgayLap, TongTien, TrangThaiThanhToan)
                        SELECT MaPhong, MaHopDong, @NgayLap, @TongTien, @TrangThaiThanhToan
                        FROM HopDong WHERE MaHopDong = @MaHopDong";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaHopDong", Convert.ToInt32(cmbMaHopDong.SelectedValue));
                    cmd.Parameters.AddWithValue("@NgayLap", dpNgayLap.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@TongTien", decimal.Parse(txtTongTien.Text));
                    cmd.Parameters.AddWithValue("@TrangThaiThanhToan", ((ComboBoxItem)cmbTrangThaiThanhToan.SelectedItem).Content.ToString());
                    cmd.ExecuteNonQuery();
                    lblStatus.Text = "Thêm hóa đơn thành công!";
                    LoadHoaDon();
                    ClearForm();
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
                if (dgHoaDon.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một hóa đơn để sửa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!ValidateInput()) return;

                DataRowView selectedRow = (DataRowView)dgHoaDon.SelectedItem;
                int maHoaDon = Convert.ToInt32(selectedRow["MaHoaDon"]);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE hd
                        SET MaPhong = hdg.MaPhong, MaHopDong = hdg.MaHopDong, NgayLap = @NgayLap, 
                            TongTien = @TongTien, TrangThaiThanhToan = @TrangThaiThanhToan
                        FROM HoaDon hd JOIN HopDong hdg ON hdg.MaHopDong = @MaHopDong
                        WHERE hd.MaHoaDon = @MaHoaDon";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                    cmd.Parameters.AddWithValue("@MaHopDong", Convert.ToInt32(cmbMaHopDong.SelectedValue));
                    cmd.Parameters.AddWithValue("@NgayLap", dpNgayLap.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@TongTien", decimal.Parse(txtTongTien.Text));
                    cmd.Parameters.AddWithValue("@TrangThaiThanhToan", ((ComboBoxItem)cmbTrangThaiThanhToan.SelectedItem).Content.ToString());
                    cmd.ExecuteNonQuery();
                    lblStatus.Text = "Sửa hóa đơn thành công!";
                    LoadHoaDon();
                    ClearForm();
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
                if (dgHoaDon.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn một hóa đơn để xóa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)dgHoaDon.SelectedItem;
                int maHoaDon = Convert.ToInt32(selectedRow["MaHoaDon"]);

                if (MessageBox.Show("Bạn có chắc muốn xóa hóa đơn này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string checkChiTiet = "SELECT COUNT(*) FROM ChiTietHoaDon WHERE MaHoaDon = @MaHoaDon";
                        SqlCommand checkCmd = new SqlCommand(checkChiTiet, conn);
                        checkCmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                        int chiTietCount = (int)checkCmd.ExecuteScalar();

                        if (chiTietCount > 0)
                        {
                            MessageBox.Show("Không thể xóa hóa đơn này vì có chi tiết hóa đơn liên quan!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        SqlCommand checkThanhToan = new SqlCommand("SELECT COUNT(*) FROM ThanhToan WHERE MaHoaDon = @MaHoaDon", conn);
                        checkThanhToan.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                        if ((int)checkThanhToan.ExecuteScalar() > 0)
                        {
                            MessageBox.Show("Không thể xóa hóa đơn này vì đã có thanh toán! Dữ liệu thanh toán cần được giữ lại để thống kê.", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        string query = "DELETE FROM HoaDon WHERE MaHoaDon = @MaHoaDon";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@MaHoaDon", maHoaDon);
                        cmd.ExecuteNonQuery();
                        lblStatus.Text = "Xóa hóa đơn thành công!";
                        LoadHoaDon();
                        ClearForm();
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
            LoadHoaDon();
            lblStatus.Text = "Sẵn sàng";
        }

        private void dgHoaDon_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgHoaDon.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgHoaDon.SelectedItem;
                // Nạp lại danh sách để có cả hợp đồng của hóa đơn này (kể cả hợp đồng đã hết hiệu lực)
                LoadComboBoxes(Convert.ToInt32(row["MaHopDong"]));
                cmbMaHopDong.SelectedValue = row["MaHopDong"];
                cmbMaPhong.SelectedValue = row["MaPhong"];
                dpNgayLap.SelectedDate = DateTime.Parse(row["NgayLap"].ToString());
                txtTongTien.Text = row["TongTien"].ToString();
                cmbTrangThaiThanhToan.Text = row["TrangThaiThanhToan"].ToString();
            }
        }

        private void btnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            LoadHoaDon(txtTimKiem.Text);
        }

        private void txtTimKiem_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadHoaDon(txtTimKiem.Text);
        }

        private void ClearForm()
        {
            cmbMaPhong.SelectedIndex = -1;
            cmbMaHopDong.SelectedIndex = -1;
            dpNgayLap.SelectedDate = null;
            txtTongTien.Text = "";
            cmbTrangThaiThanhToan.SelectedIndex = -1;
            txtTimKiem.Text = "";
            dgHoaDon.SelectedItem = null;
        }

        private bool ValidateInput()
        {
            if (cmbMaPhong.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Mã Phòng!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (cmbMaHopDong.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Mã Hợp Đồng!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!dpNgayLap.SelectedDate.HasValue)
            {
                MessageBox.Show("Vui lòng chọn Ngày Lập!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!decimal.TryParse(txtTongTien.Text, out decimal tongTien) || tongTien <= 0)
            {
                MessageBox.Show("Tổng tiền phải là số dương!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (cmbTrangThaiThanhToan.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn Trạng Thái Thanh Toán!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }
    }
}
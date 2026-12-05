using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class HopDong : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"].ConnectionString;
        private const string TrangThaiDangHieuLuc = "Đang hiệu lực";

        public HopDong()
        {
            InitializeComponent();
            PhanQuyen.AnNeuKhongCo(Quyen.XoaDuLieu, BtnXoa);
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Load danh sách phòng trọ
                    string phongQuery = "SELECT MaPhong, SoPhong FROM PhongTro WHERE TrangThai IN (N'Trống', N'Đã thuê')";
                    SqlDataAdapter phongAdapter = new SqlDataAdapter(phongQuery, conn);
                    DataTable phongDt = new DataTable();
                    phongAdapter.Fill(phongDt);
                    CboPhong.ItemsSource = phongDt.DefaultView;
                    CboPhong.DisplayMemberPath = "SoPhong";
                    CboPhong.SelectedValuePath = "MaPhong";

                    // Load danh sách khách thuê
                    string khachQuery = "SELECT MaKhachThue, HoTen FROM KhachThue";
                    SqlDataAdapter khachAdapter = new SqlDataAdapter(khachQuery, conn);
                    DataTable khachDt = new DataTable();
                    khachAdapter.Fill(khachDt);
                    CboKhachThue.ItemsSource = khachDt.DefaultView;
                    CboKhachThue.DisplayMemberPath = "HoTen";
                    CboKhachThue.SelectedValuePath = "MaKhachThue";

                    // Load danh sách hợp đồng
                    LoadHopDongGrid(conn);

                    // Cập nhật trạng thái
                    UpdateStatusBar(conn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                LblStatus.Text = "Lỗi tải dữ liệu";
            }
        }

        private void LoadHopDongGrid(SqlConnection conn, string searchTerm = "")
        {
            string query = @"
                SELECT hd.MaHopDong, hd.MaPhong, pt.SoPhong, kt.HoTen AS TenKhachThue, 
                       hd.NgayBatDau, hd.NgayKetThuc, hd.TienCoc, pt.GiaThue, hd.TrangThai
                FROM HopDong hd
                JOIN PhongTro pt ON hd.MaPhong = pt.MaPhong
                JOIN KhachThue kt ON hd.MaKhachThue = kt.MaKhachThue";

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query += " WHERE pt.SoPhong LIKE @SearchTerm OR kt.HoTen LIKE @SearchTerm OR CAST(hd.MaHopDong AS NVARCHAR) LIKE @SearchTerm";
            }

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    cmd.Parameters.AddWithValue("@SearchTerm", $"%{searchTerm}%");
                }

                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                DgHopDong.ItemsSource = dt.DefaultView;
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (!PhanQuyen.KiemTra(Quyen.XoaDuLieu)) return;
            try
            {
                if (DgHopDong.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn hợp đồng để xóa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var result = MessageBox.Show("Bạn có chắc chắn muốn xóa hợp đồng này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.No) return;

                DataRowView selectedRow = (DataRowView)DgHopDong.SelectedItem;
                int maHopDong = Convert.ToInt32(selectedRow["MaHopDong"]);
                int maPhong = Convert.ToInt32(selectedRow["MaPhong"]);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // Hợp đồng đã có hóa đơn thì không xóa, để giữ dữ liệu hóa đơn và thanh toán cho thống kê
                            int soHoaDon;
                            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM HoaDon WHERE MaHopDong = @MaHopDong", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                                soHoaDon = (int)cmd.ExecuteScalar();
                            }

                            if (soHoaDon > 0)
                            {
                                if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                                MessageBox.Show($"Không thể xóa hợp đồng này vì đã có {soHoaDon} hóa đơn liên quan.\n" +
                                                "Dữ liệu hóa đơn và thanh toán cần được giữ lại để thống kê.\n\n" +
                                                "Nếu hợp đồng đã kết thúc, hãy chuyển trạng thái sang 'Hết hiệu lực' rồi bấm Sửa.",
                                                "Không thể xóa", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            string deleteHopDongQuery = "DELETE FROM HopDong WHERE MaHopDong = @MaHopDong";
                            using (SqlCommand cmd = new SqlCommand(deleteHopDongQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                                int rowsAffected = cmd.ExecuteNonQuery();
                                if (rowsAffected == 0)
                                {
                                    throw new Exception("Không tìm thấy hợp đồng để xóa.");
                                }
                            }

                            // Cập nhật trạng thái phòng theo các hợp đồng còn lại
                            CapNhatTrangThaiPhong(conn, transaction, maPhong);

                            transaction.Commit();
                            LoadHopDongGrid(conn);
                            UpdateStatusBar(conn);
                            ClearInputs();
                            MessageBox.Show("Xóa hợp đồng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                            MessageBox.Show($"Lỗi khi xóa hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            System.Diagnostics.Debug.WriteLine($"Error in BtnXoa_Click: {ex}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xóa hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"Error in BtnXoa_Click: {ex}");
            }
        }

        // Đếm số hợp đồng đang hiệu lực của một phòng (có thể bỏ qua một hợp đồng đang sửa).
        // UPDLOCK/HOLDLOCK giữ khóa đến hết transaction để hai người không cùng tạo hợp đồng cho một phòng.
        private static int DemHopDongHieuLuc(SqlConnection conn, SqlTransaction transaction, int maPhong, int? boQuaMaHopDong)
        {
            string query = @"
                SELECT COUNT(*) FROM HopDong WITH (UPDLOCK, HOLDLOCK)
                WHERE MaPhong = @MaPhong AND TrangThai = N'Đang hiệu lực'
                  AND (@BoQuaMaHopDong IS NULL OR MaHopDong <> @BoQuaMaHopDong)";
            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@MaPhong", maPhong);
                cmd.Parameters.AddWithValue("@BoQuaMaHopDong", (object)boQuaMaHopDong ?? DBNull.Value);
                return (int)cmd.ExecuteScalar();
            }
        }

        // Trạng thái phòng: 'Đã thuê' nếu còn hợp đồng hiệu lực; nếu không thì 'Trống'
        // (giữ nguyên 'Đang sửa chữa' nếu phòng đang sửa).
        private static void CapNhatTrangThaiPhong(SqlConnection conn, SqlTransaction transaction, int maPhong)
        {
            string query = @"
                UPDATE PhongTro SET TrangThai = CASE
                    WHEN EXISTS (SELECT 1 FROM HopDong WHERE MaPhong = @MaPhong AND TrangThai = N'Đang hiệu lực') THEN N'Đã thuê'
                    WHEN TrangThai = N'Đang sửa chữa' THEN TrangThai
                    ELSE N'Trống'
                END
                WHERE MaPhong = @MaPhong";
            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@MaPhong", maPhong);
                cmd.ExecuteNonQuery();
            }
        }

        private void UpdateStatusBar(SqlConnection conn)
        {
            string query = @"
                SELECT 
                    (SELECT COUNT(*) FROM HopDong) AS TongSo,
                    (SELECT COUNT(*) FROM HopDong WHERE TrangThai = N'Đang hiệu lực') AS DangHieuLuc,
                    (SELECT COUNT(*) FROM HopDong WHERE TrangThai = N'Hết hiệu lực') AS HetHieuLuc";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        LblTongSo.Text = reader["TongSo"].ToString();
                        LblDangHieuLuc.Text = reader["DangHieuLuc"].ToString();
                        LblHetHieuLuc.Text = reader["HetHieuLuc"].ToString();
                    }
                }
            }
            LblStatus.Text = "Sẵn sàng";
        }

        private void CboPhong_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CboPhong.SelectedValue != null)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "SELECT GiaThue, DienTich FROM PhongTro WHERE MaPhong = @MaPhong";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@MaPhong", CboPhong.SelectedValue);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    TxtGiaThue.Text = Convert.ToDecimal(reader["GiaThue"]).ToString("N0");
                                    TxtDienTich.Text = reader["DienTich"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi tải thông tin phòng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInput()) return;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            int maPhong = Convert.ToInt32(CboPhong.SelectedValue);
                            if (DemHopDongHieuLuc(conn, transaction, maPhong, null) > 0)
                            {
                                if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                                MessageBox.Show("Phòng này đang có hợp đồng hiệu lực. Không thể tạo thêm hợp đồng cho phòng này!",
                                                "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            string query = @"
                                INSERT INTO HopDong (MaPhong, MaKhachThue, NgayBatDau, NgayKetThuc, TienCoc, TrangThai)
                                VALUES (@MaPhong, @MaKhachThue, @NgayBatDau, @NgayKetThuc, @TienCoc, @TrangThai)";

                            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MaPhong", CboPhong.SelectedValue);
                                cmd.Parameters.AddWithValue("@MaKhachThue", CboKhachThue.SelectedValue);
                                cmd.Parameters.AddWithValue("@NgayBatDau", DpNgayBatDau.SelectedDate.Value);

                                if (DpNgayKetThuc.SelectedDate.HasValue)
                                    cmd.Parameters.AddWithValue("@NgayKetThuc", DpNgayKetThuc.SelectedDate.Value);
                                else
                                    cmd.Parameters.AddWithValue("@NgayKetThuc", DBNull.Value);

                                cmd.Parameters.AddWithValue("@TienCoc", decimal.Parse(TxtTienCoc.Text));
                                cmd.Parameters.AddWithValue("@TrangThai", TrangThaiDangHieuLuc);
                                cmd.ExecuteNonQuery();
                            }

                            CapNhatTrangThaiPhong(conn, transaction, maPhong);

                            transaction.Commit();
                            LoadHopDongGrid(conn);
                            UpdateStatusBar(conn);
                            ClearInputs();
                            MessageBox.Show("Thêm hợp đồng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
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
                MessageBox.Show($"Lỗi khi thêm hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSua_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DgHopDong.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn hợp đồng để sửa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!ValidateInput()) return;

                if (CboTrangThai.SelectedValue == null)
                {
                    MessageBox.Show("Vui lòng chọn trạng thái hợp đồng!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)DgHopDong.SelectedItem;
                int maHopDong = Convert.ToInt32(selectedRow["MaHopDong"]);
                int maPhongMoi = Convert.ToInt32(CboPhong.SelectedValue);
                string trangThaiMoi = CboTrangThai.SelectedValue.ToString();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // Lấy phòng hiện tại của hợp đồng (trước khi sửa)
                            object maPhongCuObj;
                            using (SqlCommand cmd = new SqlCommand("SELECT MaPhong FROM HopDong WHERE MaHopDong = @MaHopDong", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                                maPhongCuObj = cmd.ExecuteScalar();
                            }
                            if (maPhongCuObj == null)
                            {
                                throw new Exception("Không tìm thấy hợp đồng để cập nhật!");
                            }
                            int maPhongCu = Convert.ToInt32(maPhongCuObj);

                            // Không cho phép một phòng có hai hợp đồng cùng hiệu lực
                            if (trangThaiMoi == TrangThaiDangHieuLuc && DemHopDongHieuLuc(conn, transaction, maPhongMoi, maHopDong) > 0)
                            {
                                if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                                MessageBox.Show("Phòng được chọn đang có hợp đồng hiệu lực khác. Không thể cập nhật!",
                                                "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }

                            string query = @"
                                UPDATE HopDong
                                SET MaPhong = @MaPhong, MaKhachThue = @MaKhachThue, NgayBatDau = @NgayBatDau,
                                    NgayKetThuc = @NgayKetThuc, TienCoc = @TienCoc, TrangThai = @TrangThai
                                WHERE MaHopDong = @MaHopDong";

                            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                                cmd.Parameters.AddWithValue("@MaPhong", maPhongMoi);
                                cmd.Parameters.AddWithValue("@MaKhachThue", CboKhachThue.SelectedValue);
                                cmd.Parameters.AddWithValue("@NgayBatDau", DpNgayBatDau.SelectedDate.Value);

                                if (DpNgayKetThuc.SelectedDate.HasValue)
                                    cmd.Parameters.AddWithValue("@NgayKetThuc", DpNgayKetThuc.SelectedDate.Value);
                                else
                                    cmd.Parameters.AddWithValue("@NgayKetThuc", DBNull.Value);

                                cmd.Parameters.AddWithValue("@TienCoc", decimal.Parse(TxtTienCoc.Text));
                                cmd.Parameters.AddWithValue("@TrangThai", trangThaiMoi);
                                cmd.ExecuteNonQuery();
                            }

                            // Đồng bộ trạng thái phòng cũ và phòng mới
                            CapNhatTrangThaiPhong(conn, transaction, maPhongCu);
                            if (maPhongMoi != maPhongCu)
                            {
                                CapNhatTrangThaiPhong(conn, transaction, maPhongMoi);
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                            throw;
                        }
                    }

                    LoadHopDongGrid(conn);
                    UpdateStatusBar(conn);
                    ClearInputs();
                    MessageBox.Show("Cập nhật hợp đồng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sửa hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearInputs();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                LoadHopDongGrid(conn);
                UpdateStatusBar(conn);
            }
            LblStatus.Text = "Sẵn sàng";
        }

        private void BtnTimKiem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var inputDialog = new InputDialog("Nhập từ khóa tìm kiếm (Mã HĐ, Số phòng, Tên khách thuê):", "Tìm kiếm hợp đồng");
                if (inputDialog.ShowDialog() == true && !string.IsNullOrEmpty(inputDialog.Answer))
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        LoadHopDongGrid(conn, inputDialog.Answer);
                        LblStatus.Text = $"Đã tìm kiếm với từ khóa: {inputDialog.Answer}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tìm kiếm: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnGiaHan_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DgHopDong.SelectedItem == null)
                {
                    MessageBox.Show("Vui lòng chọn hợp đồng để gia hạn!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DataRowView selectedRow = (DataRowView)DgHopDong.SelectedItem;
                int maHopDong = Convert.ToInt32(selectedRow["MaHopDong"]);

                DateTime? currentEndDate = selectedRow["NgayKetThuc"] != DBNull.Value
                    ? (DateTime?)Convert.ToDateTime(selectedRow["NgayKetThuc"])
                    : null;

                string currentStatus = selectedRow["TrangThai"].ToString();
                if (currentStatus == "Hết hiệu lực")
                {
                    MessageBox.Show("Không thể gia hạn hợp đồng đã hết hiệu lực!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string promptMessage = currentEndDate.HasValue
                    ? $"Ngày kết thúc hiện tại: {currentEndDate.Value:dd/MM/yyyy}\nNhập ngày kết thúc mới (dd/MM/yyyy):"
                    : "Nhập ngày kết thúc mới (dd/MM/yyyy):";

                var inputDialog = new InputDialog(promptMessage, "Gia hạn hợp đồng");

                if (inputDialog.ShowDialog() == true && !string.IsNullOrEmpty(inputDialog.Answer))
                {
                    if (DateTime.TryParseExact(inputDialog.Answer, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                    {
                        DateTime today = DateTime.Today;

                        if (parsedDate <= today)
                        {
                            MessageBox.Show("Ngày kết thúc mới phải lớn hơn ngày hiện tại!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (currentEndDate.HasValue && parsedDate <= currentEndDate.Value)
                        {
                            MessageBox.Show($"Ngày kết thúc mới phải lớn hơn ngày kết thúc hiện tại ({currentEndDate.Value:dd/MM/yyyy})!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        string confirmMessage = currentEndDate.HasValue
                            ? $"Bạn có chắc chắn muốn gia hạn hợp đồng từ {currentEndDate.Value:dd/MM/yyyy} đến {parsedDate:dd/MM/yyyy}?"
                            : $"Bạn có chắc chắn muốn thiết lập ngày kết thúc hợp đồng là {parsedDate:dd/MM/yyyy}?";

                        var confirmResult = MessageBox.Show(confirmMessage, "Xác nhận gia hạn", MessageBoxButton.YesNo, MessageBoxImage.Question);

                        if (confirmResult == MessageBoxResult.Yes)
                        {
                            using (SqlConnection conn = new SqlConnection(connectionString))
                            {
                                conn.Open();
                                using (SqlTransaction transaction = conn.BeginTransaction())
                                {
                                    try
                                    {
                                        string query = @"UPDATE HopDong 
                                               SET NgayKetThuc = @NgayKetThuc, 
                                                   TrangThai = N'Đang hiệu lực'
                                               WHERE MaHopDong = @MaHopDong";

                                        using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
                                        {
                                            cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                                            cmd.Parameters.AddWithValue("@NgayKetThuc", parsedDate);
                                            int rowsAffected = cmd.ExecuteNonQuery();

                                            if (rowsAffected == 0)
                                            {
                                                throw new Exception("Không tìm thấy hợp đồng để cập nhật!");
                                            }
                                        }

                                        CapNhatTrangThaiPhong(conn, transaction, Convert.ToInt32(selectedRow["MaPhong"]));

                                        transaction.Commit();
                                        LoadHopDongGrid(conn);
                                        UpdateStatusBar(conn);
                                        ClearInputs();

                                        string successMessage = currentEndDate.HasValue
                                            ? $"Gia hạn hợp đồng thành công!\nNgày kết thúc mới: {parsedDate:dd/MM/yyyy}"
                                            : $"Thiết lập ngày kết thúc hợp đồng thành công!\nNgày kết thúc: {parsedDate:dd/MM/yyyy}";

                                        MessageBox.Show(successMessage, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                                    }
                                    catch (Exception ex)
                                    {
                                        if (transaction.Connection != null) transaction.Rollback(); // sau Commit thì Connection = null
                                        throw new Exception($"Lỗi khi cập nhật cơ sở dữ liệu: {ex.Message}");
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show("Định dạng ngày không hợp lệ! Vui lòng nhập theo định dạng dd/MM/yyyy\nVí dụ: 31/12/2024", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi gia hạn hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"Error in BtnGiaHan_Click: {ex}");
            }
        }

        private void DgHopDong_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgHopDong.SelectedItem != null)
            {
                try
                {
                    DataRowView selectedRow = (DataRowView)DgHopDong.SelectedItem;
                    int maHopDong = Convert.ToInt32(selectedRow["MaHopDong"]);

                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = @"
                            SELECT hd.MaPhong, hd.MaKhachThue, hd.NgayBatDau, hd.NgayKetThuc, hd.TienCoc, hd.TrangThai, 
                                   pt.GiaThue, pt.DienTich
                            FROM HopDong hd
                            JOIN PhongTro pt ON hd.MaPhong = pt.MaPhong
                            WHERE hd.MaHopDong = @MaHopDong";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@MaHopDong", maHopDong);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    CboPhong.SelectedValue = reader["MaPhong"].ToString();
                                    CboKhachThue.SelectedValue = reader["MaKhachThue"].ToString();
                                    DpNgayBatDau.SelectedDate = Convert.ToDateTime(reader["NgayBatDau"]);
                                    DpNgayKetThuc.SelectedDate = reader["NgayKetThuc"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["NgayKetThuc"]) : null;
                                    TxtTienCoc.Text = Convert.ToDecimal(reader["TienCoc"]).ToString("N0");
                                    CboTrangThai.SelectedValue = reader["TrangThai"].ToString();
                                    TxtGiaThue.Text = Convert.ToDecimal(reader["GiaThue"]).ToString("N0");
                                    TxtDienTich.Text = reader["DienTich"].ToString();
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi hiển thị thông tin hợp đồng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool ValidateInput()
        {
            if (CboPhong.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn phòng!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (CboKhachThue.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn khách thuê!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!DpNgayBatDau.SelectedDate.HasValue)
            {
                MessageBox.Show("Vui lòng chọn ngày bắt đầu!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (DpNgayKetThuc.SelectedDate.HasValue && DpNgayKetThuc.SelectedDate < DpNgayBatDau.SelectedDate)
            {
                MessageBox.Show("Ngày kết thúc phải lớn hơn ngày bắt đầu!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrEmpty(TxtTienCoc.Text) || !decimal.TryParse(TxtTienCoc.Text, out decimal tienCoc) || tienCoc < 0)
            {
                MessageBox.Show("Tiền cọc không hợp lệ!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void ClearInputs()
        {
            CboPhong.SelectedValue = null;
            CboKhachThue.SelectedValue = null;
            DpNgayBatDau.SelectedDate = null;
            DpNgayKetThuc.SelectedDate = null;
            TxtTienCoc.Text = string.Empty;
            CboTrangThai.SelectedIndex = 0;
            TxtGiaThue.Text = string.Empty;
            TxtDienTich.Text = string.Empty;
            DgHopDong.SelectedItem = null;
        }
    }

    public class InputDialog : Window
    {
        public string Answer { get; private set; }

        public InputDialog(string question, string title)
        {
            Width = 400;
            Height = 200;
            Title = title;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;

            var stackPanel = new StackPanel { Margin = new Thickness(20) };

            var questionLabel = new TextBlock
            {
                Text = question,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };

            var answerTextBox = new TextBox
            {
                Height = 30,
                Margin = new Thickness(0, 0, 0, 15)
            };

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var okButton = new Button
            {
                Content = "OK",
                Width = 80,
                Height = 30,
                Margin = new Thickness(0, 0, 10, 0),
                IsDefault = true
            };

            var cancelButton = new Button
            {
                Content = "Cancel",
                Width = 80,
                Height = 30,
                IsCancel = true
            };

            okButton.Click += (sender, e) =>
            {
                Answer = answerTextBox.Text;
                DialogResult = true;
            };

            cancelButton.Click += (sender, e) =>
            {
                DialogResult = false;
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);

            stackPanel.Children.Add(questionLabel);
            stackPanel.Children.Add(answerTextBox);
            stackPanel.Children.Add(buttonPanel);

            Content = stackPanel;
        }
    }
}
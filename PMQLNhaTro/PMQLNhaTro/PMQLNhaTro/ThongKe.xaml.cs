using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Text;
using System.IO;

namespace PMQLNhaTro
{
    public partial class ThongKe : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;
        private readonly DataTable thongKeTable = new DataTable();

        public ThongKe()
        {
            InitializeComponent();
            LoadThongKe();
        }

        private void LoadThongKe(DateTime? ngayBatDau = null, DateTime? ngayKetThuc = null, string trangThai = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Thống kê theo hóa đơn (trước đây theo bảng ThanhToan nên lọc "Chưa thanh toán" luôn rỗng).
                    // Phải thu = tiền hóa đơn + chi tiết dịch vụ; Đã thu = tổng các lần thanh toán.
                    string query = @"
                        SELECT hd.MaHoaDon, pt.SoPhong, hd.NgayLap,
                               hd.TongTien + ISNULL((SELECT SUM(ct.ThanhTien) FROM ChiTietHoaDon ct WHERE ct.MaHoaDon = hd.MaHoaDon), 0) AS TongTien,
                               ISNULL((SELECT SUM(tt.SoTienThanhToan) FROM ThanhToan tt WHERE tt.MaHoaDon = hd.MaHoaDon), 0) AS DaThu,
                               hd.TrangThaiThanhToan
                        FROM HoaDon hd
                        JOIN PhongTro pt ON hd.MaPhong = pt.MaPhong
                        WHERE (@NgayBatDau IS NULL OR hd.NgayLap >= @NgayBatDau)
                        AND (@NgayKetThuc IS NULL OR hd.NgayLap <= @NgayKetThuc)
                        AND (@TrangThai IS NULL OR hd.TrangThaiThanhToan = @TrangThai OR @TrangThai = N'Tất cả')
                        ORDER BY hd.NgayLap, hd.MaHoaDon";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@NgayBatDau", (object)ngayBatDau ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@NgayKetThuc", (object)ngayKetThuc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TrangThai", (object)trangThai ?? DBNull.Value);
                    SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                    thongKeTable.Clear();
                    adapter.Fill(thongKeTable);
                    dgThongKe.ItemsSource = thongKeTable.DefaultView;
                    lblTongSo.Text = $"Tổng số hóa đơn: {thongKeTable.Rows.Count}";
                    CalculateTotal();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateTotal()
        {
            decimal phaiThu = 0, daThu = 0;
            foreach (DataRow row in thongKeTable.Rows)
            {
                phaiThu += Convert.ToDecimal(row["TongTien"]);
                daThu += Convert.ToDecimal(row["DaThu"]);
            }
            decimal conNo = Math.Max(0, phaiThu - daThu);
            lblStatus.Text = $"Phải thu: {phaiThu:N0} VNĐ  |  Đã thu: {daThu:N0} VNĐ  |  Còn nợ: {conNo:N0} VNĐ";
        }

        private void BtnLoc_Click(object sender, RoutedEventArgs e)
        {
            DateTime? ngayBatDau = dpNgayBatDau.SelectedDate;
            DateTime? ngayKetThuc = dpNgayKetThuc.SelectedDate;
            string trangThai = cmbTrangThai.SelectedItem != null ? ((ComboBoxItem)cmbTrangThai.SelectedItem).Content.ToString() : "Tất cả";
            LoadThongKe(ngayBatDau, ngayKetThuc, trangThai);
        }

        private void BtnXuatExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (thongKeTable.Rows.Count == 0)
                {
                    MessageBox.Show("Không có dữ liệu để xuất.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv",
                    FileName = $"ThongKeHoaDon_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    StringBuilder csvContent = new StringBuilder();

                    // Add headers
                    csvContent.AppendLine("\"Mã Hóa Đơn\",\"Số Phòng\",\"Ngày Lập\",\"Phải Thu (VNĐ)\",\"Đã Thu (VNĐ)\",\"Trạng Thái\"");

                    // Add data
                    foreach (DataRow row in thongKeTable.Rows)
                    {
                        string maHoaDon = row["MaHoaDon"].ToString().Replace("\"", "\"\"");
                        string soPhong = row["SoPhong"].ToString().Replace("\"", "\"\"");
                        string ngayLap = row["NgayLap"] != DBNull.Value ? Convert.ToDateTime(row["NgayLap"]).ToString("dd/MM/yyyy") : "";
                        string tongTien = row["TongTien"] != DBNull.Value ? Convert.ToDecimal(row["TongTien"]).ToString("#,##0") : "0";
                        string daThu = Convert.ToDecimal(row["DaThu"]).ToString("#,##0");
                        string trangThai = row["TrangThaiThanhToan"].ToString().Replace("\"", "\"\"");

                        csvContent.AppendLine($"\"{maHoaDon}\",\"{soPhong}\",\"{ngayLap}\",\"{tongTien}\",\"{daThu}\",\"{trangThai}\"");
                    }

                    // Save the file
                    File.WriteAllText(saveFileDialog.FileName, csvContent.ToString(), Encoding.UTF8);
                    MessageBox.Show("Xuất file CSV thành công! File có thể mở bằng Excel.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất CSV: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLamMoi_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            LoadThongKe();
        }

        private void ClearForm()
        {
            dpNgayBatDau.SelectedDate = null;
            dpNgayKetThuc.SelectedDate = null;
            cmbTrangThai.SelectedIndex = 0;
            dgThongKe.SelectedItem = null;
        }
    }
}
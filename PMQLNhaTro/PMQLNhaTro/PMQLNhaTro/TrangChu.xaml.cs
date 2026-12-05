using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PMQLNhaTro
{
    public partial class TrangChu : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["QuanLyNhaTroDBConnection"]?.ConnectionString;

        public TrangChu()
        {
            InitializeComponent();
            LoadThongKe();
        }

        // Load thống kê cơ bản
        private void LoadThongKe()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Tổng số phòng
                    string queryPhong = "SELECT COUNT(*) FROM PhongTro";
                    SqlCommand cmdPhong = new SqlCommand(queryPhong, conn);
                    lblTongPhong.Text = cmdPhong.ExecuteScalar().ToString();

                    // Tổng số hóa đơn
                    string queryHoaDon = "SELECT COUNT(*) FROM HoaDon";
                    SqlCommand cmdHoaDon = new SqlCommand(queryHoaDon, conn);
                    lblTongHoaDon.Text = cmdHoaDon.ExecuteScalar().ToString();

                    // Tổng số hợp đồng
                    string queryHopDong = "SELECT COUNT(*) FROM HopDong WHERE TrangThai = N'Đang hiệu lực'";
                    SqlCommand cmdHopDong = new SqlCommand(queryHopDong, conn);
                    lblTongHopDong.Text = cmdHopDong.ExecuteScalar().ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi load thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
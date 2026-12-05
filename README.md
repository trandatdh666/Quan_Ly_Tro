# Phần mềm Quản lý Nhà trọ

Ứng dụng desktop (WPF, .NET Framework 4.7.2, SQL Server) giúp chủ nhà trọ quản lý phòng, khách thuê, hợp đồng, hóa đơn, thanh toán và xem thống kê doanh thu.

## Tính năng

| Màn hình | Chức năng chính |
|---|---|
| Trang chủ | Tổng số phòng, hóa đơn, hợp đồng đang hiệu lực |
| Phòng trọ | Thêm / sửa / xóa phòng, giá thuê, trạng thái (Trống, Đã thuê, Đang sửa chữa) |
| Khách thuê | Quản lý thông tin khách, kiểm tra CMND/CCCD và số điện thoại |
| Hợp đồng | Tạo, sửa, gia hạn hợp đồng. Một phòng chỉ có một hợp đồng hiệu lực; trạng thái phòng tự cập nhật |
| Dịch vụ | Bảng giá điện, nước, internet… |
| Hóa đơn / Chi tiết hóa đơn | Lập hóa đơn theo hợp đồng (phòng tự lấy theo hợp đồng), thêm dịch vụ sử dụng |
| Thanh toán | Ghi nhận thanh toán, tự cập nhật trạng thái hóa đơn |
| Thống kê | Lọc hóa đơn theo ngày / trạng thái; tổng phải thu, đã thu, còn nợ; xuất CSV |
| Quản lý tài khoản | Thêm, sửa, đặt lại mật khẩu, khóa / mở khóa, xóa tài khoản (chỉ Admin) |
| Đổi mật khẩu | Mọi người dùng tự đổi mật khẩu của mình (nút trên thanh tiêu đề) |

### Phân quyền

| Chức năng | Admin | Quản lý | Nhân viên |
|---|:-:|:-:|:-:|
| Phòng trọ (xem), Khách thuê, Hợp đồng, Hóa đơn, Chi tiết, Thanh toán — xem, thêm, sửa | ✓ | ✓ | ✓ |
| Dịch vụ, Thống kê | ✓ | ✓ | |
| Thêm / sửa / xóa phòng trọ | ✓ | ✓ | |
| Nút Xóa ở mọi màn hình | ✓ | ✓ | |
| Quản lý tài khoản | ✓ | | |

Bảng quyền nằm trong `PhanQuyen.cs` (`BangQuyen`), có thể chỉnh tại đó.

### Bảo mật

- Mật khẩu lưu dạng băm **BCrypt** (có salt). Database cũ còn mật khẩu dạng chữ thường sẽ được tự động mã hóa ở lần đăng nhập thành công đầu tiên.
- Mọi câu lệnh SQL đều dùng tham số (không bị SQL injection).
- Không thể tự khóa / tự xóa / tự hạ quyền tài khoản đang đăng nhập; luôn còn ít nhất một Admin hoạt động.

## Yêu cầu

- Windows, Visual Studio 2019 trở lên với workload **.NET desktop development** (.NET Framework 4.7.2)
- SQL Server (Express / Developer / LocalDB đều được)

## Cài đặt

1. **Tạo database**: mở `db/db/QuanLyNhaTro.sql` bằng SQL Server Management Studio rồi chạy (Execute). Script tự tạo database `QuanLyNhaTro`.
   Nếu dùng dòng lệnh, **bắt buộc** có `-f 65001` để tiếng Việt không bị lỗi:
   ```
   sqlcmd -S .\SQLEXPRESS -E -f 65001 -i db\db\QuanLyNhaTro.sql
   ```
2. **Sửa chuỗi kết nối** trong `PMQLNhaTro/PMQLNhaTro/PMQLNhaTro/App.config` cho đúng SQL Server của bạn, ví dụ:
   ```xml
   connectionString="Server=.\SQLEXPRESS;Database=QuanLyNhaTro;Trusted_Connection=True;"
   ```
   (`Server=.` cho bản mặc định, `Server=(localdb)\MSSQLLocalDB` cho LocalDB.)
3. Mở `PMQLNhaTro/PMQLNhaTro/PMQLNhaTro.sln` bằng Visual Studio, nhấn **F5**. Các gói NuGet được tải tự động khi build.

### Tài khoản mẫu

| Tên đăng nhập | Vai trò | Mật khẩu |
|---|---|---|
| admin | Admin | 123456 |
| quanly01 | Quản lý | 123456 |
| nhanvien01, nhanvien02 | Nhân viên | 123456 |

> **Đổi mật khẩu các tài khoản mẫu ngay sau khi cài đặt** (nút *🔑 Đổi mật khẩu*, hoặc Admin đặt lại trong *Quản lý tài khoản*).

## Kiểm thử

Bộ kiểm thử tích hợp (86 trường hợp) mở các màn hình thật của ứng dụng, điền form, bấm nút và kiểm tra dữ liệu trong database. Nó dùng database riêng `QuanLyNhaTro_Test` trên LocalDB, **không đụng tới database thật**.

```powershell
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1
# hoặc với SQL Server khác:
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1 -Server ".\SQLEXPRESS"
```

Trong lúc chạy, cửa sổ ứng dụng có thể nhấp nháy; các hộp thoại được tự động đóng.

## Cấu trúc thư mục

```
db/db/QuanLyNhaTro.sql           Script tạo database + dữ liệu mẫu (UTF-8)
PMQLNhaTro/PMQLNhaTro/
  PMQLNhaTro.sln
  PMQLNhaTro/
    DangNhap.xaml(.cs)           Đăng nhập
    MainWindow.xaml(.cs)         Khung chính, menu, phân quyền menu
    PhanQuyen.cs                 Phiên đăng nhập, bảng quyền, mã hóa mật khẩu
    QuanLyTaiKhoan.xaml(.cs)     Quản lý tài khoản (Admin)
    DoiMatKhau.xaml(.cs)         Hộp thoại đổi mật khẩu
    PhongTro, KhachThue, HopDong, DichVu, HoaDon, ChiTietHoaDon, ThanhToan, ThongKe, TrangChu
tests/
  run-tests.ps1                  Build + tạo DB kiểm thử + chạy kiểm thử
  Harness.cs                     Các trường hợp kiểm thử
```

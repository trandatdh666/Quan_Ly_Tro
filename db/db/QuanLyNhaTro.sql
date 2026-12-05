-- =============================================================
-- Cơ sở dữ liệu Phần mềm Quản lý Nhà trọ
-- Chạy bằng SSMS, hoặc: sqlcmd -S .\MSSQLSERVER11111 -E -f 65001 -i QuanLyNhaTro.sql
--   (file mã hóa UTF-8: với sqlcmd BẮT BUỘC có -f 65001, nếu không tiếng Việt sẽ bị lỗi)
-- Tài khoản mẫu: admin / quanly01 / nhanvien01 / nhanvien02, mật khẩu 123456
-- (mật khẩu được tự động mã hóa BCrypt ở lần đăng nhập đầu tiên — hãy đổi ngay sau khi cài)
-- =============================================================
IF DB_ID(N'QuanLyNhaTro') IS NULL
    CREATE DATABASE [QuanLyNhaTro];
GO
USE [QuanLyNhaTro]
GO
/****** Object:  Table [dbo].[ChiTietHoaDon]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ChiTietHoaDon](
	[MaChiTiet] [int] IDENTITY(1,1) NOT NULL,
	[MaHoaDon] [int] NOT NULL,
	[MaDichVu] [int] NOT NULL,
	[SoLuong] [float] NOT NULL,
	[ThanhTien] [decimal](18, 2) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaChiTiet] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[DichVu]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[DichVu](
	[MaDichVu] [int] IDENTITY(1,1) NOT NULL,
	[TenDichVu] [nvarchar](100) NOT NULL,
	[DonGia] [decimal](18, 2) NOT NULL,
	[DonViTinh] [nvarchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[MaDichVu] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HoaDon]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HoaDon](
	[MaHoaDon] [int] IDENTITY(1,1) NOT NULL,
	[MaPhong] [int] NOT NULL,
	[MaHopDong] [int] NOT NULL,
	[NgayLap] [date] NOT NULL,
	[TongTien] [decimal](18, 2) NOT NULL,
	[TrangThaiThanhToan] [nvarchar](20) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaHoaDon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[HopDong]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[HopDong](
	[MaHopDong] [int] IDENTITY(1,1) NOT NULL,
	[MaPhong] [int] NOT NULL,
	[MaKhachThue] [int] NOT NULL,
	[NgayBatDau] [date] NOT NULL,
	[NgayKetThuc] [date] NULL,
	[TienCoc] [decimal](18, 2) NULL,
	[TrangThai] [nvarchar](20) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[MaHopDong] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[KhachThue]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[KhachThue](
	[MaKhachThue] [int] IDENTITY(1,1) NOT NULL,
	[HoTen] [nvarchar](100) NOT NULL,
	[CMND_CCCD] [nvarchar](20) NOT NULL,
	[SoDienThoai] [nvarchar](15) NULL,
	[QueQuan] [nvarchar](200) NULL,
	[NgaySinh] [date] NULL,
PRIMARY KEY CLUSTERED 
(
	[MaKhachThue] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[PhongTro]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[PhongTro](
	[MaPhong] [int] IDENTITY(1,1) NOT NULL,
	[SoPhong] [nvarchar](10) NOT NULL,
	[DienTich] [float] NOT NULL,
	[GiaThue] [decimal](18, 2) NOT NULL,
	[TrangThai] [nvarchar](20) NOT NULL,
	[MoTa] [nvarchar](500) NULL,
PRIMARY KEY CLUSTERED 
(
	[MaPhong] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[TaiKhoan]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TaiKhoan](
	[MaTaiKhoan] [int] IDENTITY(1,1) NOT NULL,
	[TenDangNhap] [nvarchar](50) NOT NULL,
	[MatKhau] [nvarchar](255) NOT NULL,
	[HoTen] [nvarchar](100) NOT NULL,
	[Email] [nvarchar](100) NULL,
	[SoDienThoai] [nvarchar](15) NULL,
	[VaiTro] [nvarchar](20) NOT NULL,
	[TrangThai] [nvarchar](20) NOT NULL,
	[NgayTao] [datetime] NULL,
	[NgayCapNhat] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[MaTaiKhoan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ThanhToan]    Script Date: 6/17/2025 9:49:16 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ThanhToan](
	[MaThanhToan] [int] IDENTITY(1,1) NOT NULL,
	[MaHoaDon] [int] NOT NULL,
	[NgayThanhToan] [date] NOT NULL,
	[SoTienThanhToan] [decimal](18, 2) NOT NULL,
	[PhuongThucThanhToan] [nvarchar](50) NOT NULL,
	[GhiChu] [nvarchar](500) NULL,
PRIMARY KEY CLUSTERED 
(
	[MaThanhToan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET IDENTITY_INSERT [dbo].[DichVu] ON 

INSERT [dbo].[DichVu] ([MaDichVu], [TenDichVu], [DonGia], [DonViTinh]) VALUES (1, N'Điện', CAST(3500.00 AS Decimal(18, 2)), N'kWh')
INSERT [dbo].[DichVu] ([MaDichVu], [TenDichVu], [DonGia], [DonViTinh]) VALUES (2, N'Nước', CAST(20000.00 AS Decimal(18, 2)), N'm3')
INSERT [dbo].[DichVu] ([MaDichVu], [TenDichVu], [DonGia], [DonViTinh]) VALUES (3, N'Internet', CAST(100000.00 AS Decimal(18, 2)), N'Tháng')
INSERT [dbo].[DichVu] ([MaDichVu], [TenDichVu], [DonGia], [DonViTinh]) VALUES (4, N'hehe', CAST(100000.00 AS Decimal(18, 2)), N'lần')
INSERT [dbo].[DichVu] ([MaDichVu], [TenDichVu], [DonGia], [DonViTinh]) VALUES (5, N'Phòng', CAST(1200000.00 AS Decimal(18, 2)), N'phòng/tháng')
SET IDENTITY_INSERT [dbo].[DichVu] OFF
GO
SET IDENTITY_INSERT [dbo].[KhachThue] ON 

INSERT [dbo].[KhachThue] ([MaKhachThue], [HoTen], [CMND_CCCD], [SoDienThoai], [QueQuan], [NgaySinh]) VALUES (4, N'cdf', N'123456789', N'0919449933', N'ca mau', CAST(N'1998-05-20' AS Date))
SET IDENTITY_INSERT [dbo].[KhachThue] OFF
GO
SET IDENTITY_INSERT [dbo].[PhongTro] ON 

INSERT [dbo].[PhongTro] ([MaPhong], [SoPhong], [DienTich], [GiaThue], [TrangThai], [MoTa]) VALUES (5, N'01', 1, CAST(123456.00 AS Decimal(18, 2)), N'Trống', N'1233456')
SET IDENTITY_INSERT [dbo].[PhongTro] OFF
GO
SET IDENTITY_INSERT [dbo].[TaiKhoan] ON 

INSERT [dbo].[TaiKhoan] ([MaTaiKhoan], [TenDangNhap], [MatKhau], [HoTen], [Email], [SoDienThoai], [VaiTro], [TrangThai], [NgayTao], [NgayCapNhat]) VALUES (1, N'admin', N'123456', N'Quản trị viên', N'admin@nhatro.com', N'0901234567', N'Admin', N'Hoạt động', CAST(N'2025-06-17T09:14:09.090' AS DateTime), CAST(N'2025-06-17T09:14:09.090' AS DateTime))
INSERT [dbo].[TaiKhoan] ([MaTaiKhoan], [TenDangNhap], [MatKhau], [HoTen], [Email], [SoDienThoai], [VaiTro], [TrangThai], [NgayTao], [NgayCapNhat]) VALUES (2, N'quanly01', N'123456', N'Nguyễn Văn A', N'quanly01@nhatro.com', N'0912345678', N'Quản lý', N'Hoạt động', CAST(N'2025-06-17T09:14:09.090' AS DateTime), CAST(N'2025-06-17T09:14:09.090' AS DateTime))
INSERT [dbo].[TaiKhoan] ([MaTaiKhoan], [TenDangNhap], [MatKhau], [HoTen], [Email], [SoDienThoai], [VaiTro], [TrangThai], [NgayTao], [NgayCapNhat]) VALUES (3, N'nhanvien01', N'123456', N'Trần Thị B', N'nhanvien01@nhatro.com', N'0923456789', N'Nhân viên', N'Hoạt động', CAST(N'2025-06-17T09:14:09.090' AS DateTime), CAST(N'2025-06-17T09:14:09.090' AS DateTime))
INSERT [dbo].[TaiKhoan] ([MaTaiKhoan], [TenDangNhap], [MatKhau], [HoTen], [Email], [SoDienThoai], [VaiTro], [TrangThai], [NgayTao], [NgayCapNhat]) VALUES (4, N'nhanvien02', N'123456', N'Lê Văn C', N'nhanvien02@nhatro.com', N'0934567890', N'Nhân viên', N'Hoạt động', CAST(N'2025-06-17T09:14:09.090' AS DateTime), CAST(N'2025-06-17T09:14:09.090' AS DateTime))
SET IDENTITY_INSERT [dbo].[TaiKhoan] OFF
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__KhachThu__B91373138B63E31C]    Script Date: 6/17/2025 9:49:16 PM ******/
ALTER TABLE [dbo].[KhachThue] ADD UNIQUE NONCLUSTERED 
(
	[CMND_CCCD] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ__TaiKhoan__55F68FC052D196B2]    Script Date: 6/17/2025 9:49:16 PM ******/
ALTER TABLE [dbo].[TaiKhoan] ADD UNIQUE NONCLUSTERED 
(
	[TenDangNhap] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[TaiKhoan] ADD  DEFAULT (N'Hoạt động') FOR [TrangThai]
GO
ALTER TABLE [dbo].[TaiKhoan] ADD  DEFAULT (getdate()) FOR [NgayTao]
GO
ALTER TABLE [dbo].[TaiKhoan] ADD  DEFAULT (getdate()) FOR [NgayCapNhat]
GO
ALTER TABLE [dbo].[ChiTietHoaDon]  WITH CHECK ADD FOREIGN KEY([MaDichVu])
REFERENCES [dbo].[DichVu] ([MaDichVu])
GO
ALTER TABLE [dbo].[ChiTietHoaDon]  WITH CHECK ADD FOREIGN KEY([MaHoaDon])
REFERENCES [dbo].[HoaDon] ([MaHoaDon])
GO
ALTER TABLE [dbo].[HoaDon]  WITH CHECK ADD FOREIGN KEY([MaHopDong])
REFERENCES [dbo].[HopDong] ([MaHopDong])
GO
ALTER TABLE [dbo].[HoaDon]  WITH CHECK ADD FOREIGN KEY([MaPhong])
REFERENCES [dbo].[PhongTro] ([MaPhong])
GO
ALTER TABLE [dbo].[HopDong]  WITH CHECK ADD FOREIGN KEY([MaKhachThue])
REFERENCES [dbo].[KhachThue] ([MaKhachThue])
GO
ALTER TABLE [dbo].[HopDong]  WITH CHECK ADD FOREIGN KEY([MaPhong])
REFERENCES [dbo].[PhongTro] ([MaPhong])
GO
ALTER TABLE [dbo].[ThanhToan]  WITH CHECK ADD FOREIGN KEY([MaHoaDon])
REFERENCES [dbo].[HoaDon] ([MaHoaDon])
GO
ALTER TABLE [dbo].[HoaDon]  WITH CHECK ADD CHECK  (([TrangThaiThanhToan]=N'Chưa thanh toán' OR [TrangThaiThanhToan]=N'Đã thanh toán'))
GO
ALTER TABLE [dbo].[HopDong]  WITH CHECK ADD CHECK  (([TrangThai]=N'Hết hiệu lực' OR [TrangThai]=N'Đang hiệu lực'))
GO
ALTER TABLE [dbo].[PhongTro]  WITH CHECK ADD CHECK  (([TrangThai]=N'Đang sửa chữa' OR [TrangThai]=N'Đã thuê' OR [TrangThai]=N'Trống'))
GO
ALTER TABLE [dbo].[TaiKhoan]  WITH CHECK ADD CHECK  (([TrangThai]=N'Khóa' OR [TrangThai]=N'Hoạt động'))
GO
ALTER TABLE [dbo].[TaiKhoan]  WITH CHECK ADD CHECK  (([VaiTro]=N'Nhân viên' OR [VaiTro]=N'Quản lý' OR [VaiTro]=N'Admin'))
GO
ALTER TABLE [dbo].[ThanhToan]  WITH CHECK ADD CHECK  (([PhuongThucThanhToan]=N'Thẻ ngân hàng' OR [PhuongThucThanhToan]=N'Chuyển khoản' OR [PhuongThucThanhToan]=N'Tiền mặt'))
GO

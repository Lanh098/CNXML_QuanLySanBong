# Ứng dụng Công nghệ XML Quản lý Sân Bóng Đá (C# WPF — .NET Framework 4.8)

Đồ án cuối kỳ học phần **Công nghệ XML** — Trường Đại học Sư phạm Kỹ thuật, Đại học Đà Nẵng.

| Thông tin | Chi tiết |
| --- | --- |
| **Đề tài** | Ứng dụng Công nghệ XML Quản lý sân bóng đá |
| **Môn học / Mã LHP** | Công nghệ XML — `126CNX03` |
| **Nhóm thực hiện** | **Nhóm 4** |
| **Thành viên 1** | Bùi Tá Lanh — MSSV: `2415053122123` *(Nhóm trưởng – 50%)* |
| **Thành viên 2** | Ngô Võ Quý — MSSV: `2415053122236` *(Thành viên – 50%)* |
| **Giảng viên hướng dẫn** | ThS. Ngô Lê Quân |
| **Nền tảng** | C# WPF (.NET Framework 4.8 — 0 gói NuGet ngoài) + Microsoft SQL Server 2022 |

---

## 1. Cấu trúc Repository

```text
CNXML_QuanLySanBong/
├── Database/
│   └── QuanLySanBong.sql             # Script tạo CSDL, 7 bảng, Index, 5 Stored Procedure & dữ liệu mẫu
├── QuanLySanBongWpf/                 # Mã nguồn Visual Studio C# WPF (.NET Framework 4.8)
│   ├── QuanLySanBongWpf.sln
│   ├── QuanLySanBongWpf.csproj
│   ├── App.config                    # Chuỗi kết nối SQL Server (hỗ trợ tự động dò instance cục bộ)
│   ├── Themes/                       # LightTheme, DarkTheme, Icons vector, Styles
│   ├── Controls/                     # ToastNotification, BarChartControl, DonutChartControl
│   ├── Views/                        # LoginWindow, MainWindow & 6 màn hình vận hành / XML Studio
│   ├── Models/                       # 7 lớp thực thể + DTO biểu đồ/đồng bộ
│   ├── DataAccess/                   # 9 lớp ADO.NET tham số hóa & SqlTransaction
│   ├── Business/                     # SQL↔XML, FOR XML AUTO, DOM/XPath, XSD/DTD, XSLT, LINQ, RSS
│   ├── Utilities/                    # AppPaths, AppEvents, SecurityHelper, ThemeManager, Highlighter
│   ├── XML/                          # 7 tệp XML bảng SQL + SanBong_Loi.xml + SanBong_Dtd.xml
│   ├── XSD/                          # 7 lược đồ XSD + SanBong.dtd
│   └── XSLT/                         # 4 mẫu XSLT chuyển đổi sang HTML5
├── XML_XSD_XSLT/                     # Bộ tập trung XML, XSD, DTD, XSLT và 4 tệp HTML5 đã xuất sẵn
├── TaiKhoanDemo.txt                  # Tài khoản đăng nhập demo & hướng dẫn kiểm thử nhanh
└── README.md                         # Tài liệu tổng quan & hướng dẫn cài đặt
```

---

## 2. Trọng tâm Công nghệ XML đã triển khai

1. **Thanh trạng thái XML sống trên Topbar:** Đối chiếu trực tiếp 7/7 bảng SQL Server ↔ XML (6/6 với Quản lý / Nhân viên) và trạng thái hợp lệ XSD, kèm nút đồng bộ thủ công `Đồng bộ SQL → XML` (không tự ghi đè thử nghiệm DOM/XSD).
2. **XML Studio — Tab 1 (`SQL ↔ XML` & `FOR XML AUTO`):**
   - Xuất SQL → XML bằng cả 2 kỹ thuật giáo trình: ADO.NET `DataSet.WriteXml` (kèm `WriteXmlSchema`) và truy vấn trực tiếp SQL **`FOR XML AUTO, ELEMENTS, ROOT('QuanLySanBong')`** đạt chuẩn XSD (0 lỗi).
   - Nhập XML → SQL luôn kiểm định XSD trước khi mở `SqlTransaction`, thực hiện Upsert/Bỏ qua theo khóa chính và Rollback tự động khi lỗi.
   - Phân quyền 3 cấp (`Admin` / `Quản lý` / `Nhân viên`) ở cả SQL, `TaiKhoan.xsd`, tầng nghiệp vụ lẫn giao diện.
3. **XML Studio — Tab 2 (Cây DOM `XmlDocument` & `XPath`):**
   - Dựng cây DOM phân cấp bằng `TreeView`, hỗ trợ thêm/sửa/xóa nút trực tiếp trên `SanBong.xml` (`CreateElement`, `SelectSingleNode`, `RemoveChild`).
   - `XPath Playground` hỗ trợ đầy đủ cả truy vấn tập nút (`//SanBong[...]`) lẫn hàm tổng hợp vô hướng (`count(//SanBong)`, `sum(...)`) thông qua `XPathNavigator.Evaluate`.
4. **XML Studio — Tab 3 (Kiểm định 7 XSD, DTD & Live Sandbox chống XXE):**
   - Kiểm định 7/7 bảng bằng `XmlReaderSettings` (`ValidationType.Schema`) có bộ nhớ đệm `XmlSchemaSet`; bắt chính xác 5 lỗi dòng/cột trong `SanBong_Loi.xml`.
   - Kiểm định **DTD (`SanBong.dtd`)** bằng `ValidationType.DTD` kết hợp `RestrictedLocalDtdResolver` chặn truy cập file/HTTP ngoài thư mục XSD (chống XXE).
5. **XML Studio — Tab 4 (`XSLT → HTML5` toàn màn hình song song):**
   - Chuyển đổi 4 mẫu báo cáo sang HTML5 chuẩn (`<!DOCTYPE html>`, hỗ trợ in trực tiếp) bằng `XslCompiledTransform`: Danh sách sân bóng, Danh sách phiếu đặt sân, Báo cáo doanh thu và Hóa đơn thanh toán — hiển thị song song mã nguồn `.xslt` và kết quả HTML5.
6. **Thống kê đối chiếu `LINQ to XML ↔ SQL Server`:**
   - Chuyển 1 bấm giữa **LINQ to XML (`XDocument`)** và **SQL Server (Stored Procedure)** kèm biểu đồ cột & bảng số liệu chi tiết từng ngày xác nhận khớp **100%**.

---

## 3. Hướng dẫn cài đặt & chạy nhanh

1. **Khởi tạo CSDL SQL Server:** Mở `Database/QuanLySanBong.sql` trong SQL Server Management Studio (SSMS) và nhấn **Execute (F5)**.
2. **Mở và chạy ứng dụng:**
   - Mở `QuanLySanBongWpf/QuanLySanBongWpf.sln` bằng Visual Studio 2022+ (hỗ trợ .NET Framework 4.8).
   - Ứng dụng đọc chuỗi kết nối từ `App.config` và **tự động dò các SQL Server instance phổ biến** (`.\SQLEXPRESS`, `.`, `(local)`, `(localdb)\MSSQLLocalDB`) nếu máy chạy không trùng tên instance mặc định.
   - Chọn **Rebuild Solution** → nhấn **F5**.

---

## 4. Tài khoản đăng nhập demo (Phân quyền 3 cấp)

| Vai trò | Họ tên | Tên đăng nhập | Mật khẩu | Phạm vi quyền hạn |
| --- | --- | --- | --- | --- |
| **Admin** | Bùi Tá Lanh | `admin` | `admin123` | Toàn quyền hệ thống (gồm Tab Tài khoản & 7/7 bảng XML kể cả `TaiKhoan.xml`) |
| **Quản lý** | Ngô Võ Quý | `quanly01` | `123456` | Toàn quyền vận hành, Danh mục (Sân/Khách/Dịch vụ), Thống kê LINQ & XML Studio 6 bảng nghiệp vụ (khóa `TaiKhoan`) |
| **Nhân viên** | Lê Văn Hùng | `nhanvien01` | `123456` | Đặt sân, POS, Thêm/Sửa khách hàng; Chỉ xem Sân/Dịch vụ; Ẩn Tài khoản & Thống kê doanh thu; XML Studio chỉ đọc/kiểm định (khóa `TaiKhoan`, Nhập SQL, DOM CRUD) |
| **Nhân viên** | Phạm Quốc Bảo | `nhanvien02` | `123456` | Giống `nhanvien01` |

---

## 5. Kết quả kiểm thử

- Biên dịch **Debug & Release:** `0 lỗi, 0 cảnh báo`.
- Bộ kiểm thử tự động toàn hệ thống: **22/22 PASS, 0 FAIL** (xem nhanh danh sách tài khoản kiểm thử tại [TaiKhoanDemo.txt](TaiKhoanDemo.txt)).

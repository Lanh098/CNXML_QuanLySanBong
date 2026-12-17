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
├── MinhChung/
│   ├── SoDo/                         # 5 sơ đồ BFD, DFD 0, DFD 1, ERD, Database Diagram (PNG & SVG)
│   ├── GiaoDien/                     # Ảnh chụp giao diện WPF thực tế (Sáng & Tối)
│   └── KiemThu/                      # Ảnh kiểm thử XML/XSD/DTD/XSLT/LINQ + Nhật ký 22/22 PASS
└── TaiLieu/
    ├── HuongDanSuDung.docx           # Hướng dẫn cài đặt và kiểm thử chi tiết
    └── TaiKhoanDemo.txt              # Danh sách tài khoản đăng nhập demo
```

---

## 2. Trọng tâm Công nghệ XML đã triển khai

1. **Thanh trạng thái XML sống trên Topbar:** Đối chiếu trực tiếp 7/7 bảng SQL Server ↔ XML và trạng thái hợp lệ XSD; hỗ trợ bật/tắt `Tự đồng bộ XML` (mặc định tắt để giữ thử nghiệm DOM/XSD), nút đồng bộ nhanh `SQL → XML` và chuyển giao diện **Sáng / Tối** tức thì.
2. **XML Studio — Tab 1 (`SQL Server ↔ XML` & `FOR XML AUTO`):**
   - Xuất SQL → XML bằng cả 2 kỹ thuật giáo trình: ADO.NET `DataSet.WriteXml` (kèm `WriteXmlSchema`) và truy vấn trực tiếp SQL **`FOR XML AUTO, ELEMENTS, ROOT('QuanLySanBong')`** đạt chuẩn XSD (0 lỗi).
   - Nhập XML → SQL luôn kiểm định XSD trước khi mở `SqlTransaction`, thực hiện Upsert/Bỏ qua theo khóa chính và Rollback tự động khi lỗi.
   - Khóa phân quyền bảng `TaiKhoan` đối với vai trò `Nhân viên` ở cả UI lẫn tầng nghiệp vụ.
3. **XML Studio — Tab 2 (Cây DOM `XmlDocument` & `XPath Playground`):**
   - Dựng cây DOM phân cấp bằng `TreeView`, hỗ trợ thêm/sửa/xóa nút trực tiếp trên `SanBong.xml` (`CreateElement`, `SelectSingleNode`, `RemoveChild`).
   - `XPath Playground` hỗ trợ đầy đủ cả truy vấn tập nút (`//SanBong[...]`) lẫn hàm tổng hợp vô hướng (`count(//SanBong)`, `sum(...)`) thông qua `XPathNavigator.Evaluate`.
4. **XML Studio — Tab 3 (Kiểm định 7 XSD, DTD & Live Sandbox chống XXE):**
   - Kiểm định 7/7 bảng bằng `XmlReaderSettings` (`ValidationType.Schema`) có bộ nhớ đệm `XmlSchemaSet`; bắt chính xác 5 lỗi dòng/cột trong `SanBong_Loi.xml`.
   - Kiểm định **DTD (`SanBong.dtd`)** bằng `ValidationType.DTD` kết hợp `RestrictedLocalDtdResolver` chặn truy cập file/HTTP ngoài thư mục XSD (chống XXE).
5. **XML Studio — Tab 4 (`XSLT → HTML5` & `RSS 2.0`):**
   - Chuyển đổi 4 mẫu báo cáo sang HTML5 chuẩn (`<!DOCTYPE html>`, hỗ trợ in trực tiếp) bằng `XslCompiledTransform`: Danh sách sân bóng, Danh sách phiếu đặt sân, Hóa đơn thanh toán (`HD-6`) và Báo cáo doanh thu.
   - Đọc tin thể thao **RSS 2.0** trực tiếp từ VnExpress (timeout 15s, kiểm tra URL HTTP/HTTPS an toàn, công tắc xem mã `<rss>` gốc).
6. **Thống kê trực quan `LINQ to XML ↔ SQL Server`:**
   - Biểu đồ cột & biểu đồ Donut tự vẽ vector thuần; chuyển 1 bấm giữa **LINQ to XML (`XDocument`)** và **SQL Server (Stored Procedure)** xác nhận khớp **100% (`7.320.000 đ` / 10 hóa đơn)**.

---

## 3. Hướng dẫn cài đặt & chạy nhanh

1. **Khởi tạo CSDL SQL Server:** Mở `Database/QuanLySanBong.sql` trong SQL Server Management Studio (SSMS) và nhấn **Execute (F5)**.
2. **Mở và chạy ứng dụng:**
   - Mở `QuanLySanBongWpf/QuanLySanBongWpf.sln` bằng Visual Studio 2022+ (hỗ trợ .NET Framework 4.8).
   - Ứng dụng đọc chuỗi kết nối từ `App.config` và **tự động dò các SQL Server instance phổ biến** (`.\SQLEXPRESS`, `.`, `(local)`, `(localdb)\MSSQLLocalDB`) nếu máy chạy không trùng tên instance mặc định.
   - Chọn **Rebuild Solution** → nhấn **F5**.

---

## 4. Tài khoản đăng nhập demo

| Vai trò | Họ tên | Tên đăng nhập | Mật khẩu | Phạm vi quyền hạn |
| --- | --- | --- | --- | --- |
| Quản lý | Bùi Tá Lanh | `admin` | `admin123` | Toàn quyền (gồm Tab Tài khoản & toàn bộ XML Studio) |
| Quản lý | Ngô Võ Quý | `quanly01` | `123456` | Toàn quyền |
| Nhân viên | Lê Văn Hùng | `nhanvien01` | `123456` | Tự động ẩn Tab Tài khoản & khóa bảng `TaiKhoan` trong XML Studio |
| Nhân viên | Phạm Quốc Bảo | `nhanvien02` | `123456` | Tự động ẩn Tab Tài khoản & khóa bảng `TaiKhoan` trong XML Studio |

---

## 5. Kết quả kiểm thử

- Biên dịch **Debug & Release:** `0 lỗi, 0 cảnh báo`.
- Bộ kiểm thử tự động toàn hệ thống ([KetQuaKiemThu_TuDong_WPF.txt](MinhChung/KiemThu/KetQuaKiemThu_TuDong_WPF.txt)): **22/22 PASS, 0 FAIL**.

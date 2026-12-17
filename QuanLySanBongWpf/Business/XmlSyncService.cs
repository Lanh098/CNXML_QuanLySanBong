using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class XmlSyncResult
    {
        public string TableName { get; set; }
        public string FilePath { get; set; }
        public int InsertedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
        public int ExportedCount { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    public class XmlSyncService
    {
        public static readonly string[] DanhSachBang =
        {
            "TaiKhoan", "SanBong", "KhachHang", "DichVu", "PhieuDatSan", "ChiTietDichVu", "HoaDon"
        };

        private readonly XsdValidationService _xsdService = new XsdValidationService();

        public static bool CanAccessTable(string tableName)
        {
            if (string.Equals(tableName, "TaiKhoan", StringComparison.OrdinalIgnoreCase) &&
                SessionContext.CurrentUser != null && !SessionContext.CanAccessTaiKhoanXml)
                return false;
            return true;
        }

        private static void EnsureTableAccess(string tableName)
        {
            if (!CanAccessTable(tableName))
                throw new UnauthorizedAccessException("Chỉ tài khoản vai trò 'Admin' mới được phép truy cập hoặc đồng bộ bảng TaiKhoan.");
        }

        /// <summary>
        /// Xuất 1 bảng SQL Server sang XML chuẩn UTF-8 bằng ADO.NET DataSet.WriteXml.
        /// </summary>
        public XmlSyncResult XuatBangSangXml(string tableName, bool xuatKemSchema = false)
        {
            if (!DanhSachBang.Contains(tableName))
                throw new ArgumentException("Tên bảng không hợp lệ: " + tableName);
            EnsureTableAccess(tableName);

            AppPaths.EnsureDirectories();
            string xmlPath = AppPaths.GetXmlPath(tableName);

            var ds = new DataSet("QuanLySanBong");
            var dt = new DataTable(tableName);

            using (var conn = DbHelper.GetConnection())
            using (var adapter = new SqlDataAdapter($"SELECT * FROM dbo.[{tableName}]", conn))
            {
                adapter.Fill(dt);
            }

            foreach (DataColumn col in dt.Columns)
            {
                if (col.DataType == typeof(DateTime)) col.DateTimeMode = DataSetDateTime.Unspecified;
            }
            ds.Tables.Add(dt);

            var writerSettings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true,
                IndentChars = "  ",
                OmitXmlDeclaration = false
            };

            using (var writer = XmlWriter.Create(xmlPath, writerSettings))
            {
                ds.WriteXml(writer, XmlWriteMode.IgnoreSchema);
            }

            if (xuatKemSchema)
            {
                ds.WriteXmlSchema(Path.Combine(AppPaths.XmlFolder, tableName + "_AutoSchema.xsd"));
            }

            return new XmlSyncResult
            {
                TableName = tableName,
                FilePath = xmlPath,
                ExportedCount = dt.Rows.Count,
                Success = true,
                Message = $"Đã xuất {dt.Rows.Count} bản ghi bảng '{tableName}' sang '{Path.GetFileName(xmlPath)}' (DataSet.WriteXml)."
            };
        }

        /// <summary>
        /// Xuất trực tiếp bằng SQL Server FOR XML AUTO, ELEMENTS, ROOT('QuanLySanBong') (Bài 4a).
        /// Sử dụng alias bỏ tiền tố dbo. để thẻ phần tử là <SanBong>, tương thích 100% lược đồ XSD.
        /// </summary>
        public XmlSyncResult XuatBangForXmlAuto(string tableName, bool overwriteActive = false)
        {
            if (!DanhSachBang.Contains(tableName))
                throw new ArgumentException("Tên bảng không hợp lệ: " + tableName);
            EnsureTableAccess(tableName);

            AppPaths.EnsureDirectories();
            string fileName = overwriteActive ? tableName + ".xml" : tableName + "_ForXml.xml";
            string xmlPath = Path.Combine(AppPaths.XmlFolder, fileName);

            string sql = $"SELECT * FROM dbo.[{tableName}] AS [{tableName}] FOR XML AUTO, ELEMENTS, ROOT('QuanLySanBong')";
            XDocument doc;
            using (var conn = DbHelper.GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                using (XmlReader reader = cmd.ExecuteXmlReader())
                {
                    doc = XDocument.Load(reader);
                }
            }

            doc.Declaration = new XDeclaration("1.0", "utf-8", null);
            var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, IndentChars = "  " };
            using (var writer = XmlWriter.Create(xmlPath, settings))
            {
                doc.Save(writer);
            }

            int count = doc.Root != null ? doc.Root.Elements(tableName).Count() : 0;
            return new XmlSyncResult
            {
                TableName = tableName,
                FilePath = xmlPath,
                ExportedCount = count,
                Success = true,
                Message = $"Đã xuất {count} bản ghi '{tableName}' bằng SQL FOR XML AUTO, ELEMENTS → '{fileName}'."
            };
        }

        public List<XmlSyncResult> XuatTatCaBangSangXml(bool xuatKemSchema = false)
        {
            var results = new List<XmlSyncResult>();
            foreach (string tbl in DanhSachBang)
            {
                if (!CanAccessTable(tbl)) continue;
                results.Add(XuatBangSangXml(tbl, xuatKemSchema));
            }
            return results;
        }

        /// <summary>
        /// Đối chiếu trực tiếp trạng thái 7 bảng: Số dòng SQL vs Số node XML vs Kết quả xác thực XSD.
        /// </summary>
        public List<XmlTableSyncInfo> LayTrangThaiDongBoTatCaBang()
        {
            var list = new List<XmlTableSyncInfo>();
            foreach (string tbl in DanhSachBang)
            {
                int sqlCount = Convert.ToInt32(DbHelper.ExecuteScalar($"SELECT COUNT(*) FROM dbo.[{tbl}]"));
                string xmlPath = AppPaths.GetXmlPath(tbl);
                string xsdPath = AppPaths.GetXsdPath(tbl);

                bool exists = File.Exists(xmlPath);
                int xmlCount = 0;
                bool xsdValid = false;
                int xsdErrors = 0;

                if (exists)
                {
                    try
                    {
                        var xdoc = XDocument.Load(xmlPath);
                        xmlCount = xdoc.Root != null ? xdoc.Root.Elements(tbl).Count() : 0;
                    }
                    catch { xmlCount = -1; }

                    XsdValidationResult vr = _xsdService.KiemTraHopLe(xmlPath, xsdPath);
                    xsdValid = vr.IsValid;
                    xsdErrors = vr.Errors.Count;
                }

                list.Add(new XmlTableSyncInfo
                {
                    TableName = tbl,
                    SqlRowCount = sqlCount,
                    XmlNodeCount = xmlCount,
                    XmlExists = exists,
                    XsdValid = xsdValid,
                    XsdErrorCount = xsdErrors
                });
            }
            return list;
        }

        /// <summary>
        /// Nhập XML vào SQL Server có kiểm tra XSD bắt buộc, Upsert theo khóa chính trong SqlTransaction và Rollback khi lỗi.
        /// </summary>
        public XmlSyncResult NhapXmlVaoSql(string tableName, string xmlFilePath, bool capNhatNeuTrung = true)
        {
            if (!DanhSachBang.Contains(tableName))
                throw new ArgumentException("Tên bảng không hợp lệ: " + tableName);
            if (SessionContext.CurrentUser != null && !SessionContext.CanImportXmlToSql)
                throw new UnauthorizedAccessException("Chỉ tài khoản 'Admin' hoặc 'Quản lý' mới được phép nhập XML vào SQL Server.");
            EnsureTableAccess(tableName);

            var result = new XmlSyncResult { TableName = tableName, FilePath = xmlFilePath, Success = false };

            XsdValidationResult xsdCheck = _xsdService.KiemTraHopLe(xmlFilePath, AppPaths.GetXsdPath(tableName));
            if (!xsdCheck.IsValid)
            {
                result.Message = "Từ chối nhập SQL vì XML không hợp lệ theo XSD:\n" + string.Join("\n", xsdCheck.Errors.Take(5));
                return result;
            }

            XDocument doc = XDocument.Load(xmlFilePath);
            List<XElement> rows = doc.Root != null ? doc.Root.Elements(tableName).ToList() : new List<XElement>();

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (XElement row in rows) UpsertRow(conn, tran, tableName, row, capNhatNeuTrung, result);
                        tran.Commit();
                        result.Success = true;
                        result.Message = $"Đồng bộ '{tableName}' thành công: Thêm {result.InsertedCount}, Cập nhật {result.UpdatedCount}, Bỏ qua {result.SkippedCount}.";
                    }
                    catch (Exception ex)
                    {
                        DbHelper.SafeRollback(tran);
                        result.Success = false;
                        result.InsertedCount = 0;
                        result.UpdatedCount = 0;
                        result.Message = $"Đã Rollback toàn bộ giao dịch bảng '{tableName}' do lỗi: {ex.Message}";
                    }
                }
            }
            return result;
        }

        private void UpsertRow(SqlConnection conn, SqlTransaction tran, string tableName, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            switch (tableName)
            {
                case "TaiKhoan": UpsertTaiKhoan(conn, tran, row, updateOnExists, stats); break;
                case "SanBong": UpsertSanBong(conn, tran, row, updateOnExists, stats); break;
                case "KhachHang": UpsertKhachHang(conn, tran, row, updateOnExists, stats); break;
                case "DichVu": UpsertDichVu(conn, tran, row, updateOnExists, stats); break;
                case "PhieuDatSan": UpsertPhieuDatSan(conn, tran, row, updateOnExists, stats); break;
                case "ChiTietDichVu": UpsertChiTietDichVu(conn, tran, row, updateOnExists, stats); break;
                case "HoaDon": UpsertHoaDon(conn, tran, row, updateOnExists, stats); break;
            }
        }

        private static bool RecordExists(SqlConnection conn, SqlTransaction tran, string table, string pkCol, int id)
        {
            using (var cmd = new SqlCommand($"SELECT COUNT(*) FROM dbo.[{table}] WHERE [{pkCol}] = @Id", conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static string GetStr(XElement row, string name) => row.Element(name)?.Value?.Trim();
        private static object GetNullableStr(XElement row, string name) { string v = GetStr(row, name); return string.IsNullOrWhiteSpace(v) ? (object)DBNull.Value : v; }
        private static int GetInt(XElement row, string name) => int.Parse(GetStr(row, name), CultureInfo.InvariantCulture);
        private static decimal GetDec(XElement row, string name) => decimal.Parse(GetStr(row, name), CultureInfo.InvariantCulture);
        private static DateTime GetDate(XElement row, string name) => XmlConvert.ToDateTime(GetStr(row, name), XmlDateTimeSerializationMode.Unspecified);

        private void UpsertTaiKhoan(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaTaiKhoan");
            bool exists = RecordExists(conn, tran, "TaiKhoan", "MaTaiKhoan", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.TaiKhoan SET TenDangNhap=@U, MatKhau=@H, HoTen=@N, SoDienThoai=@P, Email=@E, VaiTro=@V, TrangThai=@T WHERE MaTaiKhoan=@Id"
                : "SET IDENTITY_INSERT dbo.TaiKhoan ON; INSERT INTO dbo.TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhau, HoTen, SoDienThoai, Email, VaiTro, TrangThai) VALUES (@Id, @U, @H, @N, @P, @E, @V, @T); SET IDENTITY_INSERT dbo.TaiKhoan OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@U", GetStr(row, "TenDangNhap"));
                cmd.Parameters.AddWithValue("@H", GetStr(row, "MatKhau")); cmd.Parameters.AddWithValue("@N", GetStr(row, "HoTen"));
                cmd.Parameters.AddWithValue("@P", GetNullableStr(row, "SoDienThoai")); cmd.Parameters.AddWithValue("@E", GetNullableStr(row, "Email"));
                cmd.Parameters.AddWithValue("@V", GetStr(row, "VaiTro")); cmd.Parameters.AddWithValue("@T", GetStr(row, "TrangThai"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertSanBong(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaSan");
            bool exists = RecordExists(conn, tran, "SanBong", "MaSan", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.SanBong SET TenSan=@T, LoaiSan=@L, DonGiaTheoGio=@G, TrangThai=@S, GhiChu=@C WHERE MaSan=@Id"
                : "SET IDENTITY_INSERT dbo.SanBong ON; INSERT INTO dbo.SanBong (MaSan, TenSan, LoaiSan, DonGiaTheoGio, TrangThai, GhiChu) VALUES (@Id, @T, @L, @G, @S, @C); SET IDENTITY_INSERT dbo.SanBong OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@T", GetStr(row, "TenSan"));
                cmd.Parameters.AddWithValue("@L", GetStr(row, "LoaiSan")); cmd.Parameters.AddWithValue("@G", GetDec(row, "DonGiaTheoGio"));
                cmd.Parameters.AddWithValue("@S", GetStr(row, "TrangThai")); cmd.Parameters.AddWithValue("@C", GetNullableStr(row, "GhiChu"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertKhachHang(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaKhachHang");
            bool exists = RecordExists(conn, tran, "KhachHang", "MaKhachHang", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.KhachHang SET HoTen=@N, SoDienThoai=@P, Email=@E, DiaChi=@D, NgayTao=@NT WHERE MaKhachHang=@Id"
                : "SET IDENTITY_INSERT dbo.KhachHang ON; INSERT INTO dbo.KhachHang (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi, NgayTao) VALUES (@Id, @N, @P, @E, @D, @NT); SET IDENTITY_INSERT dbo.KhachHang OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@N", GetStr(row, "HoTen"));
                cmd.Parameters.AddWithValue("@P", GetStr(row, "SoDienThoai")); cmd.Parameters.AddWithValue("@E", GetNullableStr(row, "Email"));
                cmd.Parameters.AddWithValue("@D", GetNullableStr(row, "DiaChi")); cmd.Parameters.AddWithValue("@NT", GetDate(row, "NgayTao"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertDichVu(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaDichVu");
            bool exists = RecordExists(conn, tran, "DichVu", "MaDichVu", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.DichVu SET TenDichVu=@T, DonViTinh=@D, DonGia=@G, SoLuongTon=@S, TrangThai=@TT WHERE MaDichVu=@Id"
                : "SET IDENTITY_INSERT dbo.DichVu ON; INSERT INTO dbo.DichVu (MaDichVu, TenDichVu, DonViTinh, DonGia, SoLuongTon, TrangThai) VALUES (@Id, @T, @D, @G, @S, @TT); SET IDENTITY_INSERT dbo.DichVu OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@T", GetStr(row, "TenDichVu"));
                cmd.Parameters.AddWithValue("@D", GetStr(row, "DonViTinh")); cmd.Parameters.AddWithValue("@G", GetDec(row, "DonGia"));
                cmd.Parameters.AddWithValue("@S", GetInt(row, "SoLuongTon")); cmd.Parameters.AddWithValue("@TT", GetStr(row, "TrangThai"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertPhieuDatSan(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaDatSan");
            bool exists = RecordExists(conn, tran, "PhieuDatSan", "MaDatSan", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.PhieuDatSan SET MaKhachHang=@KH, MaSan=@S, MaTaiKhoan=@TK, ThoiGianBatDau=@BD, ThoiGianKetThuc=@KT, NgayDat=@ND, DonGiaApDung=@DG, TienSan=@TS, TrangThai=@TT, GhiChu=@GC WHERE MaDatSan=@Id"
                : "SET IDENTITY_INSERT dbo.PhieuDatSan ON; INSERT INTO dbo.PhieuDatSan (MaDatSan, MaKhachHang, MaSan, MaTaiKhoan, ThoiGianBatDau, ThoiGianKetThuc, NgayDat, DonGiaApDung, TienSan, TrangThai, GhiChu) VALUES (@Id, @KH, @S, @TK, @BD, @KT, @ND, @DG, @TS, @TT, @GC); SET IDENTITY_INSERT dbo.PhieuDatSan OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@KH", GetInt(row, "MaKhachHang"));
                cmd.Parameters.AddWithValue("@S", GetInt(row, "MaSan")); cmd.Parameters.AddWithValue("@TK", GetInt(row, "MaTaiKhoan"));
                cmd.Parameters.AddWithValue("@BD", GetDate(row, "ThoiGianBatDau")); cmd.Parameters.AddWithValue("@KT", GetDate(row, "ThoiGianKetThuc"));
                cmd.Parameters.AddWithValue("@ND", GetDate(row, "NgayDat")); cmd.Parameters.AddWithValue("@DG", GetDec(row, "DonGiaApDung"));
                cmd.Parameters.AddWithValue("@TS", GetDec(row, "TienSan")); cmd.Parameters.AddWithValue("@TT", GetStr(row, "TrangThai"));
                cmd.Parameters.AddWithValue("@GC", GetNullableStr(row, "GhiChu"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertChiTietDichVu(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaChiTietDichVu");
            bool exists = RecordExists(conn, tran, "ChiTietDichVu", "MaChiTietDichVu", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.ChiTietDichVu SET MaDatSan=@DS, MaDichVu=@DV, SoLuong=@SL, DonGiaApDung=@DG, ThanhTien=@TT WHERE MaChiTietDichVu=@Id"
                : "SET IDENTITY_INSERT dbo.ChiTietDichVu ON; INSERT INTO dbo.ChiTietDichVu (MaChiTietDichVu, MaDatSan, MaDichVu, SoLuong, DonGiaApDung, ThanhTien) VALUES (@Id, @DS, @DV, @SL, @DG, @TT); SET IDENTITY_INSERT dbo.ChiTietDichVu OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@DS", GetInt(row, "MaDatSan"));
                cmd.Parameters.AddWithValue("@DV", GetInt(row, "MaDichVu")); cmd.Parameters.AddWithValue("@SL", GetInt(row, "SoLuong"));
                cmd.Parameters.AddWithValue("@DG", GetDec(row, "DonGiaApDung")); cmd.Parameters.AddWithValue("@TT", GetDec(row, "ThanhTien"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }

        private void UpsertHoaDon(SqlConnection conn, SqlTransaction tran, XElement row, bool updateOnExists, XmlSyncResult stats)
        {
            int id = GetInt(row, "MaHoaDon");
            bool exists = RecordExists(conn, tran, "HoaDon", "MaHoaDon", id);
            if (exists && !updateOnExists) { stats.SkippedCount++; return; }
            string sql = exists
                ? "UPDATE dbo.HoaDon SET MaDatSan=@DS, MaTaiKhoan=@TK, NgayLap=@NL, TienSan=@TS, TienDichVu=@TDV, GiamGia=@GG, TongTien=@Tong, PhuongThucThanhToan=@PTTT, TrangThaiThanhToan=@TT WHERE MaHoaDon=@Id"
                : "SET IDENTITY_INSERT dbo.HoaDon ON; INSERT INTO dbo.HoaDon (MaHoaDon, MaDatSan, MaTaiKhoan, NgayLap, TienSan, TienDichVu, GiamGia, TongTien, PhuongThucThanhToan, TrangThaiThanhToan) VALUES (@Id, @DS, @TK, @NL, @TS, @TDV, @GG, @Tong, @PTTT, @TT); SET IDENTITY_INSERT dbo.HoaDon OFF;";
            using (var cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", id); cmd.Parameters.AddWithValue("@DS", GetInt(row, "MaDatSan"));
                cmd.Parameters.AddWithValue("@TK", GetInt(row, "MaTaiKhoan")); cmd.Parameters.AddWithValue("@NL", GetDate(row, "NgayLap"));
                cmd.Parameters.AddWithValue("@TS", GetDec(row, "TienSan")); cmd.Parameters.AddWithValue("@TDV", GetDec(row, "TienDichVu"));
                cmd.Parameters.AddWithValue("@GG", GetDec(row, "GiamGia")); cmd.Parameters.AddWithValue("@Tong", GetDec(row, "TongTien"));
                cmd.Parameters.AddWithValue("@PTTT", GetStr(row, "PhuongThucThanhToan")); cmd.Parameters.AddWithValue("@TT", GetStr(row, "TrangThaiThanhToan"));
                cmd.ExecuteNonQuery();
            }
            if (exists) stats.UpdatedCount++; else stats.InsertedCount++;
        }
    }
}

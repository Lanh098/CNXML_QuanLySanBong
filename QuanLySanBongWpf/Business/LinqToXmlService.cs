using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class LinqXmlOverview
    {
        public int TongSoSan { get; set; }
        public int TongKhachHang { get; set; }
        public int TongSoPhieuDat { get; set; }
        public int PhieuHieuLuc { get; set; }
        public int PhieuDaHuy { get; set; }
        public decimal TongDoanhThu { get; set; }
        public string DichVuBanChayNhat { get; set; }
        public int SoLuongDichVuBanChay { get; set; }
    }

    public class LinqToXmlService
    {
        private XDocument LoadXml(string tableName)
        {
            string path = AppPaths.GetXmlPath(tableName);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Chưa có tập tin '{tableName}.xml'. Hãy đồng bộ SQL → XML trước.", path);
            return XDocument.Load(path);
        }

        public LinqXmlOverview ThongKeTongQuanTuXml()
        {
            var dsSan = LoadXml("SanBong").Root.Elements("SanBong").ToList();
            var dsKh = LoadXml("KhachHang").Root.Elements("KhachHang").ToList();
            var dsPhieu = LoadXml("PhieuDatSan").Root.Elements("PhieuDatSan").ToList();
            var dsHd = LoadXml("HoaDon").Root.Elements("HoaDon").ToList();
            var dsDv = LoadXml("DichVu").Root.Elements("DichVu").ToList();
            var dsCt = LoadXml("ChiTietDichVu").Root.Elements("ChiTietDichVu").ToList();

            var activeBookingIds = new HashSet<int>(
                dsPhieu.Where(p => (string)p.Element("TrangThai") != "Đã hủy")
                       .Select(p => (int)p.Element("MaDatSan")));

            var topDv = dsCt.Where(x => activeBookingIds.Contains((int)x.Element("MaDatSan")))
                .GroupBy(x => (int)x.Element("MaDichVu"))
                .Select(g => new { MaDichVu = g.Key, TongSL = g.Sum(x => (int)x.Element("SoLuong")) })
                .OrderByDescending(x => x.TongSL).FirstOrDefault();

            string tenTop = "Chưa có"; int slTop = 0;
            if (topDv != null)
            {
                slTop = topDv.TongSL;
                var el = dsDv.FirstOrDefault(d => (int)d.Element("MaDichVu") == topDv.MaDichVu);
                tenTop = el != null ? (string)el.Element("TenDichVu") : $"DV #{topDv.MaDichVu}";
            }

            return new LinqXmlOverview
            {
                TongSoSan = dsSan.Count,
                TongKhachHang = dsKh.Count,
                TongSoPhieuDat = dsPhieu.Count,
                PhieuHieuLuc = dsPhieu.Count(p => (string)p.Element("TrangThai") != "Đã hủy"),
                PhieuDaHuy = dsPhieu.Count(p => (string)p.Element("TrangThai") == "Đã hủy"),
                TongDoanhThu = dsHd.Where(h => (string)h.Element("TrangThaiThanhToan") == "Đã thanh toán").Sum(h => ParseDec(h.Element("TongTien"))),
                DichVuBanChayNhat = tenTop,
                SoLuongDichVuBanChay = slTop
            };
        }

        public List<ChartBarItem> ThongKeDoanhThuTheoNgayTuXml()
        {
            return LoadXml("HoaDon").Root.Elements("HoaDon")
                .Where(h => (string)h.Element("TrangThaiThanhToan") == "Đã thanh toán")
                .GroupBy(h => XmlConvert.ToDateTime((string)h.Element("NgayLap"), XmlDateTimeSerializationMode.Unspecified).Date)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    decimal sum = g.Sum(x => ParseDec(x.Element("TongTien")));
                    return new ChartBarItem
                    {
                        Label = g.Key.ToString("dd/MM"),
                        Value = sum,
                        ValueFormatted = FormatVnd(sum),
                        SubLabel = $"{g.Count()} hóa đơn ({g.Key:dd/MM/yyyy})"
                    };
                }).ToList();
        }

        public List<ChartBarItem> ThongKeSanSuDungNhieuTuXml()
        {
            var dsSan = LoadXml("SanBong").Root.Elements("SanBong").ToList();
            var dsPhieu = LoadXml("PhieuDatSan").Root.Elements("PhieuDatSan")
                .Where(p => (string)p.Element("TrangThai") != "Đã hủy").ToList();

            return dsSan.Select(s =>
            {
                int ma = (int)s.Element("MaSan");
                var matches = dsPhieu.Where(p => (int)p.Element("MaSan") == ma).ToList();
                decimal tien = matches.Sum(p => ParseDec(p.Element("TienSan")));
                return new
                {
                    Item = new ChartBarItem
                    {
                        Label = (string)s.Element("TenSan"),
                        Value = matches.Count,
                        ValueFormatted = $"{matches.Count} lượt • {FormatVnd(tien)}",
                        SubLabel = (string)s.Element("LoaiSan")
                    },
                    Tien = tien
                };
            })
            .OrderByDescending(x => x.Item.Value)
            .ThenByDescending(x => x.Tien)
            .Select(x => x.Item)
            .ToList();
        }

        public List<ChartBarItem> ThongKeDichVuNhieuNhatTuXml()
        {
            var dvMap = LoadXml("DichVu").Root.Elements("DichVu")
                .ToDictionary(d => (int)d.Element("MaDichVu"), d => (string)d.Element("TenDichVu"));
            var activeBookingIds = new HashSet<int>(
                LoadXml("PhieuDatSan").Root.Elements("PhieuDatSan")
                    .Where(p => (string)p.Element("TrangThai") != "Đã hủy")
                    .Select(p => (int)p.Element("MaDatSan")));

            return LoadXml("ChiTietDichVu").Root.Elements("ChiTietDichVu")
                .Where(c => activeBookingIds.Contains((int)c.Element("MaDatSan")))
                .GroupBy(c => (int)c.Element("MaDichVu"))
                .Select(g =>
                {
                    int sl = g.Sum(x => (int)x.Element("SoLuong"));
                    decimal tt = g.Sum(x => ParseDec(x.Element("ThanhTien")));
                    return new
                    {
                        Item = new ChartBarItem
                        {
                            Label = dvMap.ContainsKey(g.Key) ? dvMap[g.Key] : $"DV #{g.Key}",
                            Value = sl,
                            ValueFormatted = $"{sl} • {FormatVnd(tt)}",
                            SubLabel = FormatVnd(tt)
                        },
                        Revenue = tt
                    };
                })
                .OrderByDescending(x => x.Item.Value)
                .ThenByDescending(x => x.Revenue)
                .Take(7)
                .Select(x => x.Item)
                .ToList();
        }

        public DataTable DoanhThuChiTietTheoNgayTuXml()
        {
            var dt = new DataTable();
            dt.Columns.Add("Ngay", typeof(DateTime));
            dt.Columns.Add("SoHoaDon", typeof(int));
            dt.Columns.Add("TongTienSan", typeof(decimal));
            dt.Columns.Add("TongTienDichVu", typeof(decimal));
            dt.Columns.Add("TongGiamGia", typeof(decimal));
            dt.Columns.Add("TongDoanhThu", typeof(decimal));

            var groups = LoadXml("HoaDon").Root.Elements("HoaDon")
                .Where(h => (string)h.Element("TrangThaiThanhToan") == "Đã thanh toán")
                .GroupBy(h => XmlConvert.ToDateTime((string)h.Element("NgayLap"), XmlDateTimeSerializationMode.Unspecified).Date)
                .OrderBy(g => g.Key);

            foreach (var g in groups)
            {
                dt.Rows.Add(
                    g.Key,
                    g.Count(),
                    g.Sum(x => ParseDec(x.Element("TienSan"))),
                    g.Sum(x => ParseDec(x.Element("TienDichVu"))),
                    g.Sum(x => ParseDec(x.Element("GiamGia"))),
                    g.Sum(x => ParseDec(x.Element("TongTien"))));
            }
            return dt;
        }

        private static decimal ParseDec(XElement el) =>
            el != null && decimal.TryParse(el.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) ? v : 0m;

        private static string FormatVnd(decimal v) =>
            string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", v);

        // ============================================================
        // CHƯƠNG 4 — LINQ TO XML: THÊM / SỬA / XÓA & QUERY SYNTAX
        // ============================================================
        private static void EnsureLinqWriteAccess()
        {
            if (SessionContext.CurrentUser != null && !SessionContext.CanEditXmlDom)
                throw new UnauthorizedAccessException("Chỉ tài khoản 'Admin' hoặc 'Quản lý' mới được phép sửa đổi tập tin XML bằng LINQ to XML.");
        }

        private static void SaveXDocumentUtf8(XDocument doc, string path)
        {
            var settings = new XmlWriterSettings
            {
                Encoding = new System.Text.UTF8Encoding(false),
                Indent = true,
                IndentChars = "  "
            };
            using (var writer = XmlWriter.Create(path, settings))
            {
                doc.Save(writer);
            }
        }

        public void ThemSanBongLinq(SanBong san)
        {
            EnsureLinqWriteAccess();
            string path = AppPaths.GetXmlPath("SanBong");
            XDocument doc = File.Exists(path)
                ? XDocument.Load(path)
                : new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("QuanLySanBong"));

            bool exists = (from s in doc.Root.Elements("SanBong")
                           where (int?)s.Element("MaSan") == san.MaSan
                           select s).Any();
            if (exists)
                throw new InvalidOperationException($"Mã sân {san.MaSan} đã tồn tại trong SanBong.xml.");

            var node = new XElement("SanBong",
                new XElement("MaSan", san.MaSan.ToString(CultureInfo.InvariantCulture)),
                new XElement("TenSan", san.TenSan.Trim()),
                new XElement("LoaiSan", san.LoaiSan),
                new XElement("DonGiaTheoGio", san.DonGiaTheoGio.ToString("0", CultureInfo.InvariantCulture)),
                new XElement("TrangThai", san.TrangThai));

            if (!string.IsNullOrWhiteSpace(san.GhiChu))
                node.Add(new XElement("GhiChu", san.GhiChu.Trim()));

            doc.Root.Add(node);
            SaveXDocumentUtf8(doc, path);
        }

        public void SuaSanBongLinq(SanBong san)
        {
            EnsureLinqWriteAccess();
            string path = AppPaths.GetXmlPath("SanBong");
            XDocument doc = LoadXml("SanBong");

            XElement target = (from s in doc.Root.Elements("SanBong")
                               where (int?)s.Element("MaSan") == san.MaSan
                               select s).FirstOrDefault();
            if (target == null)
                throw new InvalidOperationException($"Không tìm thấy MaSan={san.MaSan} trong SanBong.xml.");

            target.SetElementValue("TenSan", san.TenSan.Trim());
            target.SetElementValue("LoaiSan", san.LoaiSan);
            target.SetElementValue("DonGiaTheoGio", san.DonGiaTheoGio.ToString("0", CultureInfo.InvariantCulture));
            target.SetElementValue("TrangThai", san.TrangThai);
            target.SetElementValue("GhiChu", string.IsNullOrWhiteSpace(san.GhiChu) ? null : san.GhiChu.Trim());

            SaveXDocumentUtf8(doc, path);
        }

        public void XoaSanBongLinq(int maSan)
        {
            EnsureLinqWriteAccess();
            string path = AppPaths.GetXmlPath("SanBong");
            XDocument doc = LoadXml("SanBong");

            XElement target = (from s in doc.Root.Elements("SanBong")
                               where (int?)s.Element("MaSan") == maSan
                               select s).FirstOrDefault();
            if (target == null)
                throw new InvalidOperationException($"Không tìm thấy MaSan={maSan} để xóa bằng LINQ to XML.");

            target.Remove();
            SaveXDocumentUtf8(doc, path);
        }

        /// <summary>
        /// Minh họa cú pháp LINQ Query Syntax (from ... where ... orderby ... select ...) theo Chương 4.
        /// </summary>
        public DataTable TimKiemSanBongQuerySyntax(string loaiSan = null, decimal giaToiThieu = 0)
        {
            XDocument doc = LoadXml("SanBong");
            var query = from s in doc.Root.Elements("SanBong")
                        let donGia = ParseDec(s.Element("DonGiaTheoGio"))
                        let loai = (string)s.Element("LoaiSan") ?? ""
                        where (string.IsNullOrWhiteSpace(loaiSan) || loaiSan == "Tất cả" || loai == loaiSan)
                              && donGia >= giaToiThieu
                        orderby donGia descending, (string)s.Element("TenSan") ascending
                        select new
                        {
                            MaSan = (int?)s.Element("MaSan") ?? 0,
                            TenSan = (string)s.Element("TenSan") ?? "",
                            LoaiSan = loai,
                            DonGiaTheoGio = donGia,
                            TrangThai = (string)s.Element("TrangThai") ?? "",
                            GhiChu = (string)s.Element("GhiChu") ?? ""
                        };

            var dt = new DataTable("KetQuaLinqQuery");
            dt.Columns.Add("MaSan", typeof(int));
            dt.Columns.Add("TenSan", typeof(string));
            dt.Columns.Add("LoaiSan", typeof(string));
            dt.Columns.Add("DonGiaTheoGio", typeof(decimal));
            dt.Columns.Add("TrangThai", typeof(string));
            dt.Columns.Add("GhiChu", typeof(string));

            foreach (var item in query)
            {
                dt.Rows.Add(item.MaSan, item.TenSan, item.LoaiSan, item.DonGiaTheoGio, item.TrangThai, item.GhiChu);
            }
            return dt;
        }
    }
}

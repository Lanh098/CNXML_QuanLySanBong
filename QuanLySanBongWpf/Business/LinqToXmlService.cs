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

        public List<DonutSliceItem> ThongKeTyTrongDoanhThuTuXml()
        {
            var paid = LoadXml("HoaDon").Root.Elements("HoaDon")
                .Where(h => (string)h.Element("TrangThaiThanhToan") == "Đã thanh toán").ToList();
            decimal ts = paid.Sum(h => ParseDec(h.Element("TienSan")));
            decimal tdv = paid.Sum(h => ParseDec(h.Element("TienDichVu")));
            decimal sum = Math.Max(1, ts + tdv);
            return new List<DonutSliceItem>
            {
                new DonutSliceItem { Label = "Tiền thuê sân", Value = ts, ValueFormatted = FormatVnd(ts), ColorHex = "#059669", Percentage = (double)(ts / sum) * 100.0 },
                new DonutSliceItem { Label = "Tiền dịch vụ",  Value = tdv, ValueFormatted = FormatVnd(tdv), ColorHex = "#2563EB", Percentage = (double)(tdv / sum) * 100.0 }
            };
        }

        public List<DonutSliceItem> ThongKePhuongThucThanhToanTuXml()
        {
            var paid = LoadXml("HoaDon").Root.Elements("HoaDon")
                .Where(h => (string)h.Element("TrangThaiThanhToan") == "Đã thanh toán").ToList();
            decimal total = Math.Max(1, paid.Sum(h => ParseDec(h.Element("TongTien"))));
            string[] colors = { "#059669", "#2563EB", "#D97706", "#7C3AED" };

            return paid.GroupBy(h => (string)h.Element("PhuongThucThanhToan"))
                .Select(g => new { Name = g.Key, Sum = g.Sum(x => ParseDec(x.Element("TongTien"))) })
                .OrderByDescending(x => x.Sum)
                .Select((x, idx) => new DonutSliceItem
                {
                    Label = x.Name,
                    Value = x.Sum,
                    ValueFormatted = FormatVnd(x.Sum),
                    ColorHex = colors[idx % colors.Length],
                    Percentage = (double)(x.Sum / total) * 100.0
                }).ToList();
        }

        public DataTable ThongKePhieuTheoTrangThaiTuXml()
        {
            var dt = new DataTable();
            dt.Columns.Add("TrangThai", typeof(string));
            dt.Columns.Add("SoLuongPhieu", typeof(int));
            dt.Columns.Add("TongTienSan", typeof(decimal));

            var query = LoadXml("PhieuDatSan").Root.Elements("PhieuDatSan")
                .GroupBy(p => (string)p.Element("TrangThai"))
                .Select(g => new { TT = g.Key, Count = g.Count(), Sum = g.Sum(x => ParseDec(x.Element("TienSan"))) })
                .OrderByDescending(x => x.Count);

            foreach (var r in query) dt.Rows.Add(r.TT, r.Count, r.Sum);
            return dt;
        }

        private static decimal ParseDec(XElement el) =>
            el != null && decimal.TryParse(el.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) ? v : 0m;

        private static string FormatVnd(decimal v) =>
            string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", v);
    }
}

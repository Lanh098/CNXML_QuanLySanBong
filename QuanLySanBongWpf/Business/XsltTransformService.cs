using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    public class XsltTransformService
    {
        private readonly HoaDonDal _hoaDonDal = new HoaDonDal();
        private readonly ChiTietDichVuDal _ctdvDal = new ChiTietDichVuDal();

        public string ChuyenDoiXmlSangHtml(string xmlPath, string xsltPath, string htmlOutputPath)
        {
            if (!File.Exists(xmlPath)) throw new FileNotFoundException("Không tìm thấy tập tin XML nguồn.", xmlPath);
            if (!File.Exists(xsltPath)) throw new FileNotFoundException("Không tìm thấy mẫu XSLT.", xsltPath);

            AppPaths.EnsureDirectories();
            var xslt = new XslCompiledTransform();
            xslt.Load(xsltPath);

            var args = new XsltArgumentList();
            args.AddParam("NgayXuat", "", DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            // Dùng StreamWriter để tôn trọng hoàn toàn <xsl:output method="html"/> (tránh thẻ tự đóng XML như <td />)
            using (var sw = new StreamWriter(htmlOutputPath, false, new UTF8Encoding(false)))
            {
                xslt.Transform(xmlPath, args, sw);
            }
            return htmlOutputPath;
        }

        public string XuatDanhSachSanBongHtml() => ChuyenDoiXmlSangHtml(
            AppPaths.GetXmlPath("SanBong"), AppPaths.GetXsltPath("DanhSachSanBong"), AppPaths.GetHtmlPath("DanhSachSanBong.html"));

        public string XuatDanhSachPhieuDatSanHtml() => ChuyenDoiXmlSangHtml(
            AppPaths.GetXmlPath("PhieuDatSan"), AppPaths.GetXsltPath("DanhSachPhieuDatSan"), AppPaths.GetHtmlPath("DanhSachPhieuDatSan.html"));

        public string XuatBaoCaoDoanhThuHtml() => ChuyenDoiXmlSangHtml(
            AppPaths.GetXmlPath("HoaDon"), AppPaths.GetXsltPath("BaoCaoDoanhThu"), AppPaths.GetHtmlPath("BaoCaoDoanhThu.html"));

        public string XuatHoaDonThanhToanHtml(int maHoaDon)
        {
            DataRow hd = _hoaDonDal.GetThongTinHoaDon(maHoaDon);
            if (hd == null) throw new InvalidOperationException($"Không tìm thấy hóa đơn mã {maHoaDon}.");

            int maDatSan = Convert.ToInt32(hd["MaDatSan"]);
            DataTable dtDv = _ctdvDal.GetTheoMaDatSan(maDatSan);

            var root = new XElement("HoaDonChiTiet",
                new XElement("ThongTinHoaDon",
                    new XElement("MaHoaDon", hd["MaHoaDon"]),
                    new XElement("MaDatSan", maDatSan),
                    new XElement("TenKhachHang", hd["TenKhachHang"]),
                    new XElement("SoDienThoai", hd["SoDienThoai"]),
                    new XElement("DiaChi", hd["DiaChi"]),
                    new XElement("TenSan", hd["TenSan"]),
                    new XElement("LoaiSan", hd["LoaiSan"]),
                    new XElement("ThoiGianBatDau", Convert.ToDateTime(hd["ThoiGianBatDau"]).ToString("yyyy-MM-ddTHH:mm:ss")),
                    new XElement("ThoiGianKetThuc", Convert.ToDateTime(hd["ThoiGianKetThuc"]).ToString("yyyy-MM-ddTHH:mm:ss")),
                    new XElement("DonGiaApDung", Convert.ToDecimal(hd["DonGiaApDung"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("NhanVienThuNgan", hd["NhanVienThuNgan"]),
                    new XElement("NgayLap", Convert.ToDateTime(hd["NgayLap"]).ToString("yyyy-MM-ddTHH:mm:ss")),
                    new XElement("TienSan", Convert.ToDecimal(hd["TienSan"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("TienDichVu", Convert.ToDecimal(hd["TienDichVu"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("GiamGia", Convert.ToDecimal(hd["GiamGia"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("TongTien", Convert.ToDecimal(hd["TongTien"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("PhuongThucThanhToan", hd["PhuongThucThanhToan"]),
                    new XElement("TrangThaiThanhToan", hd["TrangThaiThanhToan"])
                ),
                new XElement("DanhSachDichVu")
            );

            XElement dsDv = root.Element("DanhSachDichVu");
            foreach (DataRow r in dtDv.Rows)
            {
                dsDv.Add(new XElement("DichVu",
                    new XElement("TenDichVu", r["TenDichVu"]),
                    new XElement("DonViTinh", r["DonViTinh"]),
                    new XElement("SoLuong", r["SoLuong"]),
                    new XElement("DonGiaApDung", Convert.ToDecimal(r["DonGiaApDung"]).ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("ThanhTien", Convert.ToDecimal(r["ThanhTien"]).ToString("0", CultureInfo.InvariantCulture))
                ));
            }

            string xmlPath = AppPaths.GetXmlPath($"HoaDon_HD{maHoaDon}");
            new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(xmlPath);

            string htmlPath = AppPaths.GetHtmlPath($"HoaDonThanhToan_HD{maHoaDon}.html");
            return ChuyenDoiXmlSangHtml(xmlPath, AppPaths.GetXsltPath("HoaDonThanhToan"), htmlPath);
        }

        public void MoTrongTrinhDuyet(string htmlPath)
        {
            if (File.Exists(htmlPath))
            {
                Process.Start(new ProcessStartInfo { FileName = htmlPath, UseShellExecute = true });
            }
        }
    }
}

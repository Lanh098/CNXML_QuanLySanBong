using System;

namespace QuanLySanBongWpf.Models
{
    public class TaiKhoan
    {
        public int MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhau { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string VaiTro { get; set; }
        public string TrangThai { get; set; }
    }

    public class SanBong
    {
        public int MaSan { get; set; }
        public string TenSan { get; set; }
        public string LoaiSan { get; set; }
        public decimal DonGiaTheoGio { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }
    }

    public class KhachHang
    {
        public int MaKhachHang { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string DiaChi { get; set; }
        public DateTime NgayTao { get; set; }
    }

    public class PhieuDatSan
    {
        public int MaDatSan { get; set; }
        public int MaKhachHang { get; set; }
        public int MaSan { get; set; }
        public int MaTaiKhoan { get; set; }
        public DateTime ThoiGianBatDau { get; set; }
        public DateTime ThoiGianKetThuc { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal DonGiaApDung { get; set; }
        public decimal TienSan { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }
    }

    public class DichVu
    {
        public int MaDichVu { get; set; }
        public string TenDichVu { get; set; }
        public string DonViTinh { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuongTon { get; set; }
        public string TrangThai { get; set; }
    }

    public class ChiTietDichVu
    {
        public int MaChiTietDichVu { get; set; }
        public int MaDatSan { get; set; }
        public int MaDichVu { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGiaApDung { get; set; }
        public decimal ThanhTien { get; set; }
    }

    public class HoaDon
    {
        public int MaHoaDon { get; set; }
        public int MaDatSan { get; set; }
        public int MaTaiKhoan { get; set; }
        public DateTime NgayLap { get; set; }
        public decimal TienSan { get; set; }
        public decimal TienDichVu { get; set; }
        public decimal GiamGia { get; set; }
        public decimal TongTien { get; set; }
        public string PhuongThucThanhToan { get; set; }
        public string TrangThaiThanhToan { get; set; }
    }

    public class RssTinTuc
    {
        public string TieuDe { get; set; }
        public string MoTa { get; set; }
        public string NgayDang { get; set; }
        public string DuongDan { get; set; }
    }

    public class XmlTableSyncInfo
    {
        public string TableName { get; set; }
        public int SqlRowCount { get; set; }
        public int XmlNodeCount { get; set; }
        public bool XmlExists { get; set; }
        public bool XsdValid { get; set; }
        public int XsdErrorCount { get; set; }
        public bool IsInSync => XmlExists && XsdValid && SqlRowCount == XmlNodeCount;
        public string TrangThaiText =>
            !XmlExists ? "Chưa xuất XML" :
            !XsdValid ? $"Lỗi XSD ({XsdErrorCount})" :
            SqlRowCount != XmlNodeCount ? "Lệch số dòng" : "Đồng bộ • XSD OK";
    }

    public class ChartBarItem
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public string ValueFormatted { get; set; }
        public string SubLabel { get; set; }
    }

    public class DonutSliceItem
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public string ValueFormatted { get; set; }
        public string ColorHex { get; set; }
        public double Percentage { get; set; }
    }

    public class ComboOption
    {
        public int Value { get; set; }
        public string Display { get; set; }
        public override string ToString() => Display ?? "";
    }
}

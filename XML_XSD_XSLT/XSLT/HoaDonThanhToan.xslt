<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes" />
  <xsl:param name="NgayXuat" select="''" />

  <xsl:template match="/HoaDonChiTiet">
    <xsl:text disable-output-escaping="yes">&lt;!DOCTYPE html&gt;&#10;</xsl:text>
    <html lang="vi">
      <head>
        <title>Hóa đơn thanh toán #<xsl:value-of select="ThongTinHoaDon/MaHoaDon" /></title>
        <style>
          body { font-family: 'Segoe UI', Tahoma, Arial, sans-serif; margin: 24px; color: #1f2937; background: #f3f4f6; }
          .invoice { max-width: 780px; margin: 0 auto; background: #fff; padding: 30px 36px; border-radius: 10px; box-shadow: 0 3px 16px rgba(0,0,0,0.1); border-top: 6px solid #1b5e20; }
          .top { display: flex; justify-content: space-between; border-bottom: 2px solid #e5e7eb; padding-bottom: 16px; margin-bottom: 18px; }
          .brand h1 { margin: 0; color: #1b5e20; font-size: 22px; }
          .brand p { margin: 4px 0 0; font-size: 13px; color: #4b5563; }
          .inv-title { text-align: right; }
          .inv-title h2 { margin: 0; color: #111827; font-size: 20px; }
          .inv-title div { font-size: 13px; color: #4b5563; margin-top: 3px; }
          .grid { display: flex; justify-content: space-between; gap: 24px; margin-bottom: 18px; font-size: 13.5px; }
          .box { flex: 1; background: #f9fafb; border: 1px solid #e5e7eb; border-radius: 6px; padding: 12px 14px; }
          .box h3 { margin: 0 0 8px; font-size: 13.5px; color: #1b5e20; text-transform: uppercase; }
          .box div { margin-bottom: 4px; }
          table { width: 100%; border-collapse: collapse; margin-top: 8px; font-size: 13.5px; }
          th { background: #1b5e20; color: #fff; padding: 9px 10px; text-align: left; }
          td { padding: 8px 10px; border-bottom: 1px solid #e5e7eb; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .center { text-align: center; }
          .totals { margin-top: 18px; margin-left: auto; width: 340px; font-size: 14px; }
          .totals .row { display: flex; justify-content: space-between; padding: 5px 0; border-bottom: 1px dashed #d1d5db; }
          .totals .grand { font-size: 17px; font-weight: 700; color: #1b5e20; border-bottom: 2px solid #1b5e20; padding: 9px 0; }
          .footer { margin-top: 26px; text-align: center; font-size: 13px; color: #4b5563; border-top: 1px solid #e5e7eb; padding-top: 12px; }
          .actions { margin-top: 16px; text-align: right; }
          .btn-print { background: #1b5e20; color: #fff; border: none; padding: 9px 20px; border-radius: 6px; cursor: pointer; font-weight: 600; }
          @media print { body { background: #fff; margin: 0; } .invoice { box-shadow: none; } .actions { display: none; } }
        </style>
      </head>
      <body>
        <div class="invoice">
          <div class="top">
            <div class="brand">
              <h1>HỆ THỐNG SÂN BÓNG ĐÁ MINI</h1>
              <p>Ứng dụng Công nghệ XML Quản lý Sân Bóng Đá</p>
              <p>Địa chỉ: Thành phố Đà Nẵng</p>
            </div>
            <div class="inv-title">
              <h2>HÓA ĐƠN THANH TOÁN</h2>
              <div><strong>Số hóa đơn:</strong>&#160;HD-<xsl:value-of select="ThongTinHoaDon/MaHoaDon" /></div>
              <div><strong>Mã phiếu đặt:</strong>&#160;#<xsl:value-of select="ThongTinHoaDon/MaDatSan" /></div>
              <div><strong>Ngày lập:</strong>&#160;<xsl:value-of select="translate(substring(ThongTinHoaDon/NgayLap, 1, 16), 'T', ' ')" /></div>
            </div>
          </div>

          <div class="grid">
            <div class="box">
              <h3>Thông tin khách hàng</h3>
              <div><strong>Họ tên:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/TenKhachHang" /></div>
              <div><strong>Số điện thoại:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/SoDienThoai" /></div>
              <div><strong>Địa chỉ:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/DiaChi" /></div>
            </div>
            <div class="box">
              <h3>Thông tin đặt sân &amp; thu ngân</h3>
              <div><strong>Sân bóng:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/TenSan" /> (<xsl:value-of select="ThongTinHoaDon/LoaiSan" />)</div>
              <div><strong>Khung giờ:</strong>&#160;<xsl:value-of select="translate(substring(ThongTinHoaDon/ThoiGianBatDau, 1, 16), 'T', ' ')" /> → <xsl:value-of select="substring(ThongTinHoaDon/ThoiGianKetThuc, 12, 5)" /></div>
              <div><strong>Thu ngân:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/NhanVienThuNgan" /></div>
              <div><strong>Thanh toán:</strong>&#160;<xsl:value-of select="ThongTinHoaDon/PhuongThucThanhToan" /> (<xsl:value-of select="ThongTinHoaDon/TrangThaiThanhToan" />)</div>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th class="center">STT</th>
                <th>Nội dung / Dịch vụ</th>
                <th class="center">ĐVT</th>
                <th class="center">Số lượng</th>
                <th class="num">Đơn giá</th>
                <th class="num">Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td class="center">1</td>
                <td><strong>Tiền thuê <xsl:value-of select="ThongTinHoaDon/TenSan" /></strong></td>
                <td class="center">Lượt</td>
                <td class="center">1</td>
                <td class="num"><xsl:value-of select="format-number(ThongTinHoaDon/DonGiaApDung, '#,##0')" /> đ/giờ</td>
                <td class="num"><strong><xsl:value-of select="format-number(ThongTinHoaDon/TienSan, '#,##0')" /> đ</strong></td>
              </tr>
              <xsl:for-each select="DanhSachDichVu/DichVu">
                <tr>
                  <td class="center"><xsl:value-of select="position() + 1" /></td>
                  <td><xsl:value-of select="TenDichVu" /></td>
                  <td class="center"><xsl:value-of select="DonViTinh" /></td>
                  <td class="center"><xsl:value-of select="SoLuong" /></td>
                  <td class="num"><xsl:value-of select="format-number(DonGiaApDung, '#,##0')" /> đ</td>
                  <td class="num"><xsl:value-of select="format-number(ThanhTien, '#,##0')" /> đ</td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>

          <div class="totals">
            <div class="row"><span>Tiền sân:</span><span><xsl:value-of select="format-number(ThongTinHoaDon/TienSan, '#,##0')" /> đ</span></div>
            <div class="row"><span>Tiền dịch vụ:</span><span><xsl:value-of select="format-number(ThongTinHoaDon/TienDichVu, '#,##0')" /> đ</span></div>
            <div class="row"><span>Giảm giá:</span><span>- <xsl:value-of select="format-number(ThongTinHoaDon/GiamGia, '#,##0')" /> đ</span></div>
            <div class="row grand"><span>TỔNG THANH TOÁN:</span><span><xsl:value-of select="format-number(ThongTinHoaDon/TongTien, '#,##0')" /> đ</span></div>
          </div>

          <div class="footer">
            Cảm ơn quý khách đã sử dụng dịch vụ sân bóng! Hóa đơn được tạo tự động bằng công nghệ XML + XSLT.
          </div>

          <div class="actions">
            <button class="btn-print" onclick="window.print()">In hóa đơn</button>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

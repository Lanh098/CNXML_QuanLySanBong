<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes" />
  <xsl:param name="NgayXuat" select="''" />

  <xsl:template match="/QuanLySanBong">
    <xsl:text disable-output-escaping="yes">&lt;!DOCTYPE html&gt;&#10;</xsl:text>
    <html lang="vi">
      <head>
        <title>Báo cáo Doanh thu Sân Bóng Đá</title>
        <style>
          body { font-family: 'Segoe UI', Tahoma, Arial, sans-serif; margin: 24px; color: #1f2937; background: #f8fafc; }
          .container { max-width: 1080px; margin: 0 auto; background: #fff; padding: 28px 32px; border-radius: 10px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }
          .header { border-bottom: 3px solid #1b5e20; padding-bottom: 14px; margin-bottom: 18px; display: flex; justify-content: space-between; align-items: flex-end; }
          h1 { margin: 0; color: #1b5e20; font-size: 24px; }
          .kpi-grid { display: flex; gap: 14px; margin-bottom: 20px; }
          .kpi { flex: 1; background: #f0fdf4; border: 1px solid #bbf7d0; border-radius: 8px; padding: 14px 16px; }
          .kpi .label { font-size: 12.5px; color: #4b5563; text-transform: uppercase; }
          .kpi .val { font-size: 20px; font-weight: 700; color: #14532d; margin-top: 4px; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #1b5e20; color: #fff; padding: 10px; text-align: left; }
          td { padding: 8px 10px; border-bottom: 1px solid #e5e7eb; }
          tr:nth-child(even) td { background: #f3f9f4; }
          tfoot td { background: #dcfce7 !important; font-weight: 700; border-top: 2px solid #1b5e20; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .center { text-align: center; }
          .methods { margin-top: 16px; padding: 12px 16px; background: #f8fafc; border: 1px solid #e5e7eb; border-radius: 6px; font-size: 13.5px; }
          .actions { margin-top: 14px; text-align: right; }
          .btn-print { background: #1b5e20; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; cursor: pointer; font-weight: 600; }
          @media print { body { background: #fff; margin: 0; } .container { box-shadow: none; } .actions { display: none; } }
        </style>
      </head>
      <body>
        <div class="container">
          <div class="header">
            <div>
              <h1>BÁO CÁO DOANH THU SÂN BÓNG ĐÁ</h1>
              <div style="color:#4b5563;font-size:13px;margin-top:4px;">Tổng hợp từ dữ liệu HoaDon.xml bằng XSLT</div>
            </div>
            <div style="font-size:13px;color:#4b5563;text-align:right;">
              <div><strong>Ngày xuất:</strong>&#160;<xsl:value-of select="$NgayXuat" /></div>
              <div><strong>Số hóa đơn đã thanh toán:</strong>&#160;<xsl:value-of select="count(HoaDon[TrangThaiThanhToan='Đã thanh toán'])" /></div>
            </div>
          </div>

          <div class="kpi-grid">
            <div class="kpi">
              <div class="label">Tổng tiền sân</div>
              <div class="val"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TienSan), '#,##0')" /> đ</div>
            </div>
            <div class="kpi">
              <div class="label">Tổng tiền dịch vụ</div>
              <div class="val"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TienDichVu), '#,##0')" /> đ</div>
            </div>
            <div class="kpi">
              <div class="label">Tổng giảm giá</div>
              <div class="val"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/GiamGia), '#,##0')" /> đ</div>
            </div>
            <div class="kpi">
              <div class="label">Tổng doanh thu thực thu</div>
              <div class="val"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TongTien), '#,##0')" /> đ</div>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th class="center">Mã HĐ</th>
                <th class="center">Mã phiếu</th>
                <th>Ngày lập</th>
                <th class="num">Tiền sân</th>
                <th class="num">Tiền dịch vụ</th>
                <th class="num">Giảm giá</th>
                <th class="num">Tổng tiền</th>
                <th class="center">Phương thức</th>
                <th class="center">Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="HoaDon">
                <tr>
                  <td class="center"><strong>HD-<xsl:value-of select="MaHoaDon" /></strong></td>
                  <td class="center">#<xsl:value-of select="MaDatSan" /></td>
                  <td><xsl:value-of select="translate(substring(NgayLap, 1, 16), 'T', ' ')" /></td>
                  <td class="num"><xsl:value-of select="format-number(TienSan, '#,##0')" /> đ</td>
                  <td class="num"><xsl:value-of select="format-number(TienDichVu, '#,##0')" /> đ</td>
                  <td class="num"><xsl:value-of select="format-number(GiamGia, '#,##0')" /> đ</td>
                  <td class="num"><strong><xsl:value-of select="format-number(TongTien, '#,##0')" /> đ</strong></td>
                  <td class="center"><xsl:value-of select="PhuongThucThanhToan" /></td>
                  <td class="center"><xsl:value-of select="TrangThaiThanhToan" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
            <tfoot>
              <tr>
                <td colspan="3">TỔNG CỘNG (HÓA ĐƠN ĐÃ THANH TOÁN)</td>
                <td class="num"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TienSan), '#,##0')" /> đ</td>
                <td class="num"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TienDichVu), '#,##0')" /> đ</td>
                <td class="num"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/GiamGia), '#,##0')" /> đ</td>
                <td class="num"><xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán']/TongTien), '#,##0')" /> đ</td>
                <td colspan="2"></td>
              </tr>
            </tfoot>
          </table>

          <div class="methods">
            <strong>Phân bố phương thức thanh toán (đã thanh toán):</strong>&#160;
            Tiền mặt (<xsl:value-of select="count(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Tiền mặt'])" /> HĐ: <xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Tiền mặt']/TongTien), '#,##0')" /> đ)
            &#160;|&#160;
            Chuyển khoản (<xsl:value-of select="count(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Chuyển khoản'])" /> HĐ: <xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Chuyển khoản']/TongTien), '#,##0')" /> đ)
            &#160;|&#160;
            Ví điện tử (<xsl:value-of select="count(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Ví điện tử'])" /> HĐ: <xsl:value-of select="format-number(sum(HoaDon[TrangThaiThanhToan='Đã thanh toán' and PhuongThucThanhToan='Ví điện tử']/TongTien), '#,##0')" /> đ)
          </div>

          <div class="actions">
            <button class="btn-print" onclick="window.print()">In báo cáo</button>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

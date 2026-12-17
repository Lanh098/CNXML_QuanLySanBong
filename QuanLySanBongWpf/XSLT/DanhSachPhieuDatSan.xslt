<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes" />
  <xsl:param name="NgayXuat" select="''" />

  <xsl:template match="/QuanLySanBong">
    <xsl:text disable-output-escaping="yes">&lt;!DOCTYPE html&gt;&#10;</xsl:text>
    <html lang="vi">
      <head>
        <title>Danh sách Phiếu Đặt Sân</title>
        <style>
          body { font-family: 'Segoe UI', Tahoma, Arial, sans-serif; margin: 24px; color: #1f2937; background: #f8fafc; }
          .container { max-width: 1120px; margin: 0 auto; background: #fff; padding: 26px 30px; border-radius: 10px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }
          .header { border-bottom: 3px solid #1b5e20; padding-bottom: 12px; margin-bottom: 18px; display: flex; justify-content: space-between; align-items: flex-end; }
          h1 { margin: 0; color: #1b5e20; font-size: 23px; }
          .meta { font-size: 13px; color: #4b5563; text-align: right; }
          table { width: 100%; border-collapse: collapse; font-size: 13px; margin-top: 10px; }
          th { background: #1b5e20; color: #fff; padding: 9px 10px; text-align: left; }
          td { padding: 8px 10px; border-bottom: 1px solid #e5e7eb; }
          tr:nth-child(even) td { background: #f3f9f4; }
          .num { text-align: right; font-weight: 600; font-variant-numeric: tabular-nums; }
          .center { text-align: center; }
          .badge { display: inline-block; padding: 3px 9px; border-radius: 12px; font-size: 11.5px; font-weight: 600; }
          .done { background: #dcfce7; color: #166534; }
          .playing { background: #dbeafe; color: #1e40af; }
          .booked { background: #fef3c7; color: #92400e; }
          .cancel { background: #fee2e2; color: #991b1b; }
          .summary { margin-top: 16px; padding: 14px 16px; background: #ecfdf5; border-left: 4px solid #1b5e20; border-radius: 6px; font-size: 14px; }
          .actions { margin-top: 14px; text-align: right; }
          .btn-print { background: #1b5e20; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; cursor: pointer; font-weight: 600; }
          @media print { body { background: #fff; margin: 0; } .container { box-shadow: none; } .actions { display: none; } }
        </style>
      </head>
      <body>
        <div class="container">
          <div class="header">
            <div>
              <h1>DANH SÁCH PHIẾU ĐẶT SÂN BÓNG</h1>
              <div style="color:#4b5563;font-size:13px;margin-top:4px;">Tổng hợp lịch đặt sân từ dữ liệu XML (XSLT)</div>
            </div>
            <div class="meta">
              <div><strong>Ngày xuất:</strong>&#160;<xsl:value-of select="$NgayXuat" /></div>
              <div><strong>Tổng số phiếu:</strong>&#160;<xsl:value-of select="count(PhieuDatSan)" /></div>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th class="center">Mã phiếu</th>
                <th class="center">Mã KH</th>
                <th class="center">Mã sân</th>
                <th>Bắt đầu</th>
                <th>Kết thúc</th>
                <th class="num">Đơn giá/giờ</th>
                <th class="num">Tiền sân</th>
                <th class="center">Trạng thái</th>
                <th>Ghi chú</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="PhieuDatSan">
                <tr>
                  <td class="center"><strong>#<xsl:value-of select="MaDatSan" /></strong></td>
                  <td class="center">KH-<xsl:value-of select="MaKhachHang" /></td>
                  <td class="center">Sân #<xsl:value-of select="MaSan" /></td>
                  <td><xsl:value-of select="translate(substring(ThoiGianBatDau, 1, 16), 'T', ' ')" /></td>
                  <td><xsl:value-of select="translate(substring(ThoiGianKetThuc, 1, 16), 'T', ' ')" /></td>
                  <td class="num"><xsl:value-of select="format-number(DonGiaApDung, '#,##0')" /> đ</td>
                  <td class="num"><xsl:value-of select="format-number(TienSan, '#,##0')" /> đ</td>
                  <td class="center">
                    <xsl:choose>
                      <xsl:when test="TrangThai = 'Hoàn thành'">
                        <span class="badge done"><xsl:value-of select="TrangThai" /></span>
                      </xsl:when>
                      <xsl:when test="TrangThai = 'Đang đá'">
                        <span class="badge playing"><xsl:value-of select="TrangThai" /></span>
                      </xsl:when>
                      <xsl:when test="TrangThai = 'Đã đặt'">
                        <span class="badge booked"><xsl:value-of select="TrangThai" /></span>
                      </xsl:when>
                      <xsl:otherwise>
                        <span class="badge cancel"><xsl:value-of select="TrangThai" /></span>
                      </xsl:otherwise>
                    </xsl:choose>
                  </td>
                  <td><xsl:value-of select="GhiChu" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>

          <div class="summary">
            <strong>Hoàn thành:</strong>&#160;<xsl:value-of select="count(PhieuDatSan[TrangThai='Hoàn thành'])" />
            &#160;|&#160; <strong>Đang đá:</strong>&#160;<xsl:value-of select="count(PhieuDatSan[TrangThai='Đang đá'])" />
            &#160;|&#160; <strong>Đã đặt:</strong>&#160;<xsl:value-of select="count(PhieuDatSan[TrangThai='Đã đặt'])" />
            &#160;|&#160; <strong>Đã hủy:</strong>&#160;<xsl:value-of select="count(PhieuDatSan[TrangThai='Đã hủy'])" />
            &#160;|&#160; <strong>Tổng tiền sân (hiệu lực):</strong>&#160;<xsl:value-of select="format-number(sum(PhieuDatSan[TrangThai != 'Đã hủy']/TienSan), '#,##0')" /> đ
          </div>

          <div class="actions">
            <button class="btn-print" onclick="window.print()">In danh sách phiếu</button>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

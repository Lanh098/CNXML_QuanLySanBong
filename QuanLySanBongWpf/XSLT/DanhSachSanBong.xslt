<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes" />
  <xsl:param name="NgayXuat" select="''" />

  <xsl:template match="/QuanLySanBong">
    <xsl:text disable-output-escaping="yes">&lt;!DOCTYPE html&gt;&#10;</xsl:text>
    <html lang="vi">
      <head>
        <title>Danh sách Sân Bóng Đá</title>
        <style>
          body { font-family: 'Segoe UI', Tahoma, Arial, sans-serif; margin: 28px; color: #1f2937; background: #f8fafc; }
          .container { max-width: 980px; margin: 0 auto; background: #fff; padding: 28px 32px; border-radius: 10px; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }
          .header { border-bottom: 3px solid #1b5e20; padding-bottom: 14px; margin-bottom: 20px; display: flex; justify-content: space-between; align-items: flex-end; }
          h1 { margin: 0; color: #1b5e20; font-size: 24px; }
          .meta { font-size: 13px; color: #4b5563; text-align: right; }
          table { width: 100%; border-collapse: collapse; margin-top: 12px; font-size: 14px; }
          th { background: #1b5e20; color: #fff; padding: 10px 12px; text-align: left; }
          td { padding: 9px 12px; border-bottom: 1px solid #e5e7eb; }
          tr:nth-child(even) td { background: #f3f9f4; }
          .num { text-align: right; font-variant-numeric: tabular-nums; font-weight: 600; color: #14532d; }
          .center { text-align: center; }
          .badge { display: inline-block; padding: 3px 10px; border-radius: 12px; font-size: 12px; font-weight: 600; }
          .ok { background: #dcfce7; color: #166534; }
          .busy { background: #dbeafe; color: #1e40af; }
          .maint { background: #fee2e2; color: #991b1b; }
          .summary { margin-top: 18px; padding: 14px 16px; background: #ecfdf5; border-left: 4px solid #1b5e20; border-radius: 6px; font-size: 14px; }
          .actions { margin-top: 16px; text-align: right; }
          .btn-print { background: #1b5e20; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; cursor: pointer; font-weight: 600; }
          @media print { body { background: #fff; margin: 0; } .container { box-shadow: none; } .actions { display: none; } }
        </style>
      </head>
      <body>
        <div class="container">
          <div class="header">
            <div>
              <h1>DANH SÁCH SÂN BÓNG ĐÁ MINI</h1>
              <div style="color:#4b5563;font-size:13px;margin-top:4px;">Hệ thống Ứng dụng Công nghệ XML Quản lý Sân Bóng Đá</div>
            </div>
            <div class="meta">
              <div><strong>Ngày xuất:</strong>&#160;<xsl:value-of select="$NgayXuat" /></div>
              <div><strong>Nguồn dữ liệu:</strong>&#160;SanBong.xml (XSLT)</div>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th class="center">STT</th>
                <th class="center">Mã sân</th>
                <th>Tên sân</th>
                <th>Loại sân</th>
                <th class="num">Đơn giá / giờ</th>
                <th class="center">Trạng thái</th>
                <th>Ghi chú</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="SanBong">
                <tr>
                  <td class="center"><xsl:value-of select="position()" /></td>
                  <td class="center"><xsl:value-of select="MaSan" /></td>
                  <td><strong><xsl:value-of select="TenSan" /></strong></td>
                  <td><xsl:value-of select="LoaiSan" /></td>
                  <td class="num"><xsl:value-of select="format-number(DonGiaTheoGio, '#,##0')" /> đ</td>
                  <td class="center">
                    <xsl:choose>
                      <xsl:when test="TrangThai = 'Sẵn sàng'">
                        <span class="badge ok"><xsl:value-of select="TrangThai" /></span>
                      </xsl:when>
                      <xsl:when test="TrangThai = 'Đang sử dụng'">
                        <span class="badge busy"><xsl:value-of select="TrangThai" /></span>
                      </xsl:when>
                      <xsl:otherwise>
                        <span class="badge maint"><xsl:value-of select="TrangThai" /></span>
                      </xsl:otherwise>
                    </xsl:choose>
                  </td>
                  <td><xsl:value-of select="GhiChu" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>

          <div class="summary">
            <strong>Tổng số sân:</strong>&#160;<xsl:value-of select="count(SanBong)" /> sân
            &#160;|&#160; <strong>Sân 5 người:</strong>&#160;<xsl:value-of select="count(SanBong[LoaiSan='Sân 5 người'])" />
            &#160;|&#160; <strong>Sân 7 người:</strong>&#160;<xsl:value-of select="count(SanBong[LoaiSan='Sân 7 người'])" />
            <xsl:if test="count(SanBong[LoaiSan='Sân 11 người']) &gt; 0">
              &#160;|&#160; <strong>Sân 11 người:</strong>&#160;<xsl:value-of select="count(SanBong[LoaiSan='Sân 11 người'])" />
            </xsl:if>
            &#160;|&#160; <strong>Sẵn sàng:</strong>&#160;<xsl:value-of select="count(SanBong[TrangThai='Sẵn sàng'])" />
          </div>

          <div class="actions">
            <button class="btn-print" onclick="window.print()">In danh sách</button>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

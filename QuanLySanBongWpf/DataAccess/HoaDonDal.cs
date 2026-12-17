using System;
using System.Data;
using System.Data.SqlClient;

namespace QuanLySanBongWpf.DataAccess
{
    public class HoaDonDal
    {
        public DataTable GetDanhSachDayDu() => DbHelper.ExecuteQuery(@"
            SELECT h.MaHoaDon, h.MaDatSan, k.HoTen AS TenKhachHang, k.SoDienThoai,
                   s.TenSan, s.LoaiSan, p.ThoiGianBatDau, p.ThoiGianKetThuc,
                   t.HoTen AS NhanVienThuNgan, h.NgayLap,
                   h.TienSan, h.TienDichVu, h.GiamGia, h.TongTien,
                   h.PhuongThucThanhToan, h.TrangThaiThanhToan
            FROM dbo.HoaDon h
            INNER JOIN dbo.PhieuDatSan p ON h.MaDatSan = p.MaDatSan
            INNER JOIN dbo.KhachHang k   ON p.MaKhachHang = k.MaKhachHang
            INNER JOIN dbo.SanBong s     ON p.MaSan = s.MaSan
            INNER JOIN dbo.TaiKhoan t    ON h.MaTaiKhoan = t.MaTaiKhoan
            ORDER BY h.NgayLap DESC");

        public DataRow GetThongTinHoaDon(int maHoaDon)
        {
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT h.MaHoaDon, h.MaDatSan, k.HoTen AS TenKhachHang, k.SoDienThoai, ISNULL(k.DiaChi, N'') AS DiaChi,
                       s.TenSan, s.LoaiSan, p.ThoiGianBatDau, p.ThoiGianKetThuc, p.DonGiaApDung,
                       t.HoTen AS NhanVienThuNgan, h.NgayLap,
                       h.TienSan, h.TienDichVu, h.GiamGia, h.TongTien,
                       h.PhuongThucThanhToan, h.TrangThaiThanhToan
                FROM dbo.HoaDon h
                INNER JOIN dbo.PhieuDatSan p ON h.MaDatSan = p.MaDatSan
                INNER JOIN dbo.KhachHang k   ON p.MaKhachHang = k.MaKhachHang
                INNER JOIN dbo.SanBong s     ON p.MaSan = s.MaSan
                INNER JOIN dbo.TaiKhoan t    ON h.MaTaiKhoan = t.MaTaiKhoan
                WHERE h.MaHoaDon = @Id", new SqlParameter("@Id", maHoaDon));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public int LapHoaDon(int maDatSan, int maTaiKhoan, decimal giamGia, string phuongThuc, string trangThaiThanhToan)
        {
            if (giamGia < 0) throw new InvalidOperationException("Giảm giá không được âm.");
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        using (var chk = new SqlCommand("SELECT COUNT(*) FROM dbo.HoaDon WHERE MaDatSan=@Id", conn, tran))
                        {
                            chk.Parameters.AddWithValue("@Id", maDatSan);
                            if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Phiếu đặt sân này đã được lập hóa đơn.");
                        }
                        decimal tienSan; int maSan;
                        using (var pCmd = new SqlCommand("SELECT TienSan, MaSan FROM dbo.PhieuDatSan WHERE MaDatSan=@Id AND TrangThai<>N'Đã hủy'", conn, tran))
                        {
                            pCmd.Parameters.AddWithValue("@Id", maDatSan);
                            using (var rd = pCmd.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Phiếu đặt sân không tồn tại hoặc đã hủy.");
                                tienSan = rd.GetDecimal(0);
                                maSan = rd.GetInt32(1);
                            }
                        }
                        decimal tienDv;
                        using (var dvCmd = new SqlCommand("SELECT ISNULL(SUM(ThanhTien), 0) FROM dbo.ChiTietDichVu WHERE MaDatSan=@Id", conn, tran))
                        {
                            dvCmd.Parameters.AddWithValue("@Id", maDatSan);
                            tienDv = Convert.ToDecimal(dvCmd.ExecuteScalar());
                        }
                        decimal tongGop = tienSan + tienDv;
                        if (giamGia > tongGop)
                            throw new InvalidOperationException($"Giảm giá ({giamGia:N0} đ) không được vượt quá tổng tiền sân và dịch vụ ({tongGop:N0} đ).");

                        decimal tong = tongGop - giamGia;
                        int newId;
                        using (var ins = new SqlCommand(@"
                            INSERT INTO dbo.HoaDon (MaDatSan, MaTaiKhoan, NgayLap, TienSan, TienDichVu, GiamGia, TongTien, PhuongThucThanhToan, TrangThaiThanhToan)
                            VALUES (@MaDS, @MaTK, SYSDATETIME(), @TS, @TDV, @GG, @Tong, @PTTT, @TT);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tran))
                        {
                            ins.Parameters.AddWithValue("@MaDS", maDatSan);
                            ins.Parameters.AddWithValue("@MaTK", maTaiKhoan);
                            ins.Parameters.AddWithValue("@TS", tienSan);
                            ins.Parameters.AddWithValue("@TDV", tienDv);
                            ins.Parameters.AddWithValue("@GG", giamGia);
                            ins.Parameters.AddWithValue("@Tong", tong);
                            ins.Parameters.AddWithValue("@PTTT", phuongThuc);
                            ins.Parameters.AddWithValue("@TT", trangThaiThanhToan);
                            newId = Convert.ToInt32(ins.ExecuteScalar());
                        }
                        if (string.Equals(trangThaiThanhToan, "Đã thanh toán", StringComparison.OrdinalIgnoreCase))
                        {
                            using (var u1 = new SqlCommand("UPDATE dbo.PhieuDatSan SET TrangThai=N'Hoàn thành' WHERE MaDatSan=@Id", conn, tran))
                            { u1.Parameters.AddWithValue("@Id", maDatSan); u1.ExecuteNonQuery(); }
                            using (var u2 = new SqlCommand(@"
                                UPDATE dbo.SanBong SET TrangThai=N'Sẵn sàng'
                                WHERE MaSan=@Id AND TrangThai=N'Đang sử dụng'
                                  AND NOT EXISTS (SELECT 1 FROM dbo.PhieuDatSan WHERE MaSan=@Id AND MaDatSan<>@MaDS AND TrangThai=N'Đang đá')", conn, tran))
                            {
                                u2.Parameters.AddWithValue("@Id", maSan);
                                u2.Parameters.AddWithValue("@MaDS", maDatSan);
                                u2.ExecuteNonQuery();
                            }
                        }
                        tran.Commit();
                        return newId;
                    }
                    catch
                    {
                        DbHelper.SafeRollback(tran);
                        throw;
                    }
                }
            }
        }

        public void XacNhanThanhToan(int maHoaDon, string phuongThuc = null)
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        int maDatSan, maSan;
                        string trangThaiHienTai;
                        using (var cmd = new SqlCommand(@"
                            SELECT h.MaDatSan, p.MaSan, h.TrangThaiThanhToan
                            FROM dbo.HoaDon h
                            INNER JOIN dbo.PhieuDatSan p ON h.MaDatSan = p.MaDatSan
                            WHERE h.MaHoaDon = @Id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@Id", maHoaDon);
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Không tìm thấy hóa đơn.");
                                maDatSan = rd.GetInt32(0);
                                maSan = rd.GetInt32(1);
                                trangThaiHienTai = rd.GetString(2);
                            }
                        }

                        if (string.Equals(trangThaiHienTai, "Đã thanh toán", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Hóa đơn này đã được thanh toán trước đó.");

                        string sqlUpd = string.IsNullOrWhiteSpace(phuongThuc)
                            ? "UPDATE dbo.HoaDon SET TrangThaiThanhToan=N'Đã thanh toán' WHERE MaHoaDon=@Id"
                            : "UPDATE dbo.HoaDon SET TrangThaiThanhToan=N'Đã thanh toán', PhuongThucThanhToan=@PTTT WHERE MaHoaDon=@Id";
                        using (var upd = new SqlCommand(sqlUpd, conn, tran))
                        {
                            upd.Parameters.AddWithValue("@Id", maHoaDon);
                            if (!string.IsNullOrWhiteSpace(phuongThuc))
                                upd.Parameters.AddWithValue("@PTTT", phuongThuc);
                            upd.ExecuteNonQuery();
                        }

                        using (var u1 = new SqlCommand("UPDATE dbo.PhieuDatSan SET TrangThai=N'Hoàn thành' WHERE MaDatSan=@Id", conn, tran))
                        { u1.Parameters.AddWithValue("@Id", maDatSan); u1.ExecuteNonQuery(); }

                        using (var u2 = new SqlCommand(@"
                            UPDATE dbo.SanBong SET TrangThai=N'Sẵn sàng'
                            WHERE MaSan=@Id AND TrangThai=N'Đang sử dụng'
                              AND NOT EXISTS (SELECT 1 FROM dbo.PhieuDatSan WHERE MaSan=@Id AND MaDatSan<>@MaDS AND TrangThai=N'Đang đá')", conn, tran))
                        {
                            u2.Parameters.AddWithValue("@Id", maSan);
                            u2.Parameters.AddWithValue("@MaDS", maDatSan);
                            u2.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        DbHelper.SafeRollback(tran);
                        throw;
                    }
                }
            }
        }
    }
}

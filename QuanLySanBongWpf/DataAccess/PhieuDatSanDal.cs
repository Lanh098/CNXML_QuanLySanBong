using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace QuanLySanBongWpf.DataAccess
{
    public class PhieuDatSanDal
    {
        public DataTable GetDanhSachDayDu() => DbHelper.ExecuteQuery(@"
            SELECT p.MaDatSan, p.MaKhachHang, k.HoTen AS TenKhachHang, k.SoDienThoai,
                   p.MaSan, s.TenSan, s.LoaiSan, p.MaTaiKhoan, t.HoTen AS NhanVienLap,
                   p.ThoiGianBatDau, p.ThoiGianKetThuc, p.NgayDat,
                   p.DonGiaApDung, p.TienSan, p.TrangThai, p.GhiChu
            FROM dbo.PhieuDatSan p
            INNER JOIN dbo.KhachHang k ON p.MaKhachHang = k.MaKhachHang
            INNER JOIN dbo.SanBong s   ON p.MaSan = s.MaSan
            INNER JOIN dbo.TaiKhoan t  ON p.MaTaiKhoan = t.MaTaiKhoan
            ORDER BY p.ThoiGianBatDau DESC");

        public DataTable GetPhieuTheoNgay(DateTime ngay) => DbHelper.ExecuteQuery(@"
            SELECT p.MaDatSan, p.MaKhachHang, k.HoTen AS TenKhachHang, k.SoDienThoai,
                   p.MaSan, s.TenSan, s.LoaiSan,
                   p.ThoiGianBatDau, p.ThoiGianKetThuc, p.TienSan, p.TrangThai, p.GhiChu
            FROM dbo.PhieuDatSan p
            INNER JOIN dbo.KhachHang k ON p.MaKhachHang = k.MaKhachHang
            INNER JOIN dbo.SanBong s   ON p.MaSan = s.MaSan
            WHERE CAST(p.ThoiGianBatDau AS DATE) = @Ngay
            ORDER BY p.ThoiGianBatDau ASC", new SqlParameter("@Ngay", ngay.Date));

        public DataTable GetChuaLapHoaDon() => DbHelper.ExecuteQuery(@"
            SELECT p.MaDatSan, k.HoTen AS TenKhachHang, k.SoDienThoai, s.TenSan, s.LoaiSan,
                   p.ThoiGianBatDau, p.ThoiGianKetThuc, p.TienSan,
                   ISNULL((SELECT SUM(ct.ThanhTien) FROM dbo.ChiTietDichVu ct WHERE ct.MaDatSan = p.MaDatSan), 0) AS TienDichVu,
                   p.TrangThai
            FROM dbo.PhieuDatSan p
            INNER JOIN dbo.KhachHang k ON p.MaKhachHang = k.MaKhachHang
            INNER JOIN dbo.SanBong s   ON p.MaSan = s.MaSan
            LEFT JOIN dbo.HoaDon h     ON p.MaDatSan = h.MaDatSan
            WHERE h.MaHoaDon IS NULL AND p.TrangThai <> N'Đã hủy'
            ORDER BY p.ThoiGianBatDau DESC");

        public DataTable TimKiem(string tuKhoa, string trangThai) => DbHelper.ExecuteQuery(@"
            SELECT p.MaDatSan, p.MaKhachHang, k.HoTen AS TenKhachHang, k.SoDienThoai,
                   p.MaSan, s.TenSan, s.LoaiSan,
                   p.ThoiGianBatDau, p.ThoiGianKetThuc, p.DonGiaApDung, p.TienSan, p.TrangThai, p.GhiChu
            FROM dbo.PhieuDatSan p
            INNER JOIN dbo.KhachHang k ON p.MaKhachHang = k.MaKhachHang
            INNER JOIN dbo.SanBong s   ON p.MaSan = s.MaSan
            WHERE (@TuKhoa = N'' OR k.HoTen LIKE N'%' + @TuKhoa + N'%' OR k.SoDienThoai LIKE '%' + @TuKhoa + '%' OR s.TenSan LIKE N'%' + @TuKhoa + N'%')
              AND (@TrangThai = N'' OR p.TrangThai = @TrangThai)
            ORDER BY p.ThoiGianBatDau DESC",
            new SqlParameter("@TuKhoa", (tuKhoa ?? "").Trim()),
            new SqlParameter("@TrangThai", string.IsNullOrWhiteSpace(trangThai) || trangThai == "Tất cả" ? "" : trangThai));

        public DataTable KiemTraTrungLich(int maSan, DateTime batDau, DateTime ketThuc, int? maDatSanLoaiTru = null) =>
            DbHelper.ExecuteStoredProcQuery("dbo.sp_KiemTraTrungLichSan",
                new SqlParameter("@MaSan", maSan),
                new SqlParameter("@ThoiGianBatDau", batDau),
                new SqlParameter("@ThoiGianKetThuc", ketThuc),
                new SqlParameter("@MaDatSanLoaiTru", (object)maDatSanLoaiTru ?? DBNull.Value));

        public int DatSanAnToan(int maKhachHang, int maSan, int maTaiKhoan, DateTime batDau, DateTime ketThuc, string ghiChu)
        {
            using (var conn = DbHelper.GetConnection())
            using (var cmd = new SqlCommand("dbo.sp_DatSanAnToan", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@MaKhachHang", maKhachHang);
                cmd.Parameters.AddWithValue("@MaSan", maSan);
                cmd.Parameters.AddWithValue("@MaTaiKhoan", maTaiKhoan);
                cmd.Parameters.AddWithValue("@ThoiGianBatDau", batDau);
                cmd.Parameters.AddWithValue("@ThoiGianKetThuc", ketThuc);
                cmd.Parameters.AddWithValue("@GhiChu", (object)(string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()) ?? DBNull.Value);

                var outParam = new SqlParameter("@MaDatSanMoi", SqlDbType.Int) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outParam);

                conn.Open();
                cmd.ExecuteNonQuery();
                return Convert.ToInt32(outParam.Value);
            }
        }

        public void CapNhatPhieu(int maDatSan, int maSan, DateTime batDau, DateTime ketThuc, string trangThai, string ghiChu)
        {
            if (ketThuc <= batDau)
                throw new InvalidOperationException("Thời gian kết thúc phải lớn hơn thời gian bắt đầu.");

            if (string.Equals(trangThai, "Hoàn thành", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Vui lòng lập hóa đơn thanh toán ở màn hình 'Thu ngân & POS' để chuyển phiếu sang 'Hoàn thành'.");

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var invChk = new SqlCommand("SELECT COUNT(*) FROM dbo.HoaDon WHERE MaDatSan=@MaDatSan", conn, tran))
                        {
                            invChk.Parameters.AddWithValue("@MaDatSan", maDatSan);
                            if (Convert.ToInt32(invChk.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Phiếu đặt sân này đã lập hóa đơn, không thể chỉnh sửa hoặc hủy.");
                        }

                        int oldMaSan;
                        using (var oldCmd = new SqlCommand("SELECT MaSan FROM dbo.PhieuDatSan WHERE MaDatSan=@Id", conn, tran))
                        {
                            oldCmd.Parameters.AddWithValue("@Id", maDatSan);
                            object val = oldCmd.ExecuteScalar();
                            if (val == null || val == DBNull.Value)
                                throw new InvalidOperationException("Phiếu đặt sân không tồn tại.");
                            oldMaSan = Convert.ToInt32(val);
                        }

                        decimal donGia;
                        string trangThaiSan;
                        using (var pCmd = new SqlCommand("SELECT DonGiaTheoGio, TrangThai FROM dbo.SanBong WHERE MaSan=@MaSan", conn, tran))
                        {
                            pCmd.Parameters.AddWithValue("@MaSan", maSan);
                            using (var rd = pCmd.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Sân bóng không tồn tại.");
                                donGia = rd.GetDecimal(0);
                                trangThaiSan = rd.GetString(1);
                            }
                        }

                        if (string.Equals(trangThaiSan, "Bảo trì", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(trangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("Sân bóng được chọn đang ở trạng thái 'Bảo trì', không thể xếp lịch.");
                        }

                        if (!string.Equals(trangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                        {
                            using (var chk = new SqlCommand(@"
                                SELECT COUNT(*) FROM dbo.PhieuDatSan WITH (UPDLOCK, HOLDLOCK)
                                WHERE MaSan=@MaSan AND MaDatSan<>@MaDatSan AND TrangThai<>N'Đã hủy'
                                  AND ThoiGianBatDau < @KetThuc AND ThoiGianKetThuc > @BatDau", conn, tran))
                            {
                                chk.Parameters.AddWithValue("@MaSan", maSan);
                                chk.Parameters.AddWithValue("@MaDatSan", maDatSan);
                                chk.Parameters.AddWithValue("@BatDau", batDau);
                                chk.Parameters.AddWithValue("@KetThuc", ketThuc);
                                if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                                    throw new InvalidOperationException("Khung giờ cập nhật bị trùng với một phiếu đặt sân khác.");
                            }
                        }

                        decimal tienSan = Math.Round(donGia * (decimal)(ketThuc - batDau).TotalMinutes / 60m, 0);

                        using (var upd = new SqlCommand(@"
                            UPDATE dbo.PhieuDatSan
                            SET MaSan=@MaSan, ThoiGianBatDau=@BatDau, ThoiGianKetThuc=@KetThuc,
                                DonGiaApDung=@DonGia, TienSan=@TienSan, TrangThai=@TrangThai, GhiChu=@GhiChu
                            WHERE MaDatSan=@MaDatSan", conn, tran))
                        {
                            upd.Parameters.AddWithValue("@MaSan", maSan);
                            upd.Parameters.AddWithValue("@BatDau", batDau);
                            upd.Parameters.AddWithValue("@KetThuc", ketThuc);
                            upd.Parameters.AddWithValue("@DonGia", donGia);
                            upd.Parameters.AddWithValue("@TienSan", tienSan);
                            upd.Parameters.AddWithValue("@TrangThai", trangThai);
                            upd.Parameters.AddWithValue("@GhiChu", (object)(string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()) ?? DBNull.Value);
                            upd.Parameters.AddWithValue("@MaDatSan", maDatSan);
                            upd.ExecuteNonQuery();
                        }

                        if (string.Equals(trangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                        {
                            HoanKhoDichVuTheoPhieu(conn, tran, maDatSan);
                        }

                        DongBoTrangThaiSan(conn, tran, maSan);
                        if (oldMaSan != maSan) DongBoTrangThaiSan(conn, tran, oldMaSan);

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

        public void HuyPhieu(int maDatSan)
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        using (var invChk = new SqlCommand("SELECT COUNT(*) FROM dbo.HoaDon WHERE MaDatSan=@Id", conn, tran))
                        {
                            invChk.Parameters.AddWithValue("@Id", maDatSan);
                            if (Convert.ToInt32(invChk.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Phiếu đặt sân đã lập hóa đơn, không thể hủy.");
                        }

                        int maSan;
                        using (var sCmd = new SqlCommand("SELECT MaSan FROM dbo.PhieuDatSan WHERE MaDatSan=@Id", conn, tran))
                        {
                            sCmd.Parameters.AddWithValue("@Id", maDatSan);
                            object val = sCmd.ExecuteScalar();
                            if (val == null || val == DBNull.Value)
                                throw new InvalidOperationException("Phiếu đặt sân không tồn tại.");
                            maSan = Convert.ToInt32(val);
                        }

                        using (var upd = new SqlCommand("UPDATE dbo.PhieuDatSan SET TrangThai=N'Đã hủy' WHERE MaDatSan=@Id", conn, tran))
                        {
                            upd.Parameters.AddWithValue("@Id", maDatSan);
                            upd.ExecuteNonQuery();
                        }

                        HoanKhoDichVuTheoPhieu(conn, tran, maDatSan);
                        DongBoTrangThaiSan(conn, tran, maSan);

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

        private static void HoanKhoDichVuTheoPhieu(SqlConnection conn, SqlTransaction tran, int maDatSan)
        {
            var items = new List<Tuple<int, int>>();
            using (var cmd = new SqlCommand("SELECT MaDichVu, SoLuong FROM dbo.ChiTietDichVu WHERE MaDatSan=@Id", conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", maDatSan);
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) items.Add(Tuple.Create(rd.GetInt32(0), rd.GetInt32(1)));
                }
            }
            foreach (var it in items)
            {
                using (var restock = new SqlCommand("UPDATE dbo.DichVu SET SoLuongTon = SoLuongTon + @SL WHERE MaDichVu=@DvId", conn, tran))
                {
                    restock.Parameters.AddWithValue("@SL", it.Item2);
                    restock.Parameters.AddWithValue("@DvId", it.Item1);
                    restock.ExecuteNonQuery();
                }
            }
            if (items.Count > 0)
            {
                using (var del = new SqlCommand("DELETE FROM dbo.ChiTietDichVu WHERE MaDatSan=@Id", conn, tran))
                {
                    del.Parameters.AddWithValue("@Id", maDatSan);
                    del.ExecuteNonQuery();
                }
            }
        }

        private static void DongBoTrangThaiSan(SqlConnection conn, SqlTransaction tran, int maSan)
        {
            using (var cmd = new SqlCommand(@"
                DECLARE @hasPlaying INT = (SELECT COUNT(*) FROM dbo.PhieuDatSan WHERE MaSan=@MaSan AND TrangThai=N'Đang đá');
                IF @hasPlaying > 0
                    UPDATE dbo.SanBong SET TrangThai=N'Đang sử dụng' WHERE MaSan=@MaSan AND TrangThai<>N'Bảo trì';
                ELSE
                    UPDATE dbo.SanBong SET TrangThai=N'Sẵn sàng' WHERE MaSan=@MaSan AND TrangThai=N'Đang sử dụng';", conn, tran))
            {
                cmd.Parameters.AddWithValue("@MaSan", maSan);
                cmd.ExecuteNonQuery();
            }
        }
    }
}

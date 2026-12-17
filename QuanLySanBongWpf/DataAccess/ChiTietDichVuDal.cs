using System;
using System.Data;
using System.Data.SqlClient;

namespace QuanLySanBongWpf.DataAccess
{
    public class ChiTietDichVuDal
    {
        public DataTable GetTheoMaDatSan(int maDatSan) => DbHelper.ExecuteQuery(@"
            SELECT ct.MaChiTietDichVu, ct.MaDatSan, ct.MaDichVu, d.TenDichVu, d.DonViTinh,
                   ct.SoLuong, ct.DonGiaApDung, ct.ThanhTien
            FROM dbo.ChiTietDichVu ct
            INNER JOIN dbo.DichVu d ON ct.MaDichVu = d.MaDichVu
            WHERE ct.MaDatSan = @MaDatSan ORDER BY ct.MaChiTietDichVu",
            new SqlParameter("@MaDatSan", maDatSan));

        public decimal TinhTongTienDichVu(int maDatSan) => Convert.ToDecimal(DbHelper.ExecuteScalar(
            "SELECT ISNULL(SUM(ThanhTien), 0) FROM dbo.ChiTietDichVu WHERE MaDatSan=@MaDatSan",
            new SqlParameter("@MaDatSan", maDatSan)));

        public int ThemChiTiet(int maDatSan, int maDichVu, int soLuong)
        {
            if (soLuong <= 0) throw new InvalidOperationException("Số lượng phải lớn hơn 0.");

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        using (var pChk = new SqlCommand(@"
                            SELECT p.TrangThai, (SELECT COUNT(*) FROM dbo.HoaDon h WHERE h.MaDatSan = p.MaDatSan)
                            FROM dbo.PhieuDatSan p WHERE p.MaDatSan = @Id", conn, tran))
                        {
                            pChk.Parameters.AddWithValue("@Id", maDatSan);
                            using (var rd = pChk.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Phiếu đặt sân không tồn tại.");
                                string tt = rd.GetString(0);
                                int invCnt = rd.GetInt32(1);
                                if (invCnt > 0)
                                    throw new InvalidOperationException("Phiếu đặt sân này đã lập hóa đơn, không thể thêm dịch vụ.");
                                if (string.Equals(tt, "Đã hủy", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(tt, "Hoàn thành", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException($"Không thể thêm dịch vụ cho phiếu ở trạng thái '{tt}'.");
                            }
                        }

                        decimal donGia; int tonKho; string ttDv;
                        using (var cmd = new SqlCommand("SELECT DonGia, SoLuongTon, TrangThai FROM dbo.DichVu WITH (UPDLOCK) WHERE MaDichVu=@Id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@Id", maDichVu);
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Dịch vụ không tồn tại.");
                                donGia = rd.GetDecimal(0);
                                tonKho = rd.GetInt32(1);
                                ttDv = rd.GetString(2);
                            }
                        }
                        if (!string.Equals(ttDv, "Đang kinh doanh", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Dịch vụ này đang ngừng kinh doanh.");
                        if (tonKho < soLuong) throw new InvalidOperationException($"Tồn kho không đủ (hiện còn {tonKho}).");

                        int newId;
                        using (var ins = new SqlCommand(@"
                            INSERT INTO dbo.ChiTietDichVu (MaDatSan, MaDichVu, SoLuong, DonGiaApDung, ThanhTien)
                            VALUES (@MaDatSan, @MaDichVu, @SoLuong, @DonGia, @ThanhTien);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tran))
                        {
                            ins.Parameters.AddWithValue("@MaDatSan", maDatSan);
                            ins.Parameters.AddWithValue("@MaDichVu", maDichVu);
                            ins.Parameters.AddWithValue("@SoLuong", soLuong);
                            ins.Parameters.AddWithValue("@DonGia", donGia);
                            ins.Parameters.AddWithValue("@ThanhTien", donGia * soLuong);
                            newId = Convert.ToInt32(ins.ExecuteScalar());
                        }
                        using (var upd = new SqlCommand("UPDATE dbo.DichVu SET SoLuongTon = SoLuongTon - @SL WHERE MaDichVu=@Id", conn, tran))
                        {
                            upd.Parameters.AddWithValue("@SL", soLuong);
                            upd.Parameters.AddWithValue("@Id", maDichVu);
                            upd.ExecuteNonQuery();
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

        public void XoaChiTiet(int maChiTietDichVu)
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        int maDatSan, maDv, sl;
                        using (var cmd = new SqlCommand("SELECT MaDatSan, MaDichVu, SoLuong FROM dbo.ChiTietDichVu WHERE MaChiTietDichVu=@Id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@Id", maChiTietDichVu);
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("Không tìm thấy dòng chi tiết dịch vụ.");
                                maDatSan = rd.GetInt32(0);
                                maDv = rd.GetInt32(1);
                                sl = rd.GetInt32(2);
                            }
                        }

                        using (var invChk = new SqlCommand("SELECT COUNT(*) FROM dbo.HoaDon WHERE MaDatSan=@Id", conn, tran))
                        {
                            invChk.Parameters.AddWithValue("@Id", maDatSan);
                            if (Convert.ToInt32(invChk.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Phiếu đặt sân này đã lập hóa đơn, không thể xóa dịch vụ.");
                        }

                        using (var del = new SqlCommand("DELETE FROM dbo.ChiTietDichVu WHERE MaChiTietDichVu=@Id", conn, tran))
                        {
                            del.Parameters.AddWithValue("@Id", maChiTietDichVu);
                            del.ExecuteNonQuery();
                        }
                        using (var upd = new SqlCommand("UPDATE dbo.DichVu SET SoLuongTon = SoLuongTon + @SL WHERE MaDichVu=@Id", conn, tran))
                        {
                            upd.Parameters.AddWithValue("@SL", sl);
                            upd.Parameters.AddWithValue("@Id", maDv);
                            upd.ExecuteNonQuery();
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

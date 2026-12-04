import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Crown } from 'lucide-react';
import {
  Area, AreaChart, Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts';
import { adminApi } from '../../../api/adminApi';
import { PageHeader } from '../../../shared/ui/PageHeader';
import { DateField } from '../../../shared/ui/DateField';
import type { MembershipOrderCounts } from '../../../types/api';
import {
  badgeBase, btnPrimary, card, fieldLabel, inputClass, rowHover, sectionTitle, tableCard, tableHead, tableText, td, th, thRight, tone,
} from '../../../shared/ui/adminStyles';

const today = new Date(Date.now() + 7 * 3600000).toISOString().slice(0, 10);
const monthAgo = new Date(Date.now() + 7 * 3600000 - 29 * 86400000).toISOString().slice(0, 10);
const statTile = 'bg-card border border-border rounded-xl p-5 shadow-sm';

// Định dạng số tiền VND.
const vnd = (value: number) => `${value.toLocaleString('vi-VN')} ₫`;
// Định dạng tỷ lệ thành phần trăm có một chữ số thập phân.
const percent = (value?: number | null) => (value == null ? 'Chưa có dữ liệu' : `${(value * 100).toFixed(1)}%`);
// Định dạng thời điểm theo giờ Việt Nam.
const stamp = (value: string) => new Date(value).toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' });
// Tổng số đơn tạo trong khoảng (server không gửi sẵn trường tổng).
const orderTotal = (o: MembershipOrderCounts) => o.pending + o.paid + o.cancelled + o.expired;
// Rút gọn trục số tiền (nghìn/triệu) cho biểu đồ.
const shortVnd = (value: number) =>
  value >= 1_000_000 ? `${(value / 1_000_000).toFixed(1)}tr` : value >= 1000 ? `${Math.round(value / 1000)}k` : `${value}`;

// Trang thống kê gói thành viên (subscription): doanh thu, thành viên mới và tỷ lệ chuyển đổi.
export function MembershipStatistics() {
  const [from, setFrom] = useState(monthAgo);
  const [to, setTo] = useState(today);
  const stats = useQuery({
    queryKey: ['admin-membership-statistics', from, to],
    queryFn: () => adminApi.getMembershipStatistics(from, to),
    enabled: !!from && !!to && from <= to,
  });
  const data = stats.data;
  const errorMessage =
    (stats.error as { response?: { data?: { message?: string } } })?.response?.data?.message ||
    (stats.error as Error)?.message;

  return (
    <div className="space-y-6">
      <PageHeader
        icon={Crown}
        title="Thống kê gói thành viên"
        subtitle="Doanh thu, số thành viên mới và tỷ lệ thanh toán thành công của gói membership trong game"
      />

      {/* Bộ lọc khoảng ngày */}
      <form
        className="bg-card border border-border rounded-xl p-4 flex flex-col md:flex-row md:items-end gap-4"
        onSubmit={(e) => {
          e.preventDefault();
          stats.refetch();
        }}
      >
        <label className={`${fieldLabel} md:w-56`}>
          Từ ngày (Việt Nam)
          <DateField className={inputClass} value={from} max={to} onChange={setFrom} required />
        </label>
        <label className={`${fieldLabel} md:w-56`}>
          Đến ngày
          <DateField className={inputClass} value={to} min={from} max={today} onChange={setTo} required />
        </label>
        <button className={`${btnPrimary} md:ml-auto`} disabled={stats.isFetching}>
          {stats.isFetching ? 'Đang tính…' : 'Làm mới'}
        </button>
      </form>

      {stats.isLoading && <p className="text-xs text-muted-foreground">Đang tải thống kê…</p>}
      {stats.error && (
        <p role="alert" className="text-xs text-rose-600">
          {errorMessage}
        </p>
      )}

      {data && (
        <>
          {/* Tổng toàn thời gian */}
          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
            {[
              ['Tổng thành viên', data.totalMembers.toLocaleString('vi-VN'), `${percent(data.memberRate)} trên ${data.totalPlayers.toLocaleString('vi-VN')} người chơi`],
              ['Tổng doanh thu', vnd(data.totalRevenueVnd), `Giá gói hiện tại ${vnd(data.priceVnd)}`],
              ['Elite token đã tặng', data.eliteTokensGranted.toLocaleString('vi-VN'), 'Thưởng kèm mỗi đơn đã thanh toán'],
              ['Đơn đang chờ thanh toán', data.periodOrders.pending.toLocaleString('vi-VN'), 'Tạo trong khoảng ngày đang xem'],
            ].map(([label, value, hint]) => (
              <div className={statTile} key={label}>
                <p className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">{label}</p>
                <p className="mt-2 text-2xl font-bold font-display text-foreground">{value}</p>
                <p className="mt-1 text-[11px] text-muted-foreground">{hint}</p>
              </div>
            ))}
          </div>

          {/* Trong khoảng ngày */}
          <section className={card}>
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <h2 className={sectionTitle}>Trong khoảng {data.from} → {data.to}</h2>
              <p className="text-xs text-muted-foreground">Ngày tính theo giờ Việt Nam (UTC+7)</p>
            </div>
            <div className="mt-4 grid gap-3 md:grid-cols-3 xl:grid-cols-6">
              {[
                ['Thành viên mới', data.periodNewMembers.toLocaleString('vi-VN')],
                ['Doanh thu', vnd(data.periodRevenueVnd)],
                ['Đơn đã tạo', orderTotal(data.periodOrders).toLocaleString('vi-VN')],
                ['Tỷ lệ thanh toán', percent(data.periodConversionRate)],
                ['Đơn bị hủy', data.periodOrders.cancelled.toLocaleString('vi-VN')],
                ['Đơn hết hạn', data.periodOrders.expired.toLocaleString('vi-VN')],
              ].map(([label, value]) => (
                <div key={label} className="rounded-lg border border-border bg-background p-3">
                  <p className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">{label}</p>
                  <p className="mt-1 text-sm font-bold text-foreground">{value}</p>
                </div>
              ))}
            </div>
            <p className="mt-3 text-[11px] text-muted-foreground">
              Tỷ lệ thanh toán = số đơn đã thanh toán / tổng số đơn tạo trong khoảng. Thành viên mới là người chơi có lần thanh toán đầu tiên trong khoảng.
            </p>
          </section>

          {/* Biểu đồ doanh thu theo ngày */}
          <section className={card}>
            <h2 className={sectionTitle}>Doanh thu theo ngày</h2>
            <div className="mt-4 h-64">
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={data.daily}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#DEDEE3" />
                  <XAxis dataKey="day" stroke="#686868" fontSize={11} />
                  <YAxis stroke="#686868" fontSize={11} tickFormatter={shortVnd} />
                  <Tooltip formatter={(value: number) => vnd(value)} />
                  <Area dataKey="revenueVnd" name="Doanh thu" stroke="#059669" fill="#D1FAE5" />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </section>

          {/* Biểu đồ thành viên mới và đơn đã tạo */}
          <section className={card}>
            <h2 className={sectionTitle}>Thành viên mới và đơn thanh toán theo ngày</h2>
            <div className="mt-4 h-64">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={data.daily}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#DEDEE3" />
                  <XAxis dataKey="day" stroke="#686868" fontSize={11} />
                  <YAxis allowDecimals={false} stroke="#686868" fontSize={11} />
                  <Tooltip />
                  <Legend wrapperStyle={{ fontSize: 11 }} />
                  <Bar dataKey="checkouts" name="Đơn đã tạo" fill="#BFDBFE" />
                  <Bar dataKey="newMembers" name="Thành viên mới" fill="#2563EB" />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </section>

          {/* Giao dịch gần đây */}
          <section className={tableCard}>
            <div className="p-4 border-b border-border">
              <h2 className={sectionTitle}>Giao dịch gần đây</h2>
              <p className="text-xs text-muted-foreground mt-1">10 đơn thanh toán thành công mới nhất (không phụ thuộc khoảng ngày).</p>
            </div>
            <div className="overflow-x-auto">
              <table className={tableText}>
                <thead className={tableHead}>
                  <tr>
                    <th className={th}>Người chơi</th>
                    <th className={th}>Mã đơn</th>
                    <th className={th}>Thời điểm thanh toán</th>
                    <th className={thRight}>Số tiền</th>
                    <th className={thRight}>Elite token</th>
                    <th className={th}>Trạng thái</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {data.recent.map((order) => (
                    <tr key={order.orderCode} className={rowHover}>
                      <td className={`${td} font-medium text-foreground`}>{order.playerName}</td>
                      <td className={`${td} font-mono text-muted-foreground`}>{order.orderCode}</td>
                      <td className={td}>{stamp(order.paidAt)}</td>
                      <td className={`${td} text-right font-mono`}>{vnd(order.amountVnd)}</td>
                      <td className={`${td} text-right font-mono`}>{order.eliteTokenBonus.toLocaleString('vi-VN')}</td>
                      <td className={td}><span className={`${badgeBase} ${tone.emerald}`}>Đã thanh toán</span></td>
                    </tr>
                  ))}
                  {!data.recent.length && (
                    <tr>
                      <td colSpan={6} className="py-8 px-4 text-center text-muted-foreground">
                        Chưa có giao dịch membership nào.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}
    </div>
  );
}

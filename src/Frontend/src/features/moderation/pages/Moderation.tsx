import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, RefreshCw, Search, ShieldAlert, X } from 'lucide-react';
import { PageHeader } from '../../../shared/ui/PageHeader';
import { DateField } from '../../../shared/ui/DateField';
import { apiClient } from '../../../api/client';
import { adminApi } from '../../../api/adminApi';
import { AdminReportDto, ReviewReportRequest, SanctionAppeal, SanctionDecision } from '../../../types/api';
import { AppealStatus, ReportStatus, UserStatus, appealStatusLabel, reportStatusLabel } from '../../../types/status';
import { ReplayLaunchDialog } from '../ReplayLaunchDialog';

const field = 'w-full p-2.5 bg-background border border-border rounded-lg text-xs text-foreground focus:outline-none focus:ring-2 focus:ring-primary';
const primaryBtn = 'px-4 py-1.5 text-xs font-semibold bg-primary hover:bg-primary-hover text-white rounded-lg shadow-sm disabled:opacity-40';
const ghostBtn = 'px-4 py-1.5 text-xs font-semibold bg-background border border-border hover:bg-muted text-foreground rounded-lg disabled:opacity-40';
const smallBtn = 'px-2.5 py-1 text-[11px] font-semibold bg-background border border-border hover:bg-muted text-foreground rounded-md disabled:opacity-40';
const badge = 'inline-flex items-center whitespace-nowrap px-2 py-0.5 rounded text-[11px] font-medium border';
const statusTone: Record<string, string> = {
  PENDING: 'bg-amber-500/10 text-amber-600 border-amber-500/20',
  CHECKING: 'bg-indigo-500/10 text-indigo-600 border-indigo-500/20',
  ACCEPTED: 'bg-rose-500/10 text-rose-600 border-rose-500/20',
  DECLINED: 'bg-emerald-500/10 text-emerald-600 border-emerald-500/20',
};
const restrictionLabel: Record<string, string> = { BANNED: 'Khóa tài khoản', SUSPENDED: 'Đình chỉ' };
const tableHead = 'py-3.5 px-4 text-left';
// Định dạng thời điểm theo tiếng Việt.
const formatTime = (value?: string | null) => (value ? new Date(value).toLocaleString('vi-VN') : '');

function decisionStatus(decision: SanctionDecision) {
  if (decision.revokedAt) return { label: 'Đã thu hồi', tone: 'bg-muted text-muted-foreground border-border' };
  if (decision.expiresAt && Date.parse(decision.expiresAt) <= Date.now())
    return { label: 'Đã hết hạn', tone: statusTone.PENDING };
  return { label: 'Còn hiệu lực', tone: statusTone.ACCEPTED };
}

const normalizeSearch = (value: string) => value.trim().toLocaleLowerCase('vi-VN')
  .normalize('NFD').replace(/\p{Diacritic}/gu, '').replace(/đ/g, 'd');

const matchesSearch = (term: string, values: (string | null | undefined)[]) =>
  values.some(value => value && normalizeSearch(value).includes(term));

function usePagination<T>(rows: T[]) {
  const [requestedPage, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const pageCount = Math.max(1, Math.ceil(rows.length / pageSize));
  const page = Math.min(requestedPage, pageCount);
  const start = (page - 1) * pageSize;

  useEffect(() => {
    if (requestedPage !== page) setPage(page);
  }, [requestedPage, page]);

  return {
    rows: rows.slice(start, start + pageSize), page, pageCount, pageSize, total: rows.length,
    setPage,
    changePageSize: (size: number) => {
      setPageSize(size);
      setPage(1);
    },
  };
}

type Pagination = Pick<ReturnType<typeof usePagination>, 'page' | 'pageCount' | 'pageSize' | 'total' | 'setPage' | 'changePageSize'>;

function TablePagination({ label, pagination }: { label: string; pagination: Pagination }) {
  const { page, pageCount, pageSize, total, setPage, changePageSize } = pagination;
  const first = total ? (page - 1) * pageSize + 1 : 0;
  const last = Math.min(page * pageSize, total);

  return (
    <nav aria-label={label} className="flex flex-wrap items-center justify-between gap-3 border-t border-border p-4 text-xs text-muted-foreground">
      <span>Hiển thị {first}–{last} / {total}</span>
      <div className="flex flex-wrap items-center gap-2">
        <label className="flex items-center gap-2">
          <span>Số dòng/trang</span>
          <select value={pageSize} onChange={event => changePageSize(Number(event.target.value))}
            className="rounded-lg border border-border bg-background px-2 py-1.5 text-foreground">
            {[10, 20, 50].map(size => <option key={size} value={size}>{size}</option>)}
          </select>
        </label>
        <button type="button" aria-label="Trang trước" disabled={page <= 1} className={ghostBtn} onClick={() => setPage(page - 1)}>
          <ChevronLeft className="h-4 w-4" aria-hidden="true" />
        </button>
        <span className="whitespace-nowrap font-medium text-foreground">Trang {page}/{pageCount}</span>
        <button type="button" aria-label="Trang sau" disabled={page >= pageCount} className={ghostBtn} onClick={() => setPage(page + 1)}>
          <ChevronRight className="h-4 w-4" aria-hidden="true" />
        </button>
      </div>
    </nav>
  );
}

function SearchInput({ label, placeholder, value, onChange }: { label: string; placeholder: string; value: string; onChange: (value: string) => void }) {
  return (
    <div className="relative w-full sm:max-w-md">
      <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" aria-hidden="true" />
      <input type="search" aria-label={label} placeholder={placeholder} value={value}
        onChange={event => onChange(event.target.value)} className={`${field} pl-9`} />
    </div>
  );
}

// Lấy thông điệp lỗi hiển thị.
const errorText = (e: unknown) =>
  (e as { response?: { data?: { message?: string } }; message?: string })?.response?.data?.message ||
  (e as Error)?.message ||
  'Không thực hiện được yêu cầu.';

// Ngày theo giờ địa phương (không đổi sang UTC để tránh lệch ngày).
const pad = (n: number) => String(n).padStart(2, '0');
// Trả về ngày hôm nay dạng yyyy-mm-dd.
const todayDate = () => {
  const d = new Date();
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
};
// Thời hạn mặc định của hình phạt là hôm nay.
const defaultUntil = () => todayDate();

// Ghép ngày người dùng chọn với giờ hiện tại (giờ địa phương), trả về ISO.
const untilWithCurrentTime = (date: string) => {
  const [y, m, d] = date.split('-').map(Number);
  const now = new Date();
  return new Date(y, m - 1, d, now.getHours(), now.getMinutes(), now.getSeconds()).toISOString();
};


// Trang xử lý vi phạm: tố cáo, quyết định xử lý và khiếu nại.
function ReportCategories({ report }: { report: AdminReportDto }) {
  if (!report.categories?.length) return <span className="text-muted-foreground">Chưa phân loại</span>;

  return (
    <ul aria-label="Loại tố cáo" className="flex flex-wrap gap-1">
      {report.categories.map(category => (
        <li key={category.id ?? category.code} title={category.description} className={`${badge} border-border bg-muted text-foreground`}>
          {category.name}
        </li>
      ))}
    </ul>
  );
}

export function Moderation() {
  const client = useQueryClient();
  const [filter, setFilter] = useState<ReportStatus | ''>(ReportStatus.Pending);
  const [selected, setSelected] = useState<AdminReportDto | null>(null);
  const [status, setStatus] = useState<ReviewReportRequest['status']>(ReportStatus.Accepted);
  const [reason, setReason] = useState('');
  const [restriction, setRestriction] = useState<UserStatus.Banned | UserStatus.Suspended>(UserStatus.Suspended);
  const [until, setUntil] = useState(defaultUntil);
  const [notice, setNotice] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
  const [appeal, setAppeal] = useState<SanctionAppeal | null>(null);
  const [appealStatus, setAppealStatus] = useState<AppealStatus>(AppealStatus.Accepted);
  const [appealReason, setAppealReason] = useState('');
  const [replayMatch, setReplayMatch] = useState<string | null>(null);
  const [historySearch, setHistorySearch] = useState('');
  const [appealSearch, setAppealSearch] = useState('');

  // Tự làm mới để tố cáo mới hiện ra ngay mà không cần tải lại trang.
  const reports = useQuery({
    queryKey: ['admin-reports', filter],
    queryFn: () => adminApi.getReports(filter || undefined),
    refetchInterval: 5000,
    refetchIntervalInBackground: false,
  });
  const appeals = useQuery({
    queryKey: ['admin-appeals'],
    queryFn: async () => (await apiClient.get<SanctionAppeal[]>('/api/Admin/appeals')).data,
  });
  const decisions = useQuery({
    queryKey: ['admin-sanctions'],
    queryFn: async () => (await apiClient.get<SanctionDecision[]>('/api/Admin/sanctions')).data,
  });
  const historyTerm = normalizeSearch(historySearch);
  const allDecisions = decisions.data ?? [];
  const matchingDecisions = historyTerm ? allDecisions.filter(d => matchesSearch(historyTerm, [
    d.playerName, d.userId, d.actorDisplayName, restrictionLabel[d.restriction] ?? d.restriction,
    d.reason, decisionStatus(d).label, d.revocationReason, d.reportMatchId,
    formatTime(d.createdAt), d.expiresAt ? formatTime(d.expiresAt) : 'Không thời hạn', formatTime(d.revokedAt),
  ])) : allDecisions;
  const decisionsById = new Map(allDecisions.map(d => [d.sanctionId, d]));
  const allAppeals = appeals.data ?? [];
  const appealTerm = normalizeSearch(appealSearch);
  const matchingAppeals = appealTerm ? allAppeals.filter(a => {
    const d = decisionsById.get(a.sanctionId);
    return matchesSearch(appealTerm, [
      a.playerName || d?.playerName, a.userId, a.sanctionId, a.appealId, a.statement,
      a.reviewerDisplayName, a.decisionReason, appealStatusLabel[a.status] ?? a.status,
      formatTime(a.createdAt), formatTime(a.updatedAt), d?.actorDisplayName, d?.reason,
      d ? restrictionLabel[d.restriction] ?? d.restriction : null, d?.reportMatchId,
    ]);
  }) : allAppeals;
  const reportPagination = usePagination(reports.data ?? []);
  const appealPagination = usePagination(matchingAppeals);
  const historyPagination = usePagination(matchingDecisions);

  // Làm mới các danh sách liên quan sau khi dữ liệu thay đổi.
  const invalidate = () => {
    ['admin-reports', 'admin-appeals', 'admin-sanctions', 'admin-users'].forEach((key) =>
      client.invalidateQueries({ queryKey: [key] }),
    );
  };

  const review = useMutation({
    mutationFn: (request: ReviewReportRequest) => adminApi.reviewReport(request),
    onSuccess: () => {
      setSelected(null);
      setNotice({ type: 'success', text: 'Đã ghi kết luận và lịch sử xử lý.' });
      invalidate();
    },
    onError: (e) => setNotice({ type: 'error', text: errorText(e) }),
  });

  const reviewAppeal = useMutation({
    mutationFn: async () =>
      apiClient.post(`/api/Admin/appeals/${appeal!.appealId}/review`, { status: appealStatus, reason: appealReason }),
    onSuccess: () => {
      setAppeal(null);
      setNotice({ type: 'success', text: 'Đã xử lý khiếu nại.' });
      invalidate();
    },
    onError: (e) => setNotice({ type: 'error', text: errorText(e) }),
  });

  // Mở tố cáo để xem xét.
  const openReport = (report: AdminReportDto) => {
    setSelected(report);
    setReason('');
    setStatus(ReportStatus.Accepted);
    setUntil(defaultUntil());
  };

  // Mở khiếu nại để giải quyết.
  const openAppeal = (item: SanctionAppeal) => {
    setAppeal(item);
    setAppealReason('');
    setAppealStatus(AppealStatus.Accepted);
  };

  // Mở hộp thoại xem replay của trận đấu.
  const runReplay = (matchId: string) => setReplayMatch(matchId);

  return (
    <div className="space-y-6">
      {/* Title */}
      <PageHeader
        icon={ShieldAlert}
        title="Xử lý vi phạm"
        subtitle="Tiếp nhận tố cáo, ra quyết định xử lý và giải quyết khiếu nại"
      />

      {/* Notification Banner */}
      {notice && (
        <div
          role="status"
          className={`p-3.5 rounded-lg flex items-center justify-between text-xs font-medium border ${
            notice.type === 'success'
              ? 'bg-emerald-500/10 text-emerald-600 border-emerald-500/20'
              : 'bg-rose-500/10 text-rose-600 border-rose-500/20'
          }`}
        >
          <span>{notice.text}</span>
          <button onClick={() => setNotice(null)} className="p-1 hover:opacity-80" aria-label="Đóng thông báo">
            <X className="w-3.5 h-3.5" />
          </button>
        </div>
      )}

      {/* Toolbar */}
      <div className="bg-card border border-border rounded-xl p-4 flex flex-col md:flex-row items-center justify-between gap-4">
        <p className="text-xs text-muted-foreground">Danh sách tố cáo theo trạng thái xử lý</p>
        <div className="flex items-center gap-2 w-full md:w-auto">
          <select
            value={filter}
            aria-label="Lọc trạng thái tố cáo"
            onChange={(e) => {
              setFilter(e.target.value as ReportStatus | '');
              reportPagination.setPage(1);
            }}
            className="bg-background border border-border rounded-lg text-xs text-foreground px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary"
          >
            <option value="">Tất cả tố cáo</option>
            {Object.values(ReportStatus).map((s) => (
              <option key={s} value={s}>
                {reportStatusLabel[s]}
              </option>
            ))}
          </select>
          <button onClick={invalidate} className={`${ghostBtn} inline-flex items-center gap-1.5`}>
            <RefreshCw className="w-3.5 h-3.5" />
            Làm mới
          </button>
        </div>
      </div>

      {reports.error && <p role="alert" className="text-xs text-rose-600">{errorText(reports.error)}</p>}

      {/* Reports Table */}
      <div className="bg-card border border-border rounded-xl shadow-sm overflow-hidden">
        <div className="overflow-x-auto">
          <table aria-label="Tố cáo" className="w-full text-left text-xs">
            <thead className="bg-background/60 border-b border-border text-muted-foreground uppercase tracking-wider text-[11px] font-semibold">
              <tr>
                <th className={tableHead}>Người gửi → Bị tố cáo</th>
                <th className={tableHead}>Trận / bằng chứng</th>
                <th className={tableHead}>Nội dung</th>
                <th className={tableHead}>Trạng thái</th>
                <th className="py-3.5 px-4 text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {reportPagination.rows.map((r) => (
                <tr key={`${r.matchId}-${r.reporterId}-${r.reportedPlayerId}`} className="hover:bg-muted/50 transition-colors">
                  <td className="py-3 px-4">
                    <div className="font-semibold text-foreground">{r.reporterName}</div>
                    <div className="text-muted-foreground">→ {r.reportedPlayerName}</div>
                  </td>
                  <td className="py-3 px-4">
                    <div className="font-mono text-[11px] text-muted-foreground">{r.matchId}</div>
                    {r.replayUrl && (
                      <button className={`${smallBtn} mt-1.5`} onClick={() => runReplay(r.matchId)}>
                        Xem replay
                      </button>
                    )}
                  </td>
                  <td className="py-3 px-4 max-w-sm">
                    <ReportCategories report={r} />
                    <p className="mt-1.5 whitespace-pre-wrap text-foreground">{r.reason}</p>
                  </td>
                  <td className="py-3 px-4">
                    <span className={`${badge} ${statusTone[r.status] ?? ''}`}>
                      {reportStatusLabel[r.status as ReportStatus] ?? r.status}
                    </span>
                    {r.decisionReason && (
                      <div className="mt-1.5 text-muted-foreground whitespace-pre-wrap">{r.decisionReason}</div>
                    )}
                  </td>
                  <td className="py-3 px-4 text-right">
                    {[ReportStatus.Pending, ReportStatus.Checking].includes(r.status as ReportStatus) && (
                      <button className={primaryBtn} onClick={() => openReport(r)}>
                        Xem xét
                      </button>
                    )}
                  </td>
                </tr>
              ))}
              {!reports.isError && !reportPagination.rows.length && (
                <tr>
                  <td colSpan={5} className="py-8 px-4 text-center text-muted-foreground">
                    {reports.isLoading ? 'Đang tải tố cáo…' : 'Không có tố cáo phù hợp.'}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <TablePagination label="Phân trang tố cáo" pagination={reportPagination} />
      </div>

      {/* Appeals */}
      <div>
        <h2 className="text-lg font-bold font-display text-foreground mb-3">Khiếu nại</h2>
        {appeals.error && <p role="alert" className="text-xs text-rose-600">{errorText(appeals.error)}</p>}
        <div className="bg-card border border-border rounded-xl shadow-sm overflow-hidden">
          <div className="flex flex-wrap items-center justify-between gap-3 p-4">
            <SearchInput label="Tìm kiếm khiếu nại" placeholder="Tìm theo tên, ID, người duyệt, nội dung..." value={appealSearch}
              onChange={value => { setAppealSearch(value); appealPagination.setPage(1); }} />
            {appealTerm && appeals.data && <span role="status" className="text-xs text-muted-foreground">
              {matchingAppeals.length}/{allAppeals.length} khiếu nại
            </span>}
          </div>
          <div className="overflow-x-auto">
            <table aria-label="Khiếu nại" className="w-full min-w-[1650px] table-fixed text-left text-xs">
              <thead className="bg-background/60 border-b border-border text-muted-foreground uppercase tracking-wider text-[11px] font-semibold">
                <tr>
                  <th scope="col" className={`${tableHead} w-[8%]`}>Tên người chơi</th>
                  <th scope="col" className={`${tableHead} w-[10%]`}>ID người chơi</th>
                  <th scope="col" className={`${tableHead} w-[13%]`}>Quyết định gốc</th>
                  <th scope="col" className={`${tableHead} w-[9%]`}>Người quyết định</th>
                  <th scope="col" className={`${tableHead} w-[11%]`}>Nội dung khiếu nại</th>
                  <th scope="col" className={`${tableHead} w-[8%]`}>Thời điểm gửi</th>
                  <th scope="col" className={`${tableHead} w-[9%]`}>Người duyệt</th>
                  <th scope="col" className={`${tableHead} w-[8%]`}>Trạng thái</th>
                  <th scope="col" className={`${tableHead} w-[10%]`}>Kết luận khiếu nại</th>
                  <th scope="col" className="w-[6%] py-3.5 px-3 text-left">Replay</th>
                  <th scope="col" className="py-3.5 px-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {appealPagination.rows.map((a) => {
                  const d = decisionsById.get(a.sanctionId);
                  const playerName = a.playerName || d?.playerName;
                  const canReview = a.status === AppealStatus.Pending || a.status === AppealStatus.Checking;
                  return (
                    <tr key={a.appealId} className="hover:bg-muted/50 transition-colors align-top">
                      <td className={`py-3 px-4 [overflow-wrap:anywhere] font-semibold ${playerName ? 'text-foreground' : 'text-muted-foreground'}`}>
                        {playerName || 'Chưa có tên'}
                      </td>
                      <td className="py-3 px-4 break-all font-mono text-[11px] text-foreground">{a.userId}</td>
                      <td className="py-3 px-4 [overflow-wrap:anywhere]">
                        <div className="font-semibold text-foreground">
                          {d ? restrictionLabel[d.restriction] ?? d.restriction : '—'}
                        </div>
                        {d && <>
                          <div className="mt-1 whitespace-pre-wrap text-foreground">{d.reason}</div>
                          <div className="mt-1 text-muted-foreground">{d.expiresAt ? formatTime(d.expiresAt) : 'Không thời hạn'}</div>
                          <div className="mt-1 text-muted-foreground">{decisionStatus(d).label}</div>
                        </>}
                        <div title="ID quyết định" className="mt-1 break-all font-mono text-[11px] text-muted-foreground">{a.sanctionId}</div>
                      </td>
                      <td className="py-3 px-4 [overflow-wrap:anywhere] text-foreground">{d?.actorDisplayName || '—'}</td>
                      <td className="py-3 px-4 whitespace-pre-wrap [overflow-wrap:anywhere] text-foreground">{a.statement}</td>
                      <td className="py-3 px-4 text-foreground">{formatTime(a.createdAt)}</td>
                      <td className="py-3 px-4 [overflow-wrap:anywhere] text-foreground">{a.reviewerDisplayName || '—'}</td>
                      <td className="py-3 px-4">
                        <span className={`${badge} ${statusTone[a.status] ?? ''}`}>
                          {appealStatusLabel[a.status] ?? a.status}
                        </span>
                      </td>
                      <td className="py-3 px-4 [overflow-wrap:anywhere] text-muted-foreground">
                        {a.decisionReason || a.reviewerId ? (
                          <>
                            {a.decisionReason && <div className="whitespace-pre-wrap text-foreground">{a.decisionReason}</div>}
                            {a.reviewerId && <div className="mt-1">{formatTime(a.updatedAt)}</div>}
                          </>
                        ) : '—'}
                      </td>
                      <td className="py-3 px-3 text-muted-foreground">
                        {d?.reportMatchId ? (
                          <button type="button" className={`${smallBtn} whitespace-nowrap`} title={`Trận ${d.reportMatchId}`}
                            onClick={() => runReplay(d.reportMatchId!)}>Xem replay</button>
                        ) : '—'}
                      </td>
                      <td className="py-3 px-3 text-right">
                        {canReview && (
                          <button className={primaryBtn} onClick={() => openAppeal(a)}>
                            Xem xét khiếu nại
                          </button>
                        )}
                      </td>
                    </tr>
                  );
                })}
                {!appeals.isError && !appealPagination.rows.length && (
                  <tr>
                    <td colSpan={11} className="py-8 px-4 text-center text-muted-foreground">
                      {appeals.isLoading ? 'Đang tải khiếu nại…' : allAppeals.length ? 'Không tìm thấy khiếu nại phù hợp.' : 'Chưa có khiếu nại.'}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
          <TablePagination label="Phân trang khiếu nại" pagination={appealPagination} />
        </div>
      </div>

      {/* Decision History */}
      <details className="bg-card border border-border rounded-xl shadow-sm overflow-hidden">
        <summary className="cursor-pointer p-4 text-sm font-semibold text-foreground">
          Lịch sử quyết định xử lý ({allDecisions.length})
        </summary>
        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-border p-4">
          <SearchInput label="Tìm kiếm lịch sử quyết định" placeholder="Tìm theo tên, ID, người quyết định, lý do..." value={historySearch}
            onChange={value => { setHistorySearch(value); historyPagination.setPage(1); }} />
          {historyTerm && decisions.data && <span role="status" className="text-xs text-muted-foreground">
            {matchingDecisions.length}/{allDecisions.length} quyết định
          </span>}
        </div>
        {decisions.error && <p role="alert" className="px-4 pb-3 text-xs text-rose-600">{errorText(decisions.error)}</p>}
        <div className="overflow-x-auto border-t border-border">
          <table aria-label="Lịch sử quyết định xử lý" className="w-full min-w-[1400px] table-fixed text-left text-xs">
            <thead className="bg-background/60 border-b border-border text-muted-foreground uppercase tracking-wider text-[11px] font-semibold">
              <tr>
                <th scope="col" className={`${tableHead} w-[11%]`}>Tên người chơi</th>
                <th scope="col" className={`${tableHead} w-[12%]`}>ID người chơi</th>
                <th scope="col" className={`${tableHead} w-[9%]`}>Hình thức xử lý</th>
                <th scope="col" className={`${tableHead} w-[11%]`}>Lý do xử lý</th>
                <th scope="col" className={`${tableHead} w-[12%]`}>Người quyết định</th>
                <th scope="col" className={`${tableHead} w-[9%]`}>Thời điểm xử lý</th>
                <th scope="col" className={`${tableHead} w-[9%]`}>Thời hạn</th>
                <th scope="col" className={`${tableHead} w-[9%]`}>Trạng thái</th>
                <th scope="col" className={`${tableHead} w-[10%]`}>Thông tin thu hồi</th>
                <th scope="col" className={tableHead}>Replay</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {historyPagination.rows.map((d) => {
                const state = decisionStatus(d);
                return (
                  <tr key={d.sanctionId} className="align-top hover:bg-muted/50 transition-colors">
                    <td className={`py-3 px-4 [overflow-wrap:anywhere] font-semibold ${d.playerName ? 'text-foreground' : 'text-muted-foreground'}`}>
                      {d.playerName || 'Chưa có tên'}
                    </td>
                    <td className="py-3 px-4 break-all font-mono text-[11px] text-foreground">{d.userId}</td>
                    <td className="py-3 px-4 font-semibold text-foreground">{restrictionLabel[d.restriction] ?? d.restriction}</td>
                    <td className="py-3 px-4 whitespace-pre-wrap [overflow-wrap:anywhere] text-foreground">{d.reason}</td>
                    <td className="py-3 px-4 [overflow-wrap:anywhere] text-foreground">{d.actorDisplayName || '—'}</td>
                    <td className="py-3 px-4 text-foreground">{formatTime(d.createdAt)}</td>
                    <td className="py-3 px-4 text-muted-foreground">{d.expiresAt ? formatTime(d.expiresAt) : 'Không thời hạn'}</td>
                    <td className="py-3 px-4">
                      <span className={`${badge} ${state.tone}`}>{state.label}</span>
                    </td>
                    <td className="py-3 px-4 text-muted-foreground">
                      {d.revokedAt ? (
                        <>
                          <div>{formatTime(d.revokedAt)}</div>
                          {d.revocationReason && <div className="mt-1 whitespace-pre-wrap [overflow-wrap:anywhere] text-foreground">{d.revocationReason}</div>}
                        </>
                      ) : '—'}
                    </td>
                    <td className="py-3 px-4 text-muted-foreground">
                      {d.reportMatchId ? (
                        <button type="button" className={`${smallBtn} whitespace-nowrap`} title={`Trận ${d.reportMatchId}`}
                          onClick={() => runReplay(d.reportMatchId!)}>Xem replay</button>
                      ) : '—'}
                    </td>
                  </tr>
                );
              })}
              {!decisions.isError && !historyPagination.rows.length && (
                <tr>
                  <td colSpan={10} className="py-8 px-4 text-center text-muted-foreground">
                    {decisions.isLoading ? 'Đang tải lịch sử xử lý…' : allDecisions.length ? 'Không tìm thấy quyết định phù hợp.' : 'Chưa có quyết định xử lý.'}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <TablePagination label="Phân trang lịch sử quyết định" pagination={historyPagination} />
      </details>

      {/* Report review dialog */}
      {selected && (
        <div className="fixed inset-0 !m-0 z-50 bg-slate-900/30 backdrop-blur-[2px] flex items-center justify-center p-4">
          <form
            className="bg-card border border-border rounded-xl shadow-lg p-6 space-y-4 w-full max-w-xl max-h-[90vh] overflow-auto"
            onSubmit={(e) => {
              e.preventDefault();
              if (restriction === UserStatus.Suspended && status === ReportStatus.Accepted) {
                if (!until || until < todayDate()) {
                  setNotice({ type: 'error', text: 'Thời hạn đình chỉ phải từ hôm nay trở đi.' });
                  return;
                }
              }
              review.mutate({
                reporterId: selected.reporterId,
                reportedPlayerId: selected.reportedPlayerId,
                matchId: selected.matchId,
                status,
                decisionReason: reason,
                banReportedPlayer: status === ReportStatus.Accepted,
                banReason: reason,
                restriction,
                bannedUntil: restriction === UserStatus.Suspended && until ? untilWithCurrentTime(until) : null,
              });
            }}
          >
            <h2 className="text-lg font-bold font-display text-foreground">Xử lý tố cáo</h2>
            <ReportCategories report={selected} />
            <p className="text-xs text-muted-foreground whitespace-pre-wrap">{selected.reason}</p>

            <label className="block space-y-1 text-xs font-medium text-foreground">
              Kết quả
              <select className={field} value={status} onChange={(e) => setStatus(e.target.value as ReviewReportRequest['status'])}>
                <option value={ReportStatus.Accepted}>Chấp nhận tố cáo</option>
                <option value={ReportStatus.Declined}>Từ chối tố cáo</option>
              </select>
            </label>

            <label className="block space-y-1 text-xs font-medium text-foreground">
              Căn cứ và lý do quyết định
              <textarea
                className={field}
                required
                minLength={3}
                maxLength={2000}
                rows={3}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
            </label>

            {status === ReportStatus.Accepted && (
              <div className="grid gap-3 md:grid-cols-2">
                <label className="block space-y-1 text-xs font-medium text-foreground">
                  Hình thức
                  <select
                    className={field}
                    value={restriction}
                    onChange={(e) => setRestriction(e.target.value as UserStatus.Banned | UserStatus.Suspended)}
                  >
                    <option value={UserStatus.Suspended}>Đình chỉ tài khoản</option>
                    <option value={UserStatus.Banned}>Cấm tài khoản</option>
                  </select>
                </label>
                {restriction === UserStatus.Suspended ? (
                  <label className="block space-y-1 text-xs font-medium text-foreground">
                    Ngày hết đình chỉ
                    <DateField
                      className={field}
                      required
                      min={todayDate()}
                      value={until}
                      onChange={setUntil}
                    />
                  </label>
                ) : (
                  <div className="space-y-1 text-xs font-medium text-foreground">
                    <span>Thời hạn</span>
                    <p className="rounded-lg border border-rose-500/20 bg-rose-500/10 px-3 py-2.5 text-rose-600">
                      Cấm vĩnh viễn
                    </p>
                  </div>
                )}
              </div>
            )}

            <div className="flex justify-end gap-3 pt-2">
              <button type="button" className={ghostBtn} disabled={review.isPending} onClick={() => setSelected(null)}>
                Đóng
              </button>
              <button className={primaryBtn} disabled={review.isPending}>
                Lưu quyết định
              </button>
            </div>
          </form>
        </div>
      )}

      {/* Appeal review dialog */}
      {appeal && (
        <div className="fixed inset-0 !m-0 z-50 bg-slate-900/30 backdrop-blur-[2px] flex items-center justify-center p-4">
          <form
            className="bg-card border border-border rounded-xl shadow-lg p-6 space-y-4 w-full max-w-xl"
            onSubmit={(e) => {
              e.preventDefault();
              reviewAppeal.mutate();
            }}
          >
            <h2 className="text-lg font-bold font-display text-foreground">Xem xét khiếu nại</h2>
            <p className="text-xs text-foreground whitespace-pre-wrap">{appeal.statement}</p>

            <label className="block space-y-1 text-xs font-medium text-foreground">
              Kết quả
              <select className={field} value={appealStatus} onChange={(e) => setAppealStatus(e.target.value as AppealStatus)}>
                <option value={AppealStatus.Checking}>Đang xem xét</option>
                <option value={AppealStatus.Accepted}>Chấp nhận, thu hồi quyết định liên quan</option>
                <option value={AppealStatus.Declined}>Từ chối</option>
              </select>
            </label>

            <label className="block space-y-1 text-xs font-medium text-foreground">
              Lý do
              <textarea
                className={field}
                required
                minLength={3}
                maxLength={2000}
                rows={3}
                value={appealReason}
                onChange={(e) => setAppealReason(e.target.value)}
              />
            </label>

            <p className="text-xs text-muted-foreground">
              Chấp nhận chỉ thu hồi quyết định gắn với khiếu nại này. Các quyết định khác còn hiệu lực được giữ nguyên.
            </p>

            <div className="flex justify-end gap-3 pt-2">
              <button type="button" className={ghostBtn} disabled={reviewAppeal.isPending} onClick={() => setAppeal(null)}>
                Đóng
              </button>
              <button className={primaryBtn} disabled={reviewAppeal.isPending}>
                Lưu quyết định
              </button>
            </div>
          </form>
        </div>
      )}
      {replayMatch && <ReplayLaunchDialog key={replayMatch} matchId={replayMatch} onClose={() => setReplayMatch(null)} />}
    </div>
  );
}

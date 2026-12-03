import { FormEvent, useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '../../../api/client';
import { badgeBase, btnGhost, btnPrimary, card, fieldLabel, inputClass, notice, sectionTitle, tone } from '../../../shared/ui/adminStyles';
import type { Evidence, Review, Session, Shot, Split, Tier } from '../expertReviewData';
import { codes, errorText, splitNames, tierNames } from '../expertReviewData';
import { ShotEvidence } from './ShotEvidence';

const incompleteReviewMessage = 'Hãy xác nhận phiên người thật, người đánh giá, bằng chứng và ít nhất một nhãn.';
// Tạo phiếu đánh giá trống.
const blank = (): Review => ({
  expectedVersion: 0, tier: null, split: null, expertName: '', observation: '',
  confirmedHumanSession: false, shotLabels: [],
});
// Định dạng ngày giờ theo tiếng Việt.
const dateTime = (value: string) => new Date(value).toLocaleString('vi-VN');

// Kiểm tra cú đánh có thể gán nhãn với mã lỗi này không.
function canLabelShot(shot: Shot, code: string) {
  return code !== 'DinkTooHigh' || (shot.kind === 'Dink' && shot.netClearance != null);
}

// Form để chuyên gia đánh giá và gán nhãn cho cú đánh.
export function ExpertReviewForm() {
  const client = useQueryClient();
  const [page, setPage] = useState(1);
  const [player, setPlayer] = useState('');
  const [selected, setSelected] = useState<string | null>(null);
  const [review, setReview] = useState<Review>(blank);
  const [shotId, setShotId] = useState('');
  const [code, setCode] = useState('Early');
  const [present, setPresent] = useState('');
  const [note, setNote] = useState('');
  const [message, setMessage] = useState('');

  const sessions = useQuery({
    queryKey: ['expert-sessions', player, page],
    queryFn: async () =>
      (await apiClient.get<Session[]>('/api/Admin/coaching/sessions', { params: { playerId: player || undefined, page } })).data,
  });
  const detail = useQuery({
    queryKey: ['expert-evidence', selected],
    queryFn: async () => (await apiClient.get<Evidence>(`/api/Admin/coaching/sessions/${selected}`)).data,
    enabled: selected !== null,
  });

  useEffect(() => {
    const latest = detail.data?.latestReview;
    setReview(latest ? { ...latest.review, expectedVersion: latest.version, confirmedHumanSession: false } : blank());
    setShotId(detail.data?.shots[0]?.shotId || '');
    setNote('');
    setPresent('');
  }, [detail.data]);

  const shot = detail.data?.shots.find((x) => x.shotId === shotId);
  const labelBlocked = !shot || !canLabelShot(shot, code);

  // Thêm một nhãn lỗi vào phiếu đánh giá.
  const addLabel = () => {
    if (!shot || !present || note.trim().length < 3) return;
    setReview((previous) => ({
      ...previous,
      shotLabels: [
        ...previous.shotLabels.filter((x) => x.shotId !== shotId || x.code !== code),
        { shotId, code, present: present === 'yes', evidence: note.trim() },
      ],
    }));
    setNote('');
    setPresent('');
  };

  const save = useMutation({
    mutationFn: async () => apiClient.post(`/api/Admin/coaching/sessions/${selected}/review`, review),
    onSuccess: async () => {
      setMessage('Đã lưu phiên bản đánh giá của chuyên gia.');
      await client.invalidateQueries({ queryKey: ['expert-sessions'] });
      await client.invalidateQueries({ queryKey: ['expert-evidence', selected] });
    },
    onError: (error) => setMessage(errorText(error)),
  });

  const download = useMutation({
    mutationFn: async (kind: 'tier' | 'coaching') => {
      const response = await apiClient.get<Blob>(`/api/Admin/coaching/dataset/${kind}`, { responseType: 'blob' });
      const url = URL.createObjectURL(response.data);
      const anchor = document.createElement('a');
      anchor.href = url;
      const file = String(response.headers['content-disposition'] || '').match(/filename="?([^";]+)/)?.[1];
      anchor.download = file || `pickleverse-${kind}.json`;
      anchor.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
      return response.headers['x-dataset-sha256'];
    },
    onSuccess: (digest) => setMessage(digest ? `Đã xuất dữ liệu. SHA-256 ${digest}` : 'Đã xuất dữ liệu.'),
    onError: (error) => setMessage(errorText(error)),
  });

  // MSG64 (SRS FR-33): tell the reviewer what is still missing instead of only disabling the save button.
  const reviewComplete =
    review.confirmedHumanSession &&
    review.expertName.trim().length >= 3 &&
    !!review.split &&
    review.observation.trim().length >= 3 &&
    (!!review.tier || review.shotLabels.length > 0);
  // Gửi phiếu đánh giá.
  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (reviewComplete) save.mutate();
  };

  return (
    <div className="space-y-6">
      <div className="bg-card border border-border rounded-xl p-4 flex flex-col md:flex-row md:items-center justify-between gap-3">
        <p className="text-xs text-muted-foreground">
          Chọn phiên đã đồng bộ đầy đủ. Mọi phiên của một người phải dùng cùng nhóm dữ liệu.
        </p>
        <div className="flex flex-wrap gap-2">
          <button className={btnGhost} disabled={download.isPending} onClick={() => download.mutate('tier')}>
            Xuất dataset trình độ
          </button>
          <button className={btnGhost} disabled={download.isPending} onClick={() => download.mutate('coaching')}>
            Xuất dataset lỗi kỹ thuật
          </button>
        </div>
      </div>

      {message && (
        <div role="status" className={`${notice(message.startsWith('Đã') ? 'success' : 'error')} break-all`}>
          <span>{message}</span>
        </div>
      )}

      <div className="grid gap-5 lg:grid-cols-[300px_1fr]">
        {/* Session list */}
        <section className={`${card} space-y-3 self-start`}>
          <div className="flex items-center justify-between">
            <h2 className={sectionTitle}>Phiên luyện tập</h2>
          </div>
          <div className="flex flex-wrap gap-2">
            {selected && (
              <button
                className={btnGhost}
                onClick={() => {
                  setPlayer(detail.data?.session.playerId || '');
                  setPage(1);
                }}
              >
                Cùng người chơi
              </button>
            )}
            {player && (
              <button
                className={btnGhost}
                onClick={() => {
                  setPlayer('');
                  setPage(1);
                }}
              >
                Bỏ lọc người chơi
              </button>
            )}
          </div>

          {sessions.error && <p role="alert" className="text-xs text-rose-600">{errorText(sessions.error)}</p>}
          {sessions.isLoading && <p className="text-xs text-muted-foreground">Đang tải…</p>}
          {sessions.data?.length === 0 && (
            <p className="text-xs text-muted-foreground">Chưa có phiên đủ bằng chứng để gán nhãn.</p>
          )}

          <div className="max-h-[520px] space-y-2 overflow-y-auto pr-1">
            {sessions.data?.map((session) => (
              <button
                key={session.batchId}
                type="button"
                onClick={() => setSelected(session.batchId)}
                className={`block w-full rounded-lg border p-3 text-left transition-colors ${
                  selected === session.batchId ? 'border-primary bg-primary/5' : 'border-border hover:bg-muted/50'
                }`}
              >
                <span className="block text-xs font-semibold text-foreground">
                  {session.playerName} · {session.lessonTitle}
                </span>
                <span className="block text-[11px] text-muted-foreground mt-0.5">{dateTime(session.completedAt)}</span>
                <span
                  className={`${badgeBase} mt-2 ${session.reviewedVersion ? tone.emerald : tone.amber}`}
                >
                  {session.reviewedVersion ? `Đánh giá v${session.reviewedVersion}` : 'Chờ gán nhãn'}
                </span>
              </button>
            ))}
          </div>

          <div className="flex items-center justify-between pt-2 border-t border-border">
            <button className={btnGhost} disabled={page === 1} onClick={() => setPage(page - 1)}>
              Trước
            </button>
            <span className="text-xs text-muted-foreground">
              Trang <span className="font-semibold text-foreground">{page}</span>
            </span>
            <button className={btnGhost} disabled={sessions.data?.length !== 30} onClick={() => setPage(page + 1)}>
              Sau
            </button>
          </div>
        </section>

        {/* Review panel */}
        <section className={`${card} space-y-5`}>
          {detail.error && <p role="alert" className="text-xs text-rose-600">{errorText(detail.error)}</p>}
          {detail.isLoading && selected && <p className="text-xs text-muted-foreground">Đang tải bằng chứng…</p>}
          {!selected && (
            <div className="flex items-center justify-center py-16 text-sm text-muted-foreground">
              Chọn một phiên để xem cú đánh và gán nhãn.
            </div>
          )}

          {detail.data && (
            <form onSubmit={submit} className="space-y-5">
              <div>
                <h2 className={sectionTitle}>{detail.data.session.lessonTitle}</h2>
                <p className="text-xs text-muted-foreground mt-1">
                  {detail.data.session.playerName} · {detail.data.shots.length} cơ hội ghi nhận · Game {detail.data.gameVersion}
                </p>
                <p className="font-mono text-[11px] text-muted-foreground break-all mt-1">
                  Phiên {detail.data.session.sessionId} · Danh mục {detail.data.session.catalogVersion}
                </p>
                {detail.data.latestReview && (
                  <p className="text-xs text-muted-foreground mt-1">
                    Đánh giá v{detail.data.latestReview.version} · {detail.data.latestReview.review.expertName} ·{' '}
                    {dateTime(detail.data.latestReview.createdAt)}
                  </p>
                )}
              </div>

              <div className="grid gap-4 md:grid-cols-2">
                <label className={fieldLabel}>
                  Tên chuyên gia
                  <input
                    className={inputClass}
                    required
                    minLength={3}
                    maxLength={120}
                    value={review.expertName}
                    onChange={(e) => setReview({ ...review, expertName: e.target.value })}
                  />
                </label>
                <label className={fieldLabel}>
                  Nhóm dữ liệu
                  <select
                    className={inputClass}
                    required
                    value={review.split || ''}
                    onChange={(e) => setReview({ ...review, split: (e.target.value as Split) || null })}
                  >
                    <option value="">Chọn nhóm</option>
                    {Object.entries(splitNames).map(([value, label]) => (
                      <option key={value} value={value}>{label}</option>
                    ))}
                  </select>
                </label>
                <label className={fieldLabel}>
                  Trình độ đã quan sát
                  <select
                    className={inputClass}
                    value={review.tier || ''}
                    onChange={(e) => setReview({ ...review, tier: (e.target.value as Tier) || null })}
                  >
                    <option value="">Chưa đủ bằng chứng hoặc chỉ gán nhãn lỗi</option>
                    {Object.entries(tierNames).map(([value, label]) => (
                      <option key={value} value={value}>{label}</option>
                    ))}
                  </select>
                </label>
                <label className={fieldLabel}>
                  Quan sát và căn cứ
                  <textarea
                    className={inputClass}
                    rows={2}
                    required
                    minLength={3}
                    maxLength={2000}
                    value={review.observation}
                    onChange={(e) => setReview({ ...review, observation: e.target.value })}
                  />
                </label>
              </div>

              {/* Shot evidence */}
              <div className="space-y-3">
                <h3 className="text-sm font-semibold text-foreground">Bằng chứng theo cú đánh</h3>
                <select
                  className={inputClass}
                  value={shotId}
                  onChange={(e) => {
                    setShotId(e.target.value);
                    setNote('');
                    setPresent('');
                  }}
                >
                  {detail.data.shots.map((x) => (
                    <option value={x.shotId} key={x.shotId}>
                      #{x.sequence + 1} · {x.kind} · {x.outcome}
                    </option>
                  ))}
                </select>

                {shot && (
                  <div className="rounded-lg border border-border bg-background p-4 space-y-4">
                    <ShotEvidence shot={shot} />

                    <div className="grid gap-3 md:grid-cols-2">
                      <label className={fieldLabel}>
                        Loại lỗi
                        <select className={inputClass} value={code} onChange={(e) => setCode(e.target.value)}>
                          {Object.entries(codes).map(([key, label]) => (
                            <option
                              key={key}
                              value={key}
                              disabled={!canLabelShot(shot, key)}
                            >
                              {label}
                            </option>
                          ))}
                        </select>
                      </label>
                      <label className={fieldLabel}>
                        Quan sát
                        <select className={inputClass} value={present} onChange={(e) => setPresent(e.target.value)}>
                          <option value="">Chưa xác nhận</option>
                          <option value="yes">Có lỗi</option>
                          <option value="no">Không có lỗi</option>
                        </select>
                      </label>
                    </div>
                    <label className={fieldLabel}>
                      Căn cứ nhãn
                      <input className={inputClass} maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} />
                    </label>
                    <div className="flex justify-end">
                      <button
                        type="button"
                        className={btnPrimary}
                        onClick={addLabel}
                        disabled={!present || note.trim().length < 3 || labelBlocked}
                      >
                        Thêm nhãn vào bản đánh giá
                      </button>
                    </div>
                  </div>
                )}

                {review.shotLabels.length > 0 && (
                  <div className="space-y-2">
                    {review.shotLabels.map((label) => (
                      <div
                        key={`${label.shotId}-${label.code}`}
                        className="flex items-start justify-between gap-3 rounded-lg border border-border bg-background p-3"
                      >
                        <div className="text-xs text-foreground">
                          <span className="font-semibold">{codes[label.code]}</span>
                          <span
                            className={`${badgeBase} ml-2 ${label.present ? tone.rose : tone.emerald}`}
                          >
                            {label.present ? 'Có lỗi' : 'Không có lỗi'}
                          </span>
                          <p className="mt-1 text-muted-foreground">{label.evidence}</p>
                        </div>
                        <button
                          type="button"
                          className={btnGhost}
                          onClick={() =>
                            setReview({ ...review, shotLabels: review.shotLabels.filter((x) => x !== label) })
                          }
                        >
                          Bỏ nhãn
                        </button>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              <div className="border-t border-border pt-4 space-y-4">
                <label className="flex items-start gap-2 text-xs text-foreground">
                  <input
                    type="checkbox"
                    className="mt-0.5"
                    checked={review.confirmedHumanSession}
                    onChange={(e) => setReview({ ...review, confirmedHumanSession: e.target.checked })}
                  />
                  Tôi xác nhận phiên do người thật thực hiện và đã xem căn cứ cho các nhãn này.
                </label>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  {!reviewComplete ? (
                    <p className="text-xs text-rose-600" role="alert">
                      {incompleteReviewMessage}
                    </p>
                  ) : (
                    <span />
                  )}
                  <button className={btnPrimary} disabled={save.isPending || !reviewComplete}>
                    Lưu đánh giá chuyên gia
                  </button>
                </div>
              </div>
            </form>
          )}
        </section>
      </div>
    </div>
  );
}

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { apiClient } from '../../../api/client';
import {
  badgeBase, card, fieldLabel, inputClass, rowHover, sectionTitle, tableHead, th, td, tone,
} from '../../../shared/ui/adminStyles';
import type { DemoEvidence, DemoSession } from '../expertReviewData';
import { codes, errorText, formatMeasure, formatPoint, splitNames, tierNames } from '../expertReviewData';

// Hiển thị danh sách phiên mô phỏng để xem xét.
export function SimulatedSessions() {
  const [choice, setChoice] = useState('');
  const sessions = useQuery({
    queryKey: ['coaching-demo-sessions'],
    queryFn: async () => (await apiClient.get<DemoSession[]>('/api/Admin/coaching/demo-sessions')).data,
  });
  const selected = choice || sessions.data?.[0]?.sessionId || '';
  const detail = useQuery({
    queryKey: ['coaching-demo-evidence', selected],
    queryFn: async () =>
      (await apiClient.get<DemoEvidence>(`/api/Admin/coaching/demo-sessions/${encodeURIComponent(selected)}`)).data,
    enabled: selected !== '',
  });

  return (
    <section className={`${card} space-y-5`}>
      <div>
        <h2 className={sectionTitle}>Phiên mô phỏng</h2>
        <p className="text-xs text-muted-foreground mt-1">
          Dữ liệu minh họa, chỉ xem. Các phiên này được lưu riêng với phiên người thật.
        </p>
      </div>

      {sessions.error && <p role="alert" className="text-xs text-rose-600">{errorText(sessions.error)}</p>}
      {sessions.isLoading && <p className="text-xs text-muted-foreground">Đang tải danh sách…</p>}
      {sessions.data?.length === 0 && <p className="text-xs text-muted-foreground">Database này chưa nạp phiên mô phỏng.</p>}

      {Boolean(sessions.data?.length) && (
        <label className={`${fieldLabel} md:w-[28rem]`}>
          Chọn phiên ({sessions.data?.length} phiên)
          <select className={inputClass} value={selected} onChange={(event) => setChoice(event.target.value)}>
            {sessions.data?.map((session) => (
              <option key={session.sessionId} value={session.sessionId}>
                {session.playerCode} · {tierNames[session.tier]} · {splitNames[session.split]}
              </option>
            ))}
          </select>
        </label>
      )}

      {detail.error && <p role="alert" className="text-xs text-rose-600">{errorText(detail.error)}</p>}
      {selected && detail.isLoading && <p className="text-xs text-muted-foreground">Đang tải cú đánh…</p>}

      {detail.data && (
        <>
          <div className="flex flex-wrap items-center gap-2">
            <span className={`${badgeBase} ${tone.blue}`}>Volley</span>
            <span className={`${badgeBase} ${tone.neutral}`}>{detail.data.shots.length} lượt</span>
            <span className={`${badgeBase} ${tone.neutral}`}>{tierNames[detail.data.session.tier]}</span>
            <span className={`${badgeBase} ${tone.neutral}`}>{splitNames[detail.data.session.split]}</span>
            <span className="text-xs text-muted-foreground">
              Game {detail.data.gameVersion} · Có hỗ trợ tiếp xúc và tự ngắm
            </span>
          </div>
          <div className="overflow-x-auto rounded-lg border border-border">
            <table className="w-full whitespace-nowrap text-left text-xs">
              <thead className={tableHead}>
                <tr>
                  {['Lượt', 'Bấm / thả (s)', 'Sai lệch (s)', 'Kỹ thuật / mã nút', 'Vị trí trước hỗ trợ (m)', 'Kết quả', 'Hồi vị'].map(
                    (header) => (
                      <th key={header} scope="col" className={th}>
                        {header}
                      </th>
                    ),
                  )}
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {detail.data.shots.map((shot) => (
                  <tr key={shot.shotId} className={rowHover}>
                    <td className={`${td} font-mono`}>{shot.sequence + 1}</td>
                    <td className={`${td} font-mono`}>
                      {formatMeasure(shot.rawPressedAt)} / {formatMeasure(shot.rawReleasedAt)}
                    </td>
                    <td className={`${td} font-mono`}>{formatMeasure(shot.rawTimingError)}</td>
                    <td className={`${td} font-mono`}>
                      {shot.rawTechnique} / {shot.rawInputMask}
                    </td>
                    <td className={`${td} font-mono`}>{formatPoint(shot.rawPosition)}</td>
                    <td className={td}>
                      {shot.outcome === 'Contact' ? 'Có tiếp xúc bóng' : codes[shot.outcome] || shot.outcome}
                    </td>
                    <td className={td}>
                      {shot.recovered == null ? 'Chưa ghi nhận' : shot.recovered ? 'Đạt' : 'Chưa đạt'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  );
}

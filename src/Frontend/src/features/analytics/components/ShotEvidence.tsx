import { badgeBase, tone } from '../../../shared/ui/adminStyles';
import type { Shot } from '../expertReviewData';
import { formatMeasure, formatPoint } from '../expertReviewData';

const kvLabel = 'text-[11px] font-semibold uppercase tracking-wider text-muted-foreground';
const kvValue = 'text-xs text-foreground';

// Hiển thị bằng chứng (dữ liệu) của một cú đánh.
export function ShotEvidence({ shot }: { shot: Shot }) {
  return (
    <>
      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        <div>
          <p className={kvLabel}>Bấm / thả (giây)</p>
          <p className={`${kvValue} font-mono`}>
            {formatMeasure(shot.rawPressedAt)} / {formatMeasure(shot.rawReleasedAt)}
          </p>
        </div>
        <div>
          <p className={kvLabel}>Sai lệch thả nút (giây)</p>
          <p className={`${kvValue} font-mono`}>{formatMeasure(shot.rawTimingError)}</p>
        </div>
        <div>
          <p className={kvLabel}>Kỹ thuật / mã nút</p>
          <p className={`${kvValue} font-mono`}>
            {shot.rawTechnique || 'Chưa ghi nhận'} · {shot.rawInputMask ?? 'Chưa ghi nhận'}
          </p>
        </div>
        <div>
          <p className={kvLabel}>Hướng / lực</p>
          <p className={kvValue}>
            {shot.rawCrossCourt == null ? 'Chưa ghi nhận' : shot.rawCrossCourt ? 'Chéo' : 'Thẳng'} ·{' '}
            {shot.rawPower == null ? 'Chưa ghi nhận' : shot.rawPower ? 'Có' : 'Không'}
          </p>
        </div>
        <div>
          <p className={kvLabel}>Vị trí trước hỗ trợ (m)</p>
          <p className={`${kvValue} font-mono`}>{formatPoint(shot.rawPosition)}</p>
        </div>
        <div>
          <p className={kvLabel}>Điểm chạm (m)</p>
          <p className={`${kvValue} font-mono`}>{formatPoint(shot.contact)}</p>
        </div>
        <div>
          <p className={kvLabel}>Chân trái / phải (m)</p>
          <p className={`${kvValue} font-mono`}>
            {formatPoint(shot.leftFoot)} / {formatPoint(shot.rightFoot)}
          </p>
        </div>
        <div>
          <p className={kvLabel}>Độ hở qua lưới (m)</p>
          <p className={`${kvValue} font-mono`}>{formatMeasure(shot.netClearance)}</p>
        </div>
        <div>
          <p className={kvLabel}>Điểm rơi (m)</p>
          <p className={`${kvValue} font-mono`}>{formatPoint(shot.landing)}</p>
        </div>
      </div>

      <div className="flex flex-wrap gap-2">
        <span className={`${badgeBase} ${shot.assisted ? tone.blue : tone.neutral}`}>
          {shot.assisted ? 'Có hỗ trợ tiếp xúc' : 'Tiếp xúc không hỗ trợ'}
        </span>
        <span className={`${badgeBase} ${shot.engineAimed ? tone.indigo : tone.neutral}`}>
          {shot.engineAimed ? 'Game chọn vùng đích' : 'Người chơi chọn vùng đích'}
        </span>
      </div>
      <p className="font-mono text-[11px] text-muted-foreground break-all">
        Tham chiếu {shot.referenceId || 'Chưa ghi nhận'}
      </p>
    </>
  );
}

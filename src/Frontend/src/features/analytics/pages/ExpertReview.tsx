import { ClipboardCheck } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { PageHeader } from '../../../shared/ui/PageHeader';
import { btnTab } from '../../../shared/ui/adminStyles';
import { ExpertReviewForm } from '../components/ExpertReviewForm';
import { SimulatedSessions } from '../components/SimulatedSessions';

// Trang chuyên gia xem xét và đánh giá các phiên.
export function ExpertReview() {
  const [params, setParams] = useSearchParams();
  const demo = params.get('source') === 'demo';
  return (
    <div className="space-y-6">
      <PageHeader
        icon={ClipboardCheck}
        title="Gán nhãn phiên luyện tập"
        subtitle="Xác nhận trình độ và từng lỗi kỹ thuật từ telemetry kết hợp quan sát của chuyên gia"
      />

      <div className="flex flex-wrap items-center gap-2" aria-label="Nguồn phiên luyện tập">
        <button type="button" className={btnTab(!demo)} aria-pressed={!demo} onClick={() => setParams({})}>
          Phiên người chơi
        </button>
        <button type="button" className={btnTab(demo)} aria-pressed={demo} onClick={() => setParams({ source: 'demo' })}>
          Phiên mô phỏng
        </button>
      </div>

      {demo ? <SimulatedSessions /> : <ExpertReviewForm />}
    </div>
  );
}

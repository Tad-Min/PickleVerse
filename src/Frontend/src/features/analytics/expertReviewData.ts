export type Split = 'train' | 'calibration' | 'test';
export type Tier = 'beginner' | 'intermediate' | 'advanced';
export interface Session {
  batchId: string;
  sessionId: string;
  playerId: string;
  playerName: string;
  lessonTitle: string;
  catalogVersion: string;
  completedAt: string;
  reviewedVersion: number;
}
export interface Shot {
  shotId: string;
  sequence: number;
  kind: string;
  technique: string;
  outcome: string;
  assisted: boolean;
  engineAimed: boolean;
  rawPressedAt?: number;
  rawReleasedAt?: number;
  rawTimingError?: number;
  rawTechnique?: string;
  rawInputMask?: number;
  rawCrossCourt?: boolean;
  rawPower?: boolean;
  rawPosition?: number[];
  contact?: number[];
  landing?: number[];
  leftFoot?: number[];
  rightFoot?: number[];
  netClearance?: number;
  referenceId?: string;
  recovered?: boolean;
}
export interface DemoSession { sessionId: string; playerCode: string; tier: Tier; split: Split }
export interface DemoEvidence { session: DemoSession; gameVersion: string; shots: Shot[] }
export interface ShotLabel { shotId: string; code: string; present: boolean; evidence: string }
export interface Review {
  expectedVersion: number;
  tier: Tier | null;
  split: Split | null;
  expertName: string;
  observation: string;
  confirmedHumanSession: boolean;
  shotLabels: ShotLabel[];
}
export interface Evidence {
  session: Session;
  gameVersion: string;
  shots: Shot[];
  latestReview?: { version: number; reviewerId: string; createdAt: string; review: Review } | null;
}

export const codes: Record<string, string> = {
  Early: 'Thả nút sớm', Late: 'Thả nút muộn', LateServe: 'Hết giờ giao bóng',
  Kitchen: 'Vô lê trong vùng cấm', Momentum: 'Đà vô lê vào vùng cấm',
  Net: 'Bóng chạm lưới', Out: 'Bóng ngoài sân', Target: 'Sai vùng đích',
  Movement: 'Chưa hồi vị', DinkTooHigh: 'Quỹ đạo Dink cao',
  ServeFeet: 'Vị trí chân giao bóng', WrongInput: 'Sai tổ hợp', Spacing: 'Sai khoảng cách đội hình',
  Miss: 'Đánh hụt', DoubleBounce: 'Bóng nảy hai lần',
};
// Định dạng số đo; hiển thị 'Chưa ghi nhận' nếu thiếu.
export const formatMeasure = (value?: number) => (value == null ? 'Chưa ghi nhận' : value.toFixed(3));
// Định dạng danh sách tọa độ điểm thành chuỗi.
export const formatPoint = (value?: number[]) => value?.map((x) => x.toFixed(2)).join(', ') || 'Chưa ghi nhận';
// Lấy thông điệp lỗi hiển thị từ lỗi bất kỳ.
export const errorText = (error: unknown) =>
  (error as { response?: { data?: { message?: string } } })?.response?.data?.message ||
  (error as Error)?.message ||
  'Không thực hiện được yêu cầu.';
export const tierNames: Record<Tier, string> = { beginner: 'Mới chơi', intermediate: 'Trung cấp', advanced: 'Nâng cao' };
export const splitNames: Record<Split, string> = { train: 'Huấn luyện', calibration: 'Hiệu chỉnh', test: 'Kiểm thử (holdout)' };

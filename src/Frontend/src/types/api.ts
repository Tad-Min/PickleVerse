import { UserStatus, ReportStatus, AppealStatus, MatchStatus } from "./status";
// TypeScript DTOs matching src/Backend/Entities/DTOs.

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AdminLoginResponse {
  success: boolean;
  message: string;
  code: string;
  accessToken?: string;
  adminProfile?: AdminProfile;
}

export interface PasswordRecoveryReceipt {
  code: string;
  message: string;
  otpLifetimeMinutes: number;
  otpResendCooldownSeconds: number;
}

export interface ResetPasswordRequest {
  email: string;
  token: string;
  password: string;
  confirmPassword: string;
}

export interface AuthResponse {
  token: string;
  userId: string;
  username: string;
  email: string;
  role: string;
}

export interface UserSession {
  userId: string;
  username: string;
  email: string;
  role: string;
  token: string;
}

export interface AdminProfile {
  fullName: string;
  dateOfBirth: string | null;
  gender: 'MALE' | 'FEMALE' | 'OTHER' | null;
  address: string | null;
  phoneNumber: string | null;
}

// W01 - User Management & RBAC
export interface AdminUserDto {
  userId: string;
  email: string;
  playerName: string;
  roleId: number;
  roleName: string;
  status: `${UserStatus}`;
  emailVerified?: boolean;
  elo: number;
  timePlayedSeconds: number;
  createdAt: string;
}

export interface AssignRoleRequest {
  userId: string;
  roleId: number; // 1: Player, 2: Admin
}

export interface BanUserRequest {
  userId: string;
  reason: string;
  bannedUntil?: string | null;
  restriction?: UserStatus.Banned | UserStatus.Suspended;
}

// W02 - Content CMS
export type ShopItemState = 'Default' | 'OnSale' | 'Stopped' | 'Incomplete';

export interface ShopItem {
  cosmeticId: number;
  code: string;
  title: string;
  description: string;
  collection: string;
  tokenpadPrice: number; // 0: không bán bằng Tokenpad
  elitePrice: number;    // 0: không bán bằng Elite Token
  releaseOrder: number;
  premium: boolean;
  owners: number;
  state: ShopItemState;
  issue?: string | null;
  canEdit: boolean;
  canDelete: boolean;
}

export interface ShopSkin {
  code: string; title: string; description: string; collection: string; premium: boolean;
}

export interface ShopItems {
  items: ShopItem[];
  availableSkins: ShopSkin[];
}

export interface SaveShopItemRequest {
  code: string;
  title: string;
  description: string;
  collection: string;
  tokenpadPrice: number;
  elitePrice: number;
  premium: boolean;
}

export interface CreateMissionRequest {
  missionName: string;
  description: string;
  type: string; // "DAILY", "WEEKLY"
  target: number;
  reward: { coins: number; gems: number; xp: number };
}

// W03 - Match Monitoring
export interface MatchItemDto {
  matchId: string; matchType: string; teamAScore: number; teamBScore: number; createdAt: string;
  isWinner?: boolean; receivedElo?: number; replayUrl?: string | null;
}

// W04 - Moderation & Tribunal
export interface AdminReportDto {
  categories?: { id: number; code: string; name: string; description: string }[];
  reporterId: string;
  reporterName: string;
  reportedPlayerId: string;
  reportedPlayerName: string;
  matchId: string;
  reason: string;
  status: `${ReportStatus}`;
  reviewerId?: string;
  decisionReason?: string;
  createdAt: string;
  replayUrl?: string | null;
}

export interface ReviewReportRequest {
  reporterId: string;
  reportedPlayerId: string;
  matchId: string;
  status: `${ReportStatus.Accepted}` | `${ReportStatus.Declined}` | `${ReportStatus.Checking}`;
  decisionReason: string;
  restriction?: UserStatus.Banned | UserStatus.Suspended;
  bannedUntil?: string | null;
  banReportedPlayer: boolean;
  banReason?: string;
}

// W05 - Analytics & Telemetry
export interface AdminAnalyticsResponse {
  totalUsers: number;
  activeUsersToday: number;
  totalMatchesPlayed: number;
  totalPlayTimeSeconds: number;
  totalReportsPending: number;
}

export interface ErrorTypeBreakdownDto {
  errorType: string;
  count: number;
}

export interface AiTechniqueErrorHeatmapDto {
  techniqueId: number;
  techniqueName: string;
  totalErrorsCount: number;
  errorBreakdown: ErrorTypeBreakdownDto[];
}

export interface SanctionDecision {
  sanctionId: string; userId: string; playerName?: string | null; actorId: string; actorDisplayName?: string | null;
  restriction: UserStatus; reason: string;
  createdAt: string; expiresAt?: string | null; revokedAt?: string | null; revocationReason?: string | null;
  reportMatchId?: string | null; reporterId?: string | null;
}
export interface SanctionAppeal {
  appealId: string; sanctionId: string; userId: string; playerName?: string | null; statement: string; status: AppealStatus;
  createdAt: string; updatedAt: string; reviewerId?: string | null; reviewerDisplayName?: string | null; decisionReason?: string | null;
}

export interface StopOperation {
  operationId: string; matchId: string; leaseId: string; actorId: string; reason: string; createdAt: string; acknowledgedAt?: string | null;
}
export interface LiveMatch {
  matchId: string; status: MatchStatus; authorityMode: 'shared' | 'dedicated'; createdAt: string; startedAt?: string | null;
  heartbeatAt?: string | null; heartbeatStale: boolean;
  roster: { members: { id: string; name: string; team: number; bot: boolean }[] };
  live?: { scoreA: number; scoreB: number; gamesA: number; gamesB: number; started: boolean; paused: boolean; finished: boolean; observedAt: string;
    players: { id: string; connected: boolean; reconnectUntil?: string | null }[] } | null;
  stopOperation?: StopOperation | null;
}

export interface QueueHealth {
  searches: number; searching: number; matched: number; cancelled: number; timedOut: number; botFallback: number;
  cancelledAfterAssignment: number; averageWaitSeconds?: number | null; p95WaitSeconds?: number | null;
}
export interface AnalyticsReport {
  timeZone: string; from: string; to: string; dauDefinition: string; retentionDefinition: string; timeDefinition: string;
  summary: AdminAnalyticsResponse; daily: { day: string; players: number }[];
  retention: { day: string; players: number; d1?: number | null; d7?: number | null; d30?: number | null }[];
  lessons: { lessonId: number; drillId: number; code: string; title: string; starts: number; finished: number; passed: number; players: number; completionRate: number }[];
  matchmaking: QueueHealth; errors: AiTechniqueErrorHeatmapDto[];
}

// W06 - Membership statistics (ngày theo giờ Việt Nam, UTC+7)
export interface MembershipOrderCounts {
  pending: number;
  paid: number;
  cancelled: number;
  expired: number;
}

export interface MembershipDailyStat {
  day: string;
  newMembers: number;
  revenueVnd: number;
  checkouts: number;
}

export interface MembershipRecentPurchase {
  orderCode: number;
  playerId: string;
  playerName: string;
  amountVnd: number;
  eliteTokenBonus: number;
  paidAt: string;
}

export interface MembershipStatistics {
  from: string;
  to: string;
  priceVnd: number;
  totalPlayers: number;
  totalMembers: number;
  memberRate: number;
  totalRevenueVnd: number;
  eliteTokensGranted: number;
  periodNewMembers: number;
  periodRevenueVnd: number;
  periodOrders: MembershipOrderCounts;
  periodConversionRate: number | null;
  daily: MembershipDailyStat[];
  recent: MembershipRecentPurchase[];
}

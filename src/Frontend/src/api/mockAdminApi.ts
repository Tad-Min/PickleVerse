import {
  AdminAnalyticsResponse,
  AdminProfile,
  AdminReportDto,
  AdminUserDto,
  AiTechniqueErrorHeatmapDto,
  AssignRoleRequest,
  AuthResponse,
  BanUserRequest,
  CreateMissionRequest,
  LoginRequest,
  MatchItemDto,
  MembershipStatistics,
  ReviewReportRequest,
  SaveShopItemRequest,
  ShopItem,
  ShopItems,
  ShopSkin,
} from '../types/api';

// Tạo ngày giả lập lùi lại so với thời điểm hiện tại.
const makeDate = (daysAgo: number, hoursAgo = 0) =>
  new Date(Date.now() - (daysAgo * 24 + hoursAgo) * 60 * 60 * 1000).toISOString();

let users: AdminUserDto[] = [
  { userId: 'demo-admin-001', email: 'admin@pickleverse.local', playerName: 'CourtAdmin', roleId: 2, roleName: 'Admin', status: 'ACTIVE', elo: 2000, timePlayedSeconds: 128400, createdAt: makeDate(220) },
  { userId: 'player-001', email: 'minh.nguyen@example.com', playerName: 'MinhNguyen', roleId: 1, roleName: 'Player', status: 'ACTIVE', elo: 1842, timePlayedSeconds: 72600, createdAt: makeDate(38) },
  { userId: 'player-002', email: 'linh.tran@example.com', playerName: 'LinhSmash', roleId: 1, roleName: 'Player', status: 'ACTIVE', elo: 1695, timePlayedSeconds: 49200, createdAt: makeDate(25) },
  { userId: 'player-003', email: 'bao.le@example.com', playerName: 'BảoLê', roleId: 1, roleName: 'Player', status: 'SUSPENDED', elo: 1430, timePlayedSeconds: 18400, createdAt: makeDate(17) },
  { userId: 'player-004', email: 'an.pham@example.com', playerName: 'AnDink', roleId: 1, roleName: 'Player', status: 'ACTIVE', elo: 2018, timePlayedSeconds: 110300, createdAt: makeDate(93) },
  { userId: 'player-005', email: 'khoa.vo@example.com', playerName: 'KhoaVolley', roleId: 1, roleName: 'Player', status: 'ACTIVE', emailVerified: false, elo: 1000, timePlayedSeconds: 0, createdAt: makeDate(1) },
  { userId: 'player-006', email: 'thao.do@example.com', playerName: 'ThaoDrop', roleId: 1, roleName: 'Player', status: 'BANNED', elo: 1320, timePlayedSeconds: 35700, createdAt: makeDate(61) },
  { userId: 'player-007', email: 'nam.bui@example.com', playerName: 'NamKitchen', roleId: 1, roleName: 'Player', status: 'ACTIVE', elo: 1764, timePlayedSeconds: 61800, createdAt: makeDate(12) },
];

const matches: MatchItemDto[] = [
  { matchId: 'match-2026-01', matchType: 'RankedSingles', teamAScore: 2, teamBScore: 1, createdAt: makeDate(0, 2) },
  { matchId: 'match-2026-02', matchType: 'MatchedDoubles', teamAScore: 2, teamBScore: 0, createdAt: makeDate(1) },
];

let reports: AdminReportDto[] = [
  { reporterId: 'player-001', reporterName: 'MinhNguyen', reportedPlayerId: 'player-003', reportedPlayerName: 'BảoLê', matchId: 'match-2026-04', reason: 'Thoát trận liên tục khi đang thua', status: 'PENDING', createdAt: makeDate(0, 1), replayUrl: null },
  { reporterId: 'player-004', reporterName: 'AnDink', reportedPlayerId: 'player-006', reportedPlayerName: 'ThaoDrop', matchId: 'match-2026-03', reason: 'Có hành vi xúc phạm trong trận', status: 'PENDING', createdAt: makeDate(0, 3), replayUrl: null },
  { reporterId: 'player-007', reporterName: 'NamKitchen', reportedPlayerId: 'player-002', reportedPlayerName: 'LinhSmash', matchId: 'match-2026-02', reason: 'Nghi ngờ cố tình kéo dài thời gian', status: 'ACCEPTED', createdAt: makeDate(2), replayUrl: null },
  { reporterId: 'player-002', reporterName: 'LinhSmash', reportedPlayerId: 'player-001', reportedPlayerName: 'MinhNguyen', matchId: 'match-2026-01', reason: 'Va chạm không chủ ý', status: 'DECLINED', createdAt: makeDate(4), replayUrl: null },
];

let nextCosmeticId = 12;
const demoSkins: ShopSkin[] = [
  { code: 'paddle.gemstone', title: 'GEMSTONE', description: 'Viền đá quý, sắc vàng và mặt carbon.', collection: 'BỘ SƯU TẬP TINH ANH', premium: true },
  { code: 'paddle.thot', title: 'THOT', description: 'Hoa văn nổi bật cho phong cách thi đấu riêng.', collection: 'BỘ SƯU TẬP DẤU ẤN', premium: false },
  { code: 'paddle.dragonruby', title: 'DRAGON RUBY', description: 'Rồng phương Đông chạm nổi trên mặt sơn mài đen.', collection: 'BỘ SƯU TẬP TINH ANH', premium: true },
  { code: 'paddle.bluephoenix', title: 'BLUE PHOENIX', description: 'Phượng hoàng lửa xanh chạm nổi giữa mây bạc trên nền đá đen.', collection: 'BỘ SƯU TẬP TINH ANH', premium: true },
  { code: 'paddle.sakura', title: 'SAKURA', description: 'Cây anh đào nở rộ chạm nổi trên mặt vợt, trăng tròn và núi tuyết giữa sóng mây xanh hồng.', collection: 'BỘ SƯU TẬP TINH ANH', premium: true },
  { code: 'paddle.k18', title: 'K18', description: 'Tri ân bốn năm đại học của khóa K18 tại Trường Đại học FPT: linh vật cóc FPT, chữ K18 và bo mạch ba màu trên nền carbon đen.', collection: 'BỘ SƯU TẬP TINH ANH', premium: true },
];
// Tạo vật phẩm cửa hàng giả lập từ dữ liệu đã lưu.
const demoItem = (cosmeticId: number, data: SaveShopItemRequest): ShopItem => ({
  cosmeticId, ...data, releaseOrder: 0, owners: 0, state: data.tokenpadPrice > 0 || data.elitePrice > 0 ? 'OnSale' : 'Stopped', issue: null, canEdit: true, canDelete: false,
});
let shopItems: ShopItem[] = [
  { ...demoItem(1, { code: 'paddle.default', title: 'PICKLEVERSE', description: 'Vợt mặc định của PickleVerse.', collection: 'BỘ SƯU TẬP NGUYÊN BẢN', tokenpadPrice: 0, elitePrice: 0, premium: false }), state: 'Default', owners: 128, canEdit: false },
  { ...demoItem(2, { ...demoSkins[0], tokenpadPrice: 0, elitePrice: 650 }), releaseOrder: 2, owners: 9 },
  { ...demoItem(3, { ...demoSkins[1], tokenpadPrice: 900, elitePrice: 250 }), releaseOrder: 1, owners: 31 },
  { ...demoItem(11, { code: 'PADDLE_CYBER_2026', title: 'Vợt Cyber', description: '', collection: '', tokenpadPrice: 0, elitePrice: 0, premium: false }),
    state: 'Incomplete', issue: 'Mã không bắt đầu bằng "paddle." nên game không đọc.', canEdit: false, canDelete: true },
];
let nextMissionId = 16;

// Giả lập độ trễ rồi trả về giá trị demo.
const waitForDemo = <T,>(value: T): Promise<T> =>
  new Promise((resolve) => window.setTimeout(() => resolve(value), 180));

let adminProfile: AdminProfile = { fullName: 'Quản trị viên demo', dateOfBirth: null, gender: null, address: null, phoneNumber: null };

export const mockAdminApi = {
  getOwnProfile: () => waitForDemo(adminProfile),

  saveOwnProfile: (profile: AdminProfile) => {
    adminProfile = { ...profile, fullName: profile.fullName.trim() };
    return waitForDemo(adminProfile);
  },

  login: async (credentials: LoginRequest): Promise<AuthResponse> => {
    const identity = credentials.email.trim().toLowerCase();
    const admin = users.find((user) => user.roleId === 2 && user.status === 'ACTIVE');
    if (!admin || !['admin', 'admin@pickleverse.local'].includes(identity) || credentials.password !== 'Admin123!') {
      throw new Error('Tài khoản demo không hợp lệ. Dùng admin@pickleverse.local / Admin123!.');
    }
    return waitForDemo({ token: 'pickleverse-local-demo-token', userId: admin.userId, username: admin.playerName, email: admin.email, role: 'Admin' });
  },

  getUsers: async (search?: string, status?: string, page = 1, pageSize = 20): Promise<AdminUserDto[]> => {
    const query = search?.trim().toLowerCase();
    const filtered = users.filter((user) => {
      const matchesSearch = !query || `${user.email} ${user.playerName}`.toLowerCase().includes(query);
      return matchesSearch && (!status || user.status === status);
    });
    return waitForDemo(filtered.slice((page - 1) * pageSize, page * pageSize));
  },

  assignRole: async (data: AssignRoleRequest) => {
    const user = users.find((item) => item.userId === data.userId);
    if (user) {
      user.roleId = data.roleId;
      user.roleName = data.roleId === 2 ? 'Admin' : 'Player';
    }
    return waitForDemo({ message: 'Đã cập nhật vai trò trong dữ liệu demo.' });
  },

  banUser: async (data: BanUserRequest) => {
    const user = users.find((item) => item.userId === data.userId);
    if (user) user.status = data.bannedUntil ? 'SUSPENDED' : 'BANNED';
    return waitForDemo({ message: 'Đã áp dụng trạng thái trong dữ liệu demo.' });
  },

  unbanUser: async (userId: string) => {
    const user = users.find((item) => item.userId === userId);
    if (user) user.status = 'ACTIVE';
    return waitForDemo({ message: 'Đã mở khóa trong dữ liệu demo.' });
  },

  resetPlayerElo: async (playerId: string, defaultElo = 100) => {
    const user = users.find((item) => item.userId === playerId);
    if (user) user.elo = defaultElo;
    return waitForDemo({ message: `Đã reset Elo demo về ${defaultElo}.` });
  },

  manualVerifyEmail: async (userId: string) => {
    const user = users.find((item) => item.userId === userId);
    if (user) user.emailVerified = true;
    return waitForDemo({ message: 'Đã xác thực email demo.' });
  },

  getShopItems: async (): Promise<ShopItems> => waitForDemo(structuredClone({ items: shopItems, availableSkins: demoSkins.filter((skin) => !shopItems.some((item) => item.code === skin.code)) })),
  createShopItem: async (data: SaveShopItemRequest): Promise<ShopItem> => {
    const item: ShopItem = { ...demoItem(nextCosmeticId++, data), releaseOrder: Math.max(...shopItems.map((x) => x.releaseOrder)) + 1 };
    shopItems = [...shopItems, item];
    return waitForDemo(item);
  },
  updateShopItem: async (cosmeticId: number, data: SaveShopItemRequest): Promise<ShopItem> => {
    const old = shopItems.find((x) => x.cosmeticId === cosmeticId);
    if (!old) throw new Error('Không tìm thấy vật phẩm.');
    const item: ShopItem = { ...demoItem(cosmeticId, { ...data, code: old.code }), releaseOrder: old.releaseOrder, owners: old.owners };
    shopItems = shopItems.map((x) => (x.cosmeticId === cosmeticId ? item : x));
    return waitForDemo(item);
  },
  deleteShopItem: async (cosmeticId: number): Promise<void> => {
    shopItems = shopItems.filter((x) => x.cosmeticId !== cosmeticId);
    return waitForDemo(undefined);
  },
  createMission: async (data: CreateMissionRequest) => waitForDemo({ missionId: nextMissionId++, message: `Đã tạo nhiệm vụ “${data.missionName}” trong phiên demo.` }),

  getRecentMatches: async (limit = 50): Promise<MatchItemDto[]> => waitForDemo(matches.slice(0, limit)),
  getReports: async (status?: string): Promise<AdminReportDto[]> => waitForDemo(reports.filter((report) => !status || report.status === status)),

  reviewReport: async (data: ReviewReportRequest) => {
    const report = reports.find((item) => item.reporterId === data.reporterId && item.reportedPlayerId === data.reportedPlayerId && item.matchId === data.matchId);
    if (report) report.status = data.status;
    if (report && data.banReportedPlayer) {
      const reportedUser = users.find((item) => item.userId === data.reportedPlayerId);
      if (reportedUser) reportedUser.status = 'BANNED';
    }
    return waitForDemo({ message: 'Đã cập nhật kết quả xử lý báo cáo demo.' });
  },

  getAnalyticsSummary: async (): Promise<AdminAnalyticsResponse> => waitForDemo({
    totalUsers: users.length,
    activeUsersToday: 1248,
    totalMatchesPlayed: 3482,
    totalPlayTimeSeconds: 8276400,
    totalReportsPending: reports.filter((report) => report.status === 'PENDING').length,
  }),

  getAiTechniqueErrorHeatmap: async (): Promise<AiTechniqueErrorHeatmapDto[]> => waitForDemo([
    { techniqueId: 1, techniqueName: 'Serve', totalErrorsCount: 64, errorBreakdown: [{ errorType: 'Serve trễ', count: 28 }, { errorType: 'Sai vị trí chân', count: 21 }, { errorType: 'Bóng không qua lưới', count: 15 }] },
    { techniqueId: 2, techniqueName: 'Dink', totalErrorsCount: 42, errorBreakdown: [{ errorType: 'Bóng quá cao', count: 24 }, { errorType: 'Điểm chạm muộn', count: 18 }] },
    { techniqueId: 3, techniqueName: 'Volley', totalErrorsCount: 31, errorBreakdown: [{ errorType: 'Vung vợt rộng', count: 17 }, { errorType: 'Sai tư thế sẵn sàng', count: 14 }] },
    { techniqueId: 4, techniqueName: 'Drop', totalErrorsCount: 18, errorBreakdown: [{ errorType: 'Bóng đi quá sâu', count: 11 }, { errorType: 'Thiếu độ cong', count: 7 }] },
    { techniqueId: 5, techniqueName: 'Kitchen', totalErrorsCount: 9, errorBreakdown: [{ errorType: 'Chạm kitchen', count: 9 }] },
  ]),

  // Thống kê membership giả lập cho chế độ demo.
  getMembershipStatistics: async (from: string, to: string): Promise<MembershipStatistics> => {
    const price = 49000;
    const start = new Date(`${from}T00:00:00Z`);
    const days = Math.max(1, Math.round((new Date(`${to}T00:00:00Z`).getTime() - start.getTime()) / 86400000) + 1);
    const daily = Array.from({ length: days }, (_, i) => {
      const newMembers = (i * 7) % 5;
      return {
        day: new Date(start.getTime() + i * 86400000).toISOString().slice(0, 10),
        newMembers,
        revenueVnd: newMembers * price,
        checkouts: newMembers + ((i * 3) % 4),
      };
    });
    const periodNewMembers = daily.reduce((sum, d) => sum + d.newMembers, 0);
    const checkouts = daily.reduce((sum, d) => sum + d.checkouts, 0);
    const periodOrders = {
      paid: periodNewMembers,
      pending: 2,
      cancelled: Math.floor((checkouts - periodNewMembers) / 2),
      expired: checkouts - periodNewMembers - Math.floor((checkouts - periodNewMembers) / 2),
    };
    const totalMembers = 86 + periodNewMembers;
    return waitForDemo({
      from,
      to,
      priceVnd: price,
      totalPlayers: users.length + 640,
      totalMembers,
      memberRate: totalMembers / (users.length + 640),
      totalRevenueVnd: totalMembers * price,
      eliteTokensGranted: totalMembers * 3000,
      periodNewMembers,
      periodRevenueVnd: periodNewMembers * price,
      periodOrders,
      periodConversionRate: checkouts + 2 ? periodOrders.paid / (checkouts + 2) : null,
      daily,
      recent: users.slice(0, 5).map((user, i) => ({
        orderCode: 1700000000 + i,
        playerId: user.userId,
        playerName: user.playerName,
        amountVnd: price,
        eliteTokenBonus: 3000,
        paidAt: makeDate(i, i * 3),
      })),
    });
  },
};

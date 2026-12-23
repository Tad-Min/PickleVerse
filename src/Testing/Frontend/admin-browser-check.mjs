import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';

const [apiAddress, adminEmail, playerEmail, secondAdminEmail, historyReplayMatch] = process.argv.slice(2);
const api = new URL(apiAddress);
assert.equal(api.protocol, 'http:');
assert.equal(api.hostname, '127.0.0.1');
assert.ok([adminEmail, playerEmail, secondAdminEmail].every(email => /^[a-f0-9]{32}@example\.invalid$/.test(email)));
assert.match(historyReplayMatch, /^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/);

const root = fileURLToPath(new URL('../../Frontend/', import.meta.url));
const requireFrontend = createRequire(path.join(root, 'package.json'));
const { chromium } = requireFrontend('playwright');
const { expect } = requireFrontend('playwright/test');
const viteDirectory = path.dirname(requireFrontend.resolve('vite/package.json'));
const { createServer } = await import(pathToFileURL(path.join(viteDirectory, 'dist/node/index.js')));

process.env.VITE_API_BASE_URL = '/';
process.env.VITE_USE_MOCK_DATA = 'false';
const web = await createServer({
  root,
  configFile: path.join(root, 'vite.config.ts'),
  logLevel: 'warn',
  server: { host: '127.0.0.1', port: 0, watch: null, proxy: { '/api': api.origin } },
});

async function signIn(page, email, password = 'TestPass!234') {
  await page.goto('/login');
  await page.getByPlaceholder('admin@pickleverse.vn').fill(email);
  await page.locator('input[type="password"]').fill(password);
  await page.getByRole('button', { name: 'Xác thực & Truy cập' }).click();
}

async function pageFor(browser, origin) {
  const context = await browser.newContext({ baseURL: origin, locale: 'vi-VN', serviceWorkers: 'block' });
  await context.route('**/*', route =>
    new URL(route.request().url()).origin === origin ? route.continue() : route.abort(),
  );
  return context.newPage();
}

function lessonDescription(page) {
  return page.locator('form').filter({
    has: page.getByRole('heading', { name: 'Thông tin bài học', exact: true }),
  }).locator('textarea');
}

await web.listen();
try {
  const origin = new URL(web.resolvedUrls.local[0]).origin;
  const browser = await chromium.launch();
  try {
    const player = await pageFor(browser, origin);
    const [playerLogin] = await Promise.all([
      player.waitForResponse(response => new URL(response.url()).pathname === '/api/Auth/login'),
      signIn(player, playerEmail),
    ]);
    assert.equal(playerLogin.status(), 403);
    assert.equal((await playerLogin.json()).success, false);
    await expect(player.getByText('Tài khoản của bạn không có vai trò Quản trị viên. Truy cập bị từ chối.', { exact: true })).toBeVisible();
    await player.goto('/users');
    await expect(player).toHaveURL(/\/login$/);
    console.log('PASS: TC-F15-E1 a valid player account cannot enter admin pages');
    await player.context().close();

    const playerGameLogin = await fetch(new URL('/api/Auth/login', api.origin), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email: playerEmail, password: 'TestPass!234', client: 'game' }),
    });
    assert.equal(playerGameLogin.status, 200);
    const { data: { accessToken } } = await playerGameLogin.json();

    const admin = await pageFor(browser, origin);
    let loginRequests = 0;
    admin.on('request', request => {
      if (new URL(request.url()).pathname === '/api/Auth/login') loginRequests++;
    });
    for (const password of ['TestPass!234 ', 'TestPass!234日本語']) {
      await signIn(admin, adminEmail, password);
      await expect(admin.getByRole('alert')).toHaveText('Dùng 6–72 ký tự trên bàn phím tiếng Anh, trừ khoảng trắng. Cần ít nhất 1 chữ và 1 số.');
      assert.equal(loginRequests, 0);
    }
    console.log('PASS: admin login rejects whitespace and Japanese characters before sending the request');
    const [response] = await Promise.all([
      admin.waitForResponse(response => new URL(response.url()).pathname === '/api/Admin/analytics/summary'),
      signIn(admin, adminEmail),
    ]);
    await expect(admin).toHaveURL(new URL('/', origin).href);
    assert.equal(loginRequests, 1);
    console.log('PASS: admin signs in with a password containing punctuation');
    await expect(admin.getByRole('heading', { name: /Xin chào, Quản trị viên thử nghiệm/ })).toBeVisible();
    console.log('PASS: admin login displays the name from AdminProfiles');
    assert.equal(response.status(), 200);
    const { data: summary } = await response.json();
    const metrics = [
      ['Tổng người dùng', summary.totalUsers.toLocaleString('vi-VN')],
      ['Hoạt động hôm nay', summary.activeUsersToday.toLocaleString('vi-VN')],
      ['Trận đã đấu', summary.totalMatchesPlayed.toLocaleString('vi-VN')],
      ['Thời gian thi đấu', (summary.totalPlayTimeSeconds / 3600).toFixed(1) + ' giờ'],
      ['Báo cáo chờ duyệt', summary.totalReportsPending.toLocaleString('vi-VN')],
    ];
    for (const [label, expected] of metrics) {
      const card = admin.getByText(label, { exact: true }).locator('../..');
      await expect(card.getByText(expected, { exact: true })).toBeVisible();
    }
    console.log('PASS: TC-F18-03 the dashboard displays all five live summary metrics');

    await admin.getByRole('link', { name: 'Hồ sơ quản trị', exact: true }).click();
    const profileView = admin.getByRole('region', { name: 'Hồ sơ quản trị' });
    const adminProfile = admin.getByRole('form', { name: 'Hồ sơ quản trị' });
    await expect(profileView.getByText('Quản trị viên thử nghiệm', { exact: true })).toBeVisible();
    await expect(adminProfile).toHaveCount(0);
    await profileView.getByRole('button', { name: 'Chỉnh sửa' }).click();
    await adminProfile.getByLabel(/Họ tên/).fill('Thay đổi chưa lưu');
    await adminProfile.getByRole('button', { name: 'Hủy', exact: true }).click();
    await expect(profileView.getByText('Quản trị viên thử nghiệm', { exact: true })).toBeVisible();
    await expect(adminProfile).toHaveCount(0);
    await profileView.getByRole('button', { name: 'Chỉnh sửa' }).click();
    await adminProfile.getByLabel(/Họ tên/).fill('Nguyễn Văn An');
    await adminProfile.getByLabel('Ngày sinh').fill('1995-09-18');
    await adminProfile.getByLabel('Giới tính').selectOption('OTHER');
    await adminProfile.getByLabel('Địa chỉ').fill('Hà Nội');
    await adminProfile.getByLabel('Số điện thoại').fill('091a2-345 678');
    await expect(adminProfile.getByLabel('Số điện thoại')).toHaveValue('0912345678');
    await adminProfile.getByRole('button', { name: 'Lưu thay đổi' }).click();
    await expect(profileView.getByRole('status')).toHaveText('Đã lưu hồ sơ quản trị.');
    await expect(adminProfile).toHaveCount(0);
    await admin.reload();
    for (const value of ['Nguyễn Văn An', '18/09/1995', 'Khác', 'Hà Nội', '0912345678']) {
      await expect(profileView.getByText(value, { exact: true })).toBeVisible();
    }
    await expect(adminProfile).toHaveCount(0);
    console.log('PASS: admin profile opens in view mode, can cancel edits, accepts only digits, saves and reloads the five fields through the real API');

    const matchId = randomUUID();
    const report = {
      matchId, reporterId: randomUUID(), reportedPlayerId: randomUUID(),
      reporterName: 'Người gửi fixture', reportedPlayerName: 'Người bị tố cáo fixture',
      reason: 'Bằng chứng fixture', status: 'PENDING', createdAt: new Date().toISOString(),
      replayUrl: '/api/Replays/' + matchId,
      categories: [
        { id: 1, code: 'afk', name: 'Rời trận/AFK', description: 'Mất kết nối hoặc không tích cực tham gia.' },
        { id: 3, code: 'cheating', name: 'Gian lận', description: 'Sử dụng phần mềm không được phép.' },
      ],
    };
    const reportItems = [
      report, { ...report, reporterId: randomUUID(), reason: 'Đơn cũ fixture', replayUrl: null, categories: [] },
      ...Array.from({ length: 11 }, (_, i) => ({ ...report, reporterId: randomUUID(), reason: `Tố cáo phân trang ${i + 1}`, replayUrl: null, categories: [] })),
      { ...report, reporterId: randomUUID(), reason: 'Tố cáo đã xử lý fixture', status: 'ACCEPTED', replayUrl: null, categories: [] },
    ];
    await admin.route(/\/api\/Admin\/reports(?:\?|$)/, route => {
      const filter = new URL(route.request().url()).searchParams.get('status');
      return route.fulfill({ json: reportItems.filter(item => !filter || item.status === filter) });
    });
    let issueCount = 0;
    await admin.route('**/api/replay-launch/' + matchId, route => {
      issueCount++;
      if (issueCount > 1) return route.fulfill({ status: 503, json: { message: 'Replay chưa sẵn sàng.' } });
      return route.fulfill({ json: {
        matchId, expiresAt: new Date(Date.now() + 120000).toISOString(),
        url: 'pickleverse://replay/' + matchId.replaceAll('-', '') + '?code=' + 'a'.repeat(64),
      } });
    });
    let historyIssueCount = 0;
    await admin.route('**/api/replay-launch/' + historyReplayMatch, route => {
      historyIssueCount++;
      return route.fulfill({ json: {
        matchId: historyReplayMatch, expiresAt: new Date(Date.now() + 120000).toISOString(),
        url: 'pickleverse://replay/' + historyReplayMatch.replaceAll('-', '') + '?code=' + 'b'.repeat(64),
      } });
    });
    await admin.goto('/moderation');
    await admin.getByText('Lịch sử quyết định xử lý (13)', { exact: true }).click();
    const history = admin.getByRole('table', { name: 'Lịch sử quyết định xử lý' });
    const historyPager = admin.getByRole('navigation', { name: 'Phân trang lịch sử quyết định' });
    const reportTable = admin.getByRole('table', { name: 'Tố cáo' });
    const reportPager = admin.getByRole('navigation', { name: 'Phân trang tố cáo' });
    const appealTable = admin.getByRole('table', { name: 'Khiếu nại' });
    const appealPager = admin.getByRole('navigation', { name: 'Phân trang khiếu nại' });
    for (const table of [history, reportTable, appealTable]) await expect(table.locator('tbody tr')).toHaveCount(10);
    for (const pager of [reportPager, appealPager, historyPager]) {
      await expect(pager.getByRole('button', { name: 'Trang trước' })).toBeDisabled();
      await expect(pager.getByRole('button', { name: 'Trang sau' })).toBeEnabled();
      await expect(pager).toContainText('Trang 1/2');
    }
    await reportPager.getByRole('button', { name: 'Trang sau' }).click();
    await expect(reportTable.locator('tbody tr')).toHaveCount(3);
    await expect(reportPager).toContainText('Trang 2/2');
    await expect(reportPager.getByRole('button', { name: 'Trang sau' })).toBeDisabled();
    await expect(appealPager).toContainText('Trang 1/2');
    await expect(historyPager).toContainText('Trang 1/2');
    await admin.getByLabel('Lọc trạng thái tố cáo').selectOption('ACCEPTED');
    await expect(reportTable.getByText('Tố cáo đã xử lý fixture')).toBeVisible();
    await expect(reportPager).toContainText('Trang 1/1');
    await admin.getByLabel('Lọc trạng thái tố cáo').selectOption('PENDING');
    await expect(reportPager).toContainText('Trang 1/2');
    await expect(reportTable.getByText(report.reason)).toBeVisible();
    await appealPager.getByRole('button', { name: 'Trang sau' }).click();
    await expect(appealTable.locator('tbody tr')).toHaveCount(3);
    await expect(appealPager).toContainText('Trang 2/2');
    await historyPager.getByRole('button', { name: 'Trang sau' }).click();
    await expect(history.locator('tbody tr')).toHaveCount(3);
    await expect(historyPager).toContainText('Trang 2/2');
    await historyPager.getByLabel('Số dòng/trang').selectOption('20');
    await expect(history.locator('tbody tr')).toHaveCount(13);
    await expect(historyPager).toContainText('Trang 1/1');
    await expect(appealPager).toContainText('Trang 2/2');
    await historyPager.getByLabel('Số dòng/trang').selectOption('10');
    await expect(historyPager).toContainText('Trang 1/2');
    await expect(history.locator('tbody tr')).toHaveCount(10);
    console.log('PASS: all three moderation tables have independent pagination, report filtering and page-size changes reset the selected page');
    await expect(history.getByRole('columnheader')).toHaveText(['Tên người chơi', 'ID người chơi', 'Hình thức xử lý', 'Lý do xử lý', 'Người quyết định', 'Thời điểm xử lý', 'Thời hạn', 'Trạng thái', 'Thông tin thu hồi', 'Replay']);
    const activeDecision = history.getByRole('row').filter({ hasText: 'Vi phạm fixture' });
    await expect(activeDecision.getByRole('cell').first()).toHaveText('Người chơi lịch sử');
    await expect(activeDecision.getByRole('cell').nth(4)).toHaveText('Nguyễn Văn An');
    await expect(activeDecision).toContainText('Còn hiệu lực');
    const expired = history.getByRole('row').filter({ hasText: 'Hết hạn fixture' });
    await expect(expired.getByRole('cell').nth(4)).toHaveText(secondAdminEmail);
    await expect(expired).toContainText('Đã hết hạn');
    const revoked = history.getByRole('row').filter({ hasText: 'Thu hồi fixture' });
    await expect(revoked.getByRole('cell').first()).toHaveText('Chưa có tên');
    await expect(revoked).toContainText('Đã thu hồi');
    await expect(revoked).toContainText('Xác minh lại fixture');
    console.log('PASS: moderation history displays player names, administrator names or email addresses, and decisions with no player profile');
    await expect(history.getByRole('button', { name: 'Xem replay' })).toHaveCount(1);
    const historySearch = admin.getByRole('searchbox', { name: 'Tìm kiếm lịch sử quyết định' });
    await historyPager.getByRole('button', { name: 'Trang sau' }).click();
    await historySearch.fill('nguoi choi lich su');
    await expect(history.locator('tbody tr')).toHaveCount(2);
    await expect(historyPager).toContainText('Trang 1/1');
    await expect(activeDecision).toBeVisible();
    await expect(expired).toBeVisible();
    await expect(revoked).toHaveCount(0);
    await historySearch.fill(secondAdminEmail);
    await expect(history.locator('tbody tr')).toHaveCount(1);
    await expect(expired).toBeVisible();
    await historySearch.fill('xac minh lai');
    await expect(revoked).toBeVisible();
    await expect(activeDecision).toHaveCount(0);
    await historySearch.fill('khong ton tai fixture');
    await expect(history.getByText('Không tìm thấy quyết định phù hợp.')).toBeVisible();
    await historySearch.fill(historyReplayMatch);
    await expect(history.locator('tbody tr')).toHaveCount(1);
    await activeDecision.getByRole('button', { name: 'Xem replay' }).click();
    const historyReplayDialog = admin.getByRole('dialog', { name: 'Xem replay trong PickleVerse' });
    await expect(historyReplayDialog.getByText(`Trận: ${historyReplayMatch}`)).toBeVisible();
    await expect(historyReplayDialog.getByRole('link', { name: 'Mở PickleVerse' })).toBeVisible();
    assert.equal(historyIssueCount, 1);
    await historyReplayDialog.getByRole('button', { name: 'Đóng', exact: true }).last().click();
    await historySearch.fill('');
    await expect(history.locator('tbody tr')).toHaveCount(10);
    console.log('PASS: moderation history search matches names without accents, email, revocation reason, and match ID; linked replay requests exactly one ticket');
    await expect(appealTable.getByRole('columnheader')).toHaveText(['Tên người chơi', 'ID người chơi', 'Quyết định gốc', 'Người quyết định', 'Nội dung khiếu nại', 'Thời điểm gửi', 'Người duyệt', 'Trạng thái', 'Kết luận khiếu nại', 'Replay', 'Thao tác']);
    const appealSearch = admin.getByRole('searchbox', { name: 'Tìm kiếm khiếu nại' });
    await appealSearch.fill('nguoi choi lich su');
    await expect(appealTable.locator('tbody tr')).toHaveCount(2);
    await expect(appealPager).toContainText('Trang 1/1');
    const pendingAppeal = appealTable.getByRole('row').filter({ hasText: 'Yêu cầu kiểm tra replay fixture' });
    await expect(pendingAppeal.getByRole('cell').nth(0)).toHaveText('Người chơi lịch sử');
    await expect(pendingAppeal.getByRole('cell').nth(3)).toHaveText('Nguyễn Văn An');
    await expect(pendingAppeal.getByRole('cell').nth(6)).toHaveText('—');
    const declinedAppeal = appealTable.getByRole('row').filter({ hasText: 'Đề nghị xem lại đình chỉ fixture' });
    await expect(declinedAppeal.getByRole('cell').nth(6)).toHaveText(secondAdminEmail);
    await expect(declinedAppeal.getByRole('cell').nth(8)).toContainText('Đã xác minh vi phạm');
    await expect(declinedAppeal.getByRole('button', { name: 'Xem xét khiếu nại' })).toHaveCount(0);
    await pendingAppeal.getByRole('button', { name: 'Xem replay' }).click();
    await expect(historyReplayDialog.getByRole('link', { name: 'Mở PickleVerse' })).toBeVisible();
    assert.equal(historyIssueCount, 2);
    await historyReplayDialog.getByRole('button', { name: 'Đóng', exact: true }).last().click();
    await pendingAppeal.getByRole('button', { name: 'Xem xét khiếu nại' }).click();
    await expect(admin.getByRole('heading', { name: 'Xem xét khiếu nại' })).toBeVisible();
    await admin.getByRole('button', { name: 'Đóng', exact: true }).click();
    await appealSearch.fill(secondAdminEmail);
    await expect(appealTable.locator('tbody tr')).toHaveCount(1);
    await expect(declinedAppeal).toBeVisible();
    await appealSearch.fill('xac minh lai fixture');
    const acceptedAppeal = appealTable.getByRole('row').filter({ hasText: 'Đề nghị thu hồi fixture' });
    await expect(acceptedAppeal.getByRole('cell').nth(0)).toHaveText('Chưa có tên');
    await expect(acceptedAppeal.getByRole('cell').nth(6)).toHaveText('Nguyễn Văn An');
    await appealSearch.fill('khong ton tai fixture');
    await expect(appealTable.getByText('Không tìm thấy khiếu nại phù hợp.')).toBeVisible();
    await appealSearch.fill('');
    await expect(appealTable.locator('tbody tr')).toHaveCount(10);
    console.log('PASS: appeals table displays the original decision, claimant name, reviewer name or email, decision reason, supports search and linked replay');
    const reportRow = admin.getByRole('row').filter({ hasText: report.reason });
    await expect(reportRow.getByRole('list', { name: 'Loại tố cáo' }).getByRole('listitem')).toHaveText(['Rời trận/AFK', 'Gian lận']);
    await expect(admin.getByRole('row').filter({ hasText: 'Đơn cũ fixture' })).toContainText('Chưa phân loại');
    await reportRow.getByRole('button', { name: 'Xem xét' }).click();
    await expect(admin.getByRole('heading', { name: 'Xử lý tố cáo' }).locator('..').getByText('Gian lận', { exact: true })).toBeVisible();
    await admin.goto('/moderation');
    await reportRow.getByRole('button', { name: 'Xem replay' }).click();
    const replayDialog = admin.getByRole('dialog', { name: 'Xem replay trong PickleVerse' });
    await expect(replayDialog.getByRole('link', { name: 'Mở PickleVerse' })).toBeVisible();
    await expect(replayDialog.getByRole('button', { name: /tạo vé mới|thử lại/i })).toHaveCount(0);
    assert.equal(issueCount, 1);
    await replayDialog.getByRole('button', { name: 'Đóng', exact: true }).last().click();
    await reportRow.getByRole('button', { name: 'Xem replay' }).click();
    await expect(replayDialog.getByRole('alert')).toHaveText('Replay chưa sẵn sàng.');
    await expect(replayDialog.getByRole('button', { name: /tạo vé mới|thử lại/i })).toHaveCount(0);
    assert.equal(issueCount, 2);
    await replayDialog.getByRole('button', { name: 'Đóng', exact: true }).last().click();
    console.log('PASS: admin sees report categories and each replay opening requests exactly one ticket');

    await admin.getByRole('link', { name: 'Quản lý người dùng', exact: true }).click();
    const searchUsers = admin.getByPlaceholder('Tìm theo tên người chơi, email...');
    await searchUsers.fill('court cap');
    const adminRow = admin.getByRole('row').filter({ hasText: adminEmail });
    await expect(adminRow.getByRole('cell').nth(0)).toContainText('Court Captain');
    await expect(adminRow.getByRole('cell').nth(1)).toHaveText('Quản trị viên');
    await expect(adminRow.getByRole('cell').nth(3)).toHaveText('1350');
    await expect(adminRow.getByRole('cell').nth(4)).toHaveText('12 phút');
    console.log('PASS: the user list finds an admin by their in-game name and displays their player stats');

    await searchUsers.fill(secondAdminEmail);
    const adminWithoutProfile = admin.getByRole('row').filter({ hasText: secondAdminEmail });
    await expect(adminWithoutProfile.getByRole('cell').nth(0)).toContainText('Chưa có hồ sơ người chơi');
    await expect(adminWithoutProfile.getByRole('cell').nth(3)).toHaveText('—');
    await expect(adminWithoutProfile.getByRole('cell').nth(4)).toHaveText('—');
    console.log('PASS: an admin without a player profile has no player stats in the user list');

    await searchUsers.fill(playerEmail);
    const row = admin.getByRole('row').filter({ hasText: playerEmail });
    await expect(row).toBeVisible();
    await expect(row.getByRole('cell').nth(1)).toHaveText('Người chơi');
    await expect(row.getByRole('cell').nth(2)).toHaveText('Đang hoạt động');
    await expect(row.getByRole('cell').nth(3)).toHaveText('2000');
    await expect(row.getByRole('cell').nth(4)).toHaveText(/^[0-9]+ phút$/);
    await expect(admin.getByRole('row').filter({ hasText: adminEmail })).toHaveCount(0);
    console.log('PASS: TC-F15-01 an admin signs in and can find the account and its details by email');

    const search = { searchId: randomUUID(), region: 'admin-browser' };
    const ranked = action => fetch(new URL('/api/Game/ranked/' + action, api.origin), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + accessToken },
      body: JSON.stringify(search),
    });
    await row.getByRole('button', { name: 'Đặt lại tiến trình' }).click();
    const reset = admin.getByRole('dialog', { name: 'Đặt lại tiến trình' });
    await reset.getByRole('checkbox', { name: /^Học tập/ }).uncheck();
    await reset.getByRole('checkbox', { name: /^Xếp hạng/ }).check();
    const confirmReset = reset.getByRole('button', { name: 'Xác nhận đặt lại' });
    const previewReset = reset.getByRole('button', { name: 'Xem trước tác động' });
    await expect(confirmReset).toBeDisabled();
    const searching = await ranked('search');
    assert.equal(searching.status, 200);
    assert.equal((await searching.json()).data.state, 'SEARCHING');
    await previewReset.click();
    await expect(reset.getByText('Người chơi đang tìm trận hoặc có trận chưa hoàn tất. Chưa thể reset.', { exact: true })).toBeVisible();
    await expect(confirmReset).toBeDisabled();
    assert.equal((await ranked('cancel')).status, 200);
    await previewReset.click();
    await expect(confirmReset).toBeEnabled();
    await confirmReset.click();
    await expect(reset).toBeHidden();
    await expect(row.getByRole('cell').nth(3)).toHaveText('100');

    await admin.goto('/analytics');
    const dates = admin.getByPlaceholder('dd/mm/yyyy');
    const [invalidReport] = await Promise.all([
      admin.waitForResponse(response => {
        const url = new URL(response.url());
        return url.pathname === '/api/Admin/analytics/report'
          && url.searchParams.get('from') === '2025-01-01' && url.searchParams.get('to') === '2026-11-11';
      }),
      (async () => {
        await dates.nth(0).fill('01/01/2025');
        await dates.nth(1).fill('11/11/2026');
      })(),
    ]);
    assert.equal(invalidReport.status(), 400);
    await expect(admin.getByRole('alert')).toHaveText('Biểu đồ hỗ trợ tối đa 366 ngày mỗi lần xem.');
    await expect(admin.getByText('2025-01-01 → 2026-11-11', { exact: false })).toHaveCount(0);
    console.log('PASS: TC-F18-02 an out-of-range report shows the date validation and no report data');

    const secondAdmin = await pageFor(browser, origin);
    await signIn(secondAdmin, secondAdminEmail);
    await expect(secondAdmin).toHaveURL(new URL('/', origin).href);
    for (const editor of [admin, secondAdmin]) {
      await editor.goto('/cms');
      await editor.getByRole('button', { name: /^Giao bóng đúng ô/ }).click();
      await expect(editor.getByLabel('Tên bài học', { exact: true })).toHaveValue('Giao bóng đúng ô');
    }
    const description = 'Bản mô tả đã lưu từ tài khoản quản trị thứ nhất.';
    await lessonDescription(admin).fill(description);
    const savesLesson = response => response.request().method() === 'PUT'
      && /^\/api\/Admin\/cms\/lessons\/\d+$/.test(new URL(response.url()).pathname);
    const [savedLesson] = await Promise.all([
      admin.waitForResponse(savesLesson),
      admin.getByRole('button', { name: 'Lưu thông tin bài học' }).click(),
    ]);
    assert.equal(savedLesson.status(), 200);
    await expect(admin.getByRole('status')).toHaveText('Đã lưu thông tin bài học.');

    await lessonDescription(secondAdmin).fill('Bản mô tả từ phiên bản cũ.');
    const [rejectedEdit] = await Promise.all([
      secondAdmin.waitForResponse(savesLesson),
      secondAdmin.getByRole('button', { name: 'Lưu thông tin bài học' }).click(),
    ]);
    assert.equal(rejectedEdit.status(), 409);
    await expect(secondAdmin.getByRole('status')).toHaveText('Nội dung đã thay đổi. Hãy tải lại trước khi lưu.');
    const [rejectedPublish] = await Promise.all([
      secondAdmin.waitForResponse(response => /^\/api\/Admin\/cms\/lessons\/\d+\/publish$/.test(new URL(response.url()).pathname)),
      secondAdmin.getByRole('button', { name: 'Xuất bản bài học', exact: true }).click(),
    ]);
    assert.equal(rejectedPublish.status(), 409);
    await expect(secondAdmin.getByRole('status')).toHaveText('Nội dung đã thay đổi. Hãy tải lại trước khi lưu.');
    await secondAdmin.reload();
    await secondAdmin.getByRole('button', { name: /^Giao bóng đúng ô/ }).click();
    await expect(lessonDescription(secondAdmin)).toHaveValue(description);
    console.log("PASS: TC-F16-03 the stale CMS editor cannot save or publish over another admin's change");
  } finally {
    await browser.close();
  }
} finally {
  await web.close();
}

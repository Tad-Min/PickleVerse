# Rà soát xung đột Report 1–7 với dự án thực tế (03/12/2026)

**Đối chiếu với:** `origin/main @ ab7a797` (02/12/2026 22:01). Gồm: `src/Database.sql`, `src/Backend`, `My project/Assets` (Scripts, Scenes, Prefabs) và `docker-compose.linux.yml`. Các lượt CI lấy từ GitHub Actions API.

**Kết quả:** các báo cáo được nâng lên **v2.5**, mỗi báo cáo có thêm một dòng trong *Record of Changes*. Đã build lại `Report_v2/*.docx`, `pdf/*.pdf` và hai workbook. Chưa commit gì.

## 1. Xung đột chính: tên trong ERD khái niệm khác ERD logic

| | Trước (v2.4) | Bằng chứng trong code | Sau (v2.5) |
|---|---|---|---|
| Tên thực thể | 7 hình ERD khái niệm và Report 4 Table 13 dùng tên nghiệp vụ: ACCOUNT, PLAYER_PROFILE, VERIFICATION_CODE, TRAINING_ATTEMPT, MATCH, MATCH_GAME, RATING_CHANGE, REPLAY, PLAYER_REPORT, SANCTION, APPEAL, MEMBERSHIP_ORDER, TELEMETRY_SESSION, COACHING_RESULT, POST, VIDEO, COMMENT, CONVERSATION, MESSAGE, ADMIN… | `src/Database.sql` và 9 hình ERD logic dùng Users, PlayerProfiles, VerificationEmail, TrainingSessions, GameMatches, MatchScore, ratingledger, MatchHistoryReplay, ReportPlayerInMatch, UserSanctions, SanctionAppeals, MembershipOrders, aitelemetrysessions, aicoachingsessions, SocialPosts, SocialMedia, SocialPostComments, SocialConversations, SocialMessages | Vẽ lại 7 hình ERD khái niệm. Mỗi thực thể mang **đúng tên bảng** (33 thực thể). Thực thể "ADMIN" bỏ, thay bằng Users. Thêm PasswordResetChallenges, RefreshTokens, MatchmakingSearches, aitelemetryparts, aianalysisjobs. |
| Quan hệ nhiều–nhiều | Chỉ ghi "thuộc tính của quan hệ" trong ngoặc | Có 14 bảng nối: Friendships, BlockedUsers, FriendRequests, LessonDrills, PlayerTechniqueMastery, GameMatchPlayers, PlayerCurrencies, CosmeticPrices, PlayerCosmetics, PlayerMissions, PlayerAchievements, SocialPostLikes, SocialPostExclusions, SocialConversationMembers | Tên bảng nối được ghi trong ngoặc trên quan hệ, ví dụ "contains (LessonDrills)". |
| Bảng 13 (Report 4 §2.1) | Entity / Definition / Key business attributes | Cột thật của từng bảng | Đổi thành **Entity (table) / Definition / Key columns**, liệt kê cột thật. |
| 27 bảng còn lại | Không nói ở đâu | 60 bảng | **Bảng 14 mới** nêu chỗ của từng bảng: 14 bảng nối thuộc quan hệ nào, ở hình nào; 13 bảng không vẽ thì ghi lý do (log, sổ cái, dữ liệu tham chiếu, dữ liệu demo…). Tổng 33 + 14 + 13 = 60. |
| Truy vết thiết kế (Report 4 §4) | Cột Entity dùng tên nghiệp vụ | — | Cột "Entity (table)" dùng tên bảng. Chi tiết hơn ở FR-02 (RefreshTokens), FR-03 (PasswordResetChallenges), FR-14 (MatchmakingSearches, GameMatchPlayers), FR-20 – FR-23 (PlayerCosmetics, PlayerMissions…), FR-25 (Friendships, FriendRequests, BlockedUsers), FR-35. |
| Thành viên (membership) | "a paid MEMBERSHIP_ORDER" | `GameRepository.Membership.cs`: `HasMembership` = có MembershipOrders với `PaidAt != null`; CHECK `(Status='PAID') = (PaidAt IS NOT NULL)` | Câu văn dùng MembershipOrders, Status PAID, PaidAt. |

**Lỗi kèm theo trong ERD logic.** Bộ đọc schema (`build/schema.py`) tách nhầm dấu phẩy nằm trong giá trị mặc định JSON `'{"Exp": 0, "Currency": 0}'` ở `Database.sql:370` và `:390`. Kết quả là bảng Missions và Achievements có thêm một cột giả `"Currency":`. Đã sửa: bộ đọc bỏ qua dấu phẩy trong chuỗi. Số cột trong tóm tắt schema giảm từ 413 còn **411**.

## 2. Sơ đồ chưa khớp code

| # | Báo cáo | Xung đột | Bằng chứng | Đã sửa |
|---|---|---|---|---|
| 2.1 | R4 §1.2 – Deployment | Thiếu container pgAdmin; chú thích cổng của container không đúng | `docker-compose.linux.yml`: postgres `127.0.0.1:15432`, pgadmin `127.0.0.1:15050`, redis `127.0.0.1:16379`, s3-storage `127.0.0.1:19000`, ai-service không mở cổng ra host (nội bộ :8000) | Thêm pgadmin; ghi đúng cổng host và đường nối HTTP 8000 / TCP 5432 / TCP 6379 / HTTP 9000 |
| 2.1b | R4 §1.2 – Deployment, Table 2; R6 §2.2, Table 3 | pgAdmin không được nối với Caddy dù có trang web riêng. Bảng node thiếu dòng pgadmin. Cột cổng của postgres, redis và s3-storage ghi "(internal)". | Ngày 03/12, `pgadmin.tad-min.io.vn` là alias DNS của tad-min.io.vn. Truy cập trang thì nhận HTTP 302 tới `/login?next=/`, header `Server: Caddy` và `gunicorn`, tiêu đề trang "pgAdmin 4". Như vậy Caddy trên máy chủ có site cho pgAdmin, nhưng `deploy/linux/Caddyfile` trong repo chỉ có site `tad-min.io.vn`. Compose gắn postgres, redis và s3 vào 127.0.0.1:15432/16379/19000, nên không phải "internal". | Thêm đường Caddy → pgadmin có nhãn "HTTPS pgadmin.tad-min.io.vn". Table 2 thêm dòng pgadmin (`dpage/pgadmin4`). Cột cổng ghi đúng địa chỉ gắn trên 127.0.0.1. R4 và R6 ghi rõ site này chưa có trong Caddyfile của repo. |
| 2.2 | R1 §3, R3 §1 – sơ đồ ngữ cảnh (DFD mức 0); R3 §6; R4 §1.1 | S3 vẽ như **hệ thống bên ngoài**, và bảng giao diện ghi "S3 API over HTTPS" | Kho S3 là container `s3-storage` (ghcr.io/shyim/local-s3) chạy trong cùng compose. API gọi `http://s3-storage:9000` (`Storage__ServiceUrl`, `StorageService.cs` với `ForcePathStyle`). R2 và R4 cũng đã coi nó là kho dữ liệu của hệ thống. | Bỏ S3 khỏi DFD mức 0. Văn bản đổi thành "ba hệ thống ngoài" (Photon Cloud, Gmail SMTP, PayOS). Dòng S3 chuyển từ "External interfaces" sang câu "Internal interfaces" (HTTP trong mạng Docker). Kiến trúc dùng «object storage» thay cho «external system». |
| 2.3 | R4 §3.2 – Sequence "dedicated server, part 1" | `StartDedicatedAsync` vẽ như DedicatedWorker tự gọi chính nó; `JoinDedicatedAsync` vẽ như client gọi thẳng vào worker | Hai hàm này thuộc `PhotonSession.Dedicated.cs:35, :48`; được gọi ở `DedicatedWorker.cs:113` và `MultiplayerApp.Dedicated.cs:55`. Bước xét nhận vào trận chạy qua `PhotonCallbacks.OnConnectRequest` → callback admission → `DedicatedAdmission.Verify`. Sự kiện `PeerJoined` dẫn tới `AuthorizeAdmission`. | Thêm hai lifeline `server:PhotonSession` và `client:PhotonSession`. Các message mới: connection request (qua Photon Cloud), admission(token), PeerJoined, Runner.Disconnect. |
| 2.3b | R4 §3.2 – Sequence dedicated server phần 2 | Phần 1 đã thêm 3 message nên kết thúc ở bước 30, nhưng phần 2 vẫn bắt đầu từ 28. Nhãn bước 47 (SaveSubmittedResult… FinishOnline) bị cắt ở mép phải hình. | — | Phần 2 đánh số 31–55 (ghi trong dòng v2.5 của R4). Trình vẽ `vpdraw.Seq` nới rộng khung khi nhãn self-message vượt mép. |
| 2.4 | R4 §2.2 – ERD logic economy | Cột giả `"Currency":` | Xem mục 1 | Vẽ lại |

Các sơ đồ khác **đã khớp**: tên trong sequence/class diagram có trong code; 163 endpoint / 31 controller khớp; tên index có trong `Database.sql`; trạng thái SM-08 và SM-11 đúng bằng CHECK constraint; các nút trong screen flow khớp scene Unity; mọi sơ đồ chỉ dùng tiếng Anh.

## 3. Văn bản chưa khớp code hoặc giao diện

| # | Chỗ | Trước | Bằng chứng | Sau |
|---|---|---|---|---|
| 3.1 | R3 UC ranked singles | "the matchmaking worker pairs two searching players…" | Không có worker ghép trận. Các hosted service là DedicatedLeaseMonitor, HybridAiWorker, ModerationExpiryWorker, PasswordRecoveryMailQueue, SocialMediaCleanup. Việc ghép trận chạy trong `OnlineGameService.RankedSearch.cs` mỗi khi client hỏi trạng thái lượt tìm. | "the API pairs … when a searching client polls its search" |
| 3.2 | R3 MSG28, R6 bước offline | "Đang luyện tập ngoại tuyến · {n} mục chờ đồng bộ" | `TrainingAccessOverlay.cs:35-36`: tiêu đề "Đang luyện tập ngoại tuyến", dòng chi tiết "{n} mục chờ đồng bộ · tự gửi khi bạn đăng nhập" | Trích đúng tiêu đề và dòng chi tiết |
| 3.3 | R6 §3 (hướng dẫn WF-01, cú đánh) | "Bạn thả nút hơi sớm/muộn" (câu tự gộp) | `QuickCoachingRules.cs:52-53` có hai câu riêng | Trích đúng hai câu |
| 3.4 | R3 §4.4 | SM-03 có các trạng thái Active / Abandoned / Completed mà không nói chúng được lưu thế nào (bảng TrainingSessions không có cột status) | `TrainingSessions.IsCurrent`, `Completed`, index `TrainingSessions_Current_Idx`; `GameRepository.Training.cs:53-57` | Thêm dòng "Stored as" cho SM-03, SM-08 và SM-11 |
| 3.5 | R5 bảng test case | Ca workflow ghi "W01 … W04" trong khi R1, R3, R4, R6 dùng WF-01 … WF-04 | — | Đổi thành WF-01 … WF-04 (mã TC-W01… giữ nguyên). Workbook Test Cases lên 2.3. |
| 3.5b | R3 NS-07 và FR-16 | "heartbeats every 8 s" và "The server sends heartbeats to the API every 8 seconds" | `DedicatedWorker.cs` gửi heartbeat rồi `Task.Delay(5000)`; lease mặc định 45 giây (`DedicatedServerSettings`, `DedicatedServer__LeaseSeconds: "45"` trong compose). 8 giây là `OnlineMatch:HeartbeatSeconds` của client. | 5 giây, lease 45 giây; câu về client 8 giây giữ nguyên |
| 3.6 | R1, R2 | "email" (3 chỗ), còn lại cả bộ viết "e-mail" | — | Đổi thành "e-mail" |
| 3.7 | R1 §7 | "backend API", còn lại cả bộ viết "Web API" | — | Đổi thành "Web API" |

## 4. Trạng thái đã cũ (logic theo thời gian)

| # | Trước (v2.4) | Bằng chứng | Sau (v2.5) |
|---|---|---|---|
| 4.1 | "CI of main is red since run 124"; staging chạy 92c40d2 | GitHub Actions: run **130** (19dbdb1) và **131** (ab7a797) ngày 02/12 đều *success*, job "Deploy Linux development" cũng *success* | R1, R2, R4, R6: run 124–129 thất bại, run 130–131 xanh và đã triển khai; **staging chạy ab7a797** |
| 4.2 | D-51 (nút Chơi không đọc được chữ) còn mở | Commit `19dbdb1 Fix: Color UI` (Nguyễn Văn Thành Đạt, 02/12 19:48). Trong `Menu.unity`, tiêu đề nút Chơi bị gỡ khỏi nhóm tô chữ trắng; commit này cũng đổi `Login.unity` và font menu. | D-51 = **Fixed**, chờ kiểm lại trên bản build Windows mới (bản RC 95add70 build trước khi có bản sửa). Lỗi đã sửa tăng từ 30 lên 31; lỗi còn mở giảm từ 20 xuống 19. |
| 4.3 | — | 5 commit `explain…` của Trần Nguyễn Hiếu Thuận: `git diff -w` chỉ thấy thay đổi trong chú thích | Ghi vào đoạn trạng thái sau baseline |
| 4.4 | D-50 còn mở | Không có thay đổi nào ở luồng đăng nhập sau 95add70 | **Giữ Open** |
| 4.5 | R6: "95add70, the latest commit of main on that day" | Ngày 02/12 còn hai commit sau đó (19dbdb1, ab7a797) | "the latest commit of main when it was built" |
| 4.6 | R2, R7: số commit tính tại 95add70 | `git shortlog` trên origin/main | Tính lại tại ab7a797: tổng 416 commit (Đạt 140, Thuận 20) |
| 4.6b | R6 §2.2 C (và R7): "Current status: … run 103 deployed main @ adcb4e2 on 25/11/2026". Câu này còn sót từ v1.x, vì luật thay thế không khớp với chữ in đậm `**Current status:**`. | GitHub Actions: run 130–131 | "Status on 03/12/2026: … runs 130 and 131 … ab7a797" |
| 4.6c | R5: các ca TC-N01, N06, N08 ghi "Not run: planned in It-5 / It-6." trong khi It-5 đã qua | Kế hoạch It-6 (30/11–13/12) | "Not run yet; planned in It-6 (30/11–13/12/2026)." |
| 4.7 | R5: 241/241 lượt dò uptime | Log dò tự động | 311/311 (đến 03/12 02:08 UTC) |

## 5. Các chỗ đã soát và không có xung đột

- "login" chỉ dùng làm danh từ (tên màn hình).
- "analyze" chỉ xuất hiện trong đường dẫn API.
- Player / Host / Guest là vai trò trong phòng.
- Các chuỗi giao diện R5 trích từ chuỗi do runtime ghép.
- Các con số xuyên báo cáo nhất quán: 81 UC, 36 FR, 60 bảng, 163 endpoint, 51 lỗi.

## 6. Còn lại, cần nhóm làm

1. **Canva slide 14:** vẫn dùng hình ERD khái niệm cũ (MATCH, MATCH_GAME, RATING_CHANGE). Cần thay bằng `Report_v2/diagrams/png/r4v2_cerd_match.png` (bản 03/12). Slide nào dùng sơ đồ ngữ cảnh có ô S3 cũng cần thay bằng `r3v2_context.png` mới.
2. **D-51:** build lại bản Windows từ main @ ab7a797 rồi kiểm lại nút Chơi, trước khi dùng bản build đó cho buổi bảo vệ.
3. **Trang 100 câu hỏi:** đã cập nhật và đăng lại (phiên bản 3, chế độ riêng tư) với các nội dung: CI xanh từ run 130, 19 lỗi mở, D-51 đã sửa, WF-0x, slide 14.
4. **Caddyfile trong repo chưa khớp máy chủ.** Site `pgadmin.tad-min.io.vn` chỉ có trên staging. Nên đưa site này vào `deploy/linux/Caddyfile`, để cài lại máy chủ từ repo vẫn có pgAdmin. Cũng cần xem lại việc trang đăng nhập pgAdmin đang mở công khai ra Internet: có thể giới hạn IP, thêm basic auth ở Caddy, hoặc chỉ truy cập qua SSH tunnel.
5. Sequence "dedicated part 2" vẫn ghi `Runner.Shutdown()` như một bước nội bộ của worker. Cách ghi này chấp nhận được nhưng chưa tách thành lifeline riêng.

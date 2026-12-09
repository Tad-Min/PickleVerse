# PickleVerse: nghiên cứu điều khiển đánh bóng bằng chuột

Ngày nghiên cứu: 09/12/2026. Phiên bản đề xuất: 0.3.
Cơ sở code: `ceb2cf9` (main sau PR #32), worktree `claude/agitated-euler-664369`.

Đây là tài liệu nghiên cứu để thảo luận. Ngày 09/12/2026, người dùng chọn **phương án B**. Prototype giai đoạn 1 được làm trong trận đấu với máy, bật bằng F2 (mục 12). Sau đó điều khiển chuột được đưa vào chính thức ở mọi chế độ: đấu máy, trực tuyến (kể cả phòng tự tạo), luyện tập và hướng dẫn. Người chơi chọn kiểu đánh trong **Cài đặt → Điều khiển → Kiểu đánh bóng** (mục 13). Bàn phím J/K/L vẫn là mặc định. Cảm ứng không đổi. Mọi tham số (thời gian nạp, tốc độ, bán kính sai số, ngưỡng vùng sân) vẫn là giả thuyết thiết kế, cần kiểm chứng bằng playtest.

Ý tưởng lấy cảm hứng từ cơ chế của Just Volleyball: con trỏ là điểm bóng rơi, giữ chuột để nạp lực. PickleVerse chỉ tham khảo cơ chế. Không dùng tên, hình ảnh, âm thanh hay nội dung nào của game đó.

## 0. Tóm tắt

- **Yêu cầu.** WASD vẫn để di chuyển, Shift vẫn để chạy. Mọi thao tác đánh chuyển sang chuột: giữ để nạp lực, thả để vung, chỗ đặt chuột trên sân đối phương là chỗ bóng rơi.
- **Thay đổi bản chất.** Hiện tại người chơi *chọn kỹ thuật* (J/K/L, U/I), rồi game tự chọn đích trong vài vị trí cố định. Khi chuyển sang chuột, người chơi *chọn đích và lực*, còn game suy ra kỹ thuật từ ngữ cảnh. Pickleball có nhiều cú mềm khác nhau (dink, drop, reset, lob), nên chỉ lực và đích thì chưa đủ để tách hết các cú. Mỗi phương án dưới đây giải bài toán này theo một cách.
- **Ba phương án.**
  - **A:** một nút, game suy toàn bộ từ ngữ cảnh.
  - **B:** hai nút chuột cho hai họ cú (trái là đánh mạnh, phải là chạm mềm), cộng thêm ngữ cảnh.
  - **C:** khóa đích rồi vuốt chuột để chọn xoáy.
- **Khuyến nghị: phương án B.** Làm prototype offline trước (bản sao BotMatch), sau đó mới đưa lên online. Xoáy thật (bóng cong, Magnus) để giai đoạn sau. Khi đó có thể ghép thao tác vuốt ngang của C vào B.
- **Quyết định nền tảng chung.** Vòng đích nên đặt theo tọa độ sân, không lấy theo tia chiếu từ con trỏ màn hình. Lý do: khi người chơi đứng cuối sân, cả nửa sân đối phương chỉ chiếm khoảng 165 px chiều dọc ở 1080p (mục 2.7). Camera đánh đơn còn bám theo người chơi, nên đích sẽ trượt khi người chơi chạy ngang.

## 1. Yêu cầu và tiêu chí thành công

| # | Yêu cầu | Tiêu chí kiểm chứng |
|---|---|---|
| R1 | Giữ WASD (và Shift chạy) để di chuyển | Không đổi `MatchMovement`, `GameAction.Forward…Run` |
| R2 | Toàn bộ thao tác đánh qua chuột | Đánh được mọi kỹ thuật mà không chạm J/K/L/U/I |
| R3 | Giữ chuột để nạp lực | Có thanh lực, lực ảnh hưởng tốc độ, cung bóng và độ rủi ro |
| R4 | Con trỏ là điểm đích | Cú Perfect rơi cách đích ≤ 10–15 cm |
| R5 | Vẫn dùng linh hoạt các kỹ thuật pickleball | Làm được serve, return, dink, drop/third-shot drop, drive, lob, volley (punch/block), smash, reset, speed-up, và có định hướng cho xoáy |
| R6 | Không làm hỏng luật, bot, online | Lỗi bếp, hai lần nảy, đà sau vô lê vẫn đúng. Bot vẫn đánh được. Trận online vẫn do server quyết định |

## 2. Hiện trạng trong code

### 2.1 Luồng đánh bóng hiện tại (offline)

```
Phím J/K/L/U/I ─► GameControls.ShotMask ─► ShotInput.Tick   (chốt cú khi nhả phím gốc đầu tiên)
  ─► BotMatch.RequestShot ─► PaddleContact.Anticipation      (dự đoán điểm chạm; chọn delay 0,10 s … ContactDelay + 0,08 s)
  ─► MatchActor.Swing                                         (chọn clip FH/BH theo điểm chạm dự đoán)
  ─► mỗi tick 120 Hz: BotMatch.TryContact                     (cửa sổ ±65 ms; Perfect: ±30 ms và ≤ 14,5 cm)
  ─► SinglesRules.Hit                                         (bếp, hai lần nảy, chạm trước lưới…)
  ─► BotMatch.Launch ─► ShotTrajectory.Target + Launch ─► BallFlight
```

Tệp chính:
- [ShotInput.cs](../../My%20project/Assets/Scripts/LocalMatch/ShotInput.cs): `ShotKind`, `ShotIntent`, bộ đọc tổ hợp phím.
- [ShotTrajectory.cs](../../My%20project/Assets/Scripts/LocalMatch/ShotTrajectory.cs): đích và cung bóng.
- [PaddleContact.cs](../../My%20project/Assets/Scripts/LocalMatch/PaddleContact.cs): hitbox, cửa sổ thời gian, dự đoán điểm chạm.
- [MatchActor.cs](../../My%20project/Assets/Scripts/LocalMatch/MatchActor.cs): clip vung và đồng hồ vung.
- [BotMatch.cs](../../My%20project/Assets/Scripts/LocalMatch/BotMatch.cs): vòng lặp trận.
- [GameSettings.cs](../../My%20project/Assets/Scripts/Settings/GameSettings.cs): `GameAction`, đổi phím.

"Thả phím là bắt đầu vung" là nhịp mà người chơi đã quen. Cơ chế "giữ chuột nạp lực, thả để vung" giữ đúng nhịp này.

### 2.2 Các kỹ thuật đang có

| Kỹ thuật (`ShotKind`) | Phím | Thời điểm chạm | ContactDelay | Clip | Đích hiện tại | Đỉnh cung |
|---|---|---|---|---|---|---|
| Drive / Đánh bạt | J (hoặc K+U) | sau nảy | 0,433 s | Groundstroke FH/BH | x theo bóng (kẹp ±2,25 m), sâu 5,05 m | ≥ 2,25 m (có U: ≥ 1,65 m) |
| Dink / Bóng ngắn | K | sau nảy | 0,367 s | Dink FH/BH | sâu 1,45 m | ≥ 1,5 m |
| Drop / Bỏ nhỏ | J+K | sau nảy | 0,533 s | ThirdShotDrop FH/BH | sâu 1,45 m | ≥ 1,5 m |
| Volley / Vô lê | L | trước nảy | 0,233 s | Volley FH/BH | sâu 5,05 m | 2,25 / 1,65 m |
| Reset / Hãm bóng | K+L | trước nảy | 0,233 s | Volley FH/BH | sâu 1,45 m | ≥ 1,5 m |
| Smash / Đập bóng | J+L | khi bóng cao ≥ 1,65 m | 0,5 s | Overhead | sâu 4,1 m | y + 0,10 m |
| Serve / Giao bóng | J (U: sâu, I: rộng) | – | 0,8 s | Serve underhand | x ∓1,35 hoặc ∓2,05 m, sâu 4,75 hoặc 5,8 m | 2,25 / 1,65 m |

Thêm I (chéo) thì đặt x = ∓1,9 m. Online không cho bật U và I cùng lúc (`NetworkMatch.TrySwing`). Game không có `ShotKind` Lob, nhưng dịch vụ AI coaching đã có nhãn `"Lob"` (`src/AiService/app/engine.py`, `TECHNIQUES`).

### 2.3 Hệ quả cho việc nhắm bằng chuột

- **Đích hiện tại không tự do.** Mỗi cú chỉ có hai hướng (thẳng/chéo) và một độ sâu cố định. Mô hình con trỏ là điểm rơi phải thay `ShotTrajectory.Target` bằng đích người chơi đưa vào. Cách đặt đích hiện tại vẫn dùng được làm "đích mặc định" cho bàn phím cổ điển, cảm ứng và bot.
- **Bóng rơi đúng vào đích.** `BallFlight.Launch(from, target, apex)` giải ra vận tốc để bóng rơi đúng điểm đích. Vòng lặp trong `ShotTrajectory.Launch` tự nâng cung (mỗi lần 0,15 m, tối đa 28 lần) cho đến khi bóng qua lưới với lề an toàn (0,045 / 0,10 / 0,14 m). Vì vậy hiện gần như không có lỗi ngoài sân hay mắc lưới do người chơi nhắm. Khi đích hoàn toàn tự do, rủi ro phải đến từ một cơ chế sai số mới (mục 4.3).
- **Không có xoáy.** `BallFlight` chỉ có trọng lực. Khi nảy, bóng giữ 73% vận tốc dọc và 84% vận tốc ngang. Muốn có xoáy thật phải sửa vật lý bóng và mọi chỗ dự đoán bóng (mục 7.3).

### 2.4 Bot

- [LocalBot.cs](../../My%20project/Assets/Scripts/LocalMatch/LocalBot.cs) (Dễ/Vừa/Khó) và [BhTreeBot.cs](../../My%20project/Assets/Scripts/LocalMatch/BhTreeBot.cs) (Tự động/Elo) đều tạo `ShotIntent` rồi gọi `RequestShot`. Đích của bot lấy từ `ShotTrajectory.Target` cộng sai số cố định `AimError` (Dễ 0,30 m, Vừa 0,16 m, Khó 0,08 m). Bot không đọc input của người.
- BhTreeBot (cấp 2) chọn thẳng hoặc chéo bằng cách so khoảng cách tới đối thủ. Đây là điểm mở rộng tự nhiên để bot chọn đích tự do.
- Online, `NetworkMatch.Bots.LaunchBall` dùng cùng `ShotTrajectory` cộng `AimError` của `MultiplayerBot`.
- Bot di chuyển bằng cách mô phỏng `BallFlight` (`PredictContact`). Nếu vật lý bóng đổi (xoáy), bot tự thấy quỹ đạo mới, miễn là mọi chỗ dự đoán dùng chung một hàm.

### 2.5 Online (Photon, server có thẩm quyền)

```
Client: ShotInput ─► NetworkPlayer.TickShot ─► (dự đoán clip vung cục bộ: Actor.RenderNetworkSwing)
        ─► ShotServerRpc → gói "shot" [kind, attack, cross, axes.x, axes.y, run, requestId, epoch]
Server: NetworkPlayer.ShotFrom ─► NetworkMatch.TrySwing ─► Anticipation (trạng thái bóng của server)
        ─► BeginSwing ─► broadcast "swing" ─► StepSimulation: chạm, PickleballRules.Hit, LaunchBall
        ─► broadcast "contact" (kèm vận tốc bóng) ─► client trình diễn
```

- Các tệp liên quan:
  - [NetworkPlayer.cs](../../My%20project/Assets/Scripts/Multiplayer/NetworkPlayer.cs)
  - [NetworkPlayer.Photon.cs](../../My%20project/Assets/Scripts/Multiplayer/NetworkPlayer.Photon.cs)
  - [NetworkMatch.cs](../../My%20project/Assets/Scripts/Multiplayer/NetworkMatch.cs)
  - [BotMatchGameplayService.cs](../../My%20project/Assets/Scripts/Multiplayer/BotMatchGameplayService.cs)
- Enum online ([RoomModels.cs](../../My%20project/Assets/Scripts/Entites/Multiplayer/RoomModels.cs)) đã có `SpeedUp` và `Punch`. Hai giá trị này được quy đổi về Drive+lực và Volley+lực.
- Vị trí và vận tốc bóng (`BallFrame`) đi từ server xuống. Client không tự tính quỹ đạo bóng mà chỉ dự đoán clip vung của mình.
- Đích nhắm chỉ cần gửi **một lần lúc thả** cùng gói "shot". Không cần stream vị trí con trỏ liên tục.

### 2.6 Luật liên quan

- Offline: [SinglesRules.cs](../../My%20project/Assets/Scripts/LocalMatch/Rules/SinglesRules.cs).
- Online: [PickleballRules.cs](../../My%20project/Assets/Scripts/Multiplayer/PickleballRules.cs).
- Kích thước sân: nửa rộng 3,048 m, nửa dài 6,706 m, bếp sâu 2,134 m. Lưới cao 0,864 m ở giữa và 0,914 m ở cột.
- Các lỗi do thao tác đánh gây ra:
  - vô lê trong bếp;
  - đà sau vô lê chạm bếp;
  - hai lần nảy (vô lê ở cú 1–2);
  - giao bóng rơi vào bếp hoặc sai ô;
  - ngoài sân;
  - không qua lưới.

### 2.7 Camera và độ phân giải khi nhắm

[CourtFollowView.cs](../../My%20project/Assets/Scripts/LocalMatch/CourtFollowView.cs):
- **Đánh đơn:** camera cao 5,3 m, lùi 4,25 m sau người chơi, **bám theo x của người chơi**, FOV 56°, mở rộng tối đa thêm 8°.
- **Đánh đôi:** camera cố định ở x = 0, cao 6,5 m, FOV 64°.

Ước tính bằng cách tính lại hình học của `CourtFollowView` ở 1920×1080, bỏ qua độ trễ làm mượt:

| Vị trí người chơi | Bếp đối phương (cao) | Từ vạch bếp tới cuối sân (cao) | Độ sâu mỗi pixel ở sân sau | Bề rộng sân ở vạch cuối |
|---|---|---|---|---|
| Cuối sân | ~67 px | ~98 px | ~4,6 cm/px | ~342 px |
| Sát vạch bếp | ~134 px | ~177 px | ~2,6 cm/px | ~452 px |

Hệ quả:
1. Nếu nhắm bằng tia chiếu từ con trỏ màn hình xuống sân, chiều sâu rất chật. Chỉ một dịch chuyển chuột nhỏ đã đổi đích hàng mét.
2. Camera đánh đơn bám theo x, nên khi giữ con trỏ đứng yên mà chạy ngang thì đích cũng trượt ngang theo.

Vì vậy mục 4.1 đề xuất vòng đích theo tọa độ sân.

### 2.8 HUD và nội dung đang phụ thuộc phím

- [MatchHud.cs](../../My%20project/Assets/Scripts/LocalMatch/MatchHud.cs) có `selection`, `timing`, `shotPanel`, `help`, nằm trong `Scenes/BotMatch.unity`.
- [MultiplayerCourtUI.cs](../../My%20project/Assets/Scripts/Multiplayer/MultiplayerCourtUI.cs) có các trường tương tự, nằm trong `Scenes/MultiplayerCourt.unity`.
- Hai đĩa đánh dấu `IncomingLanding` và `ShotAim` (`BotMatch.landingMarker`, `aimMarker`) đã có. `aimMarker` đang hiện đích cố định trong lúc vung.
- Nội dung bài học gắn với tổ hợp phím:
  - [TutorialCurriculum.cs](../../My%20project/Assets/Scripts/LocalMatch/TutorialCurriculum.cs) có 9 bài đánh theo mask phím (1, 2, 4, 9, 10, 12, 17, 18, 20).
  - [TrainingDirector.cs](../../My%20project/Assets/Scripts/LocalMatch/TrainingDirector.cs) chấm bài theo "kỹ thuật mong đợi".
- [ActorTelemetry.cs](../../My%20project/Assets/Scripts/LocalMatch/ActorTelemetry.cs) gửi `kind/technique` cho AI coaching. Dịch vụ AI có mã lỗi `WrongInput` (chọn sai tổ hợp).

## 3. Tham khảo cơ chế từ game khác

### 3.1 Just Volleyball

Theo hướng dẫn của người chơi, chủ yếu dựa trên bản demo. Bản chính thức có thể khác.

- **Con trỏ là điểm rơi trên sân đối phương**, không phải hướng. Có phím đặt lại con trỏ về nhân vật giữa các pha. Sàn có chỉ báo điểm bóng sẽ rơi.
- **Chuột trái giữ để nạp tốc độ vung. Chạm nhanh là cú chạm nhẹ không nạp** (bỏ nhỏ/feint). Thả gần đỉnh cú nhảy cho lực mạnh nhất. Không thấy nhắc tới hỗ trợ nhắm tự động.
- **Biến thể chọn bằng phím di chuyển giữ lúc chạm bóng:** một phím cho lực mạnh và cắm, hai phím cho bóng cong trái/phải, một phím cho float khi giao. Xoáy làm bóng rơi lệch khỏi điểm nhắm, nên người chơi phải tự nhắm bù.
- **Giao bóng hai bước:** bấm để tung bóng (vị trí con trỏ quyết định tung tại chỗ hay về trước), nhắm, rồi bấm để đánh. Giữ khi tung thì tăng độ cao tung và lực giao.

### 3.2 Game pickleball trên PC

- **PicklePop:** kéo thả chuột để chọn cú. Chạm là trả an toàn, kéo ngang để ngắm, kéo lên là drive (độ dài kéo là độ sâu), kéo rất xa là lob, kéo xuống là dink, thả là đánh. Nhân vật tự di chuyển.
- **Pickleball Pro:** một nút, game tự chọn cú phù hợp với vị trí. Đây là tiền lệ cho cách suy kỹ thuật từ ngữ cảnh.

### 3.3 Quy ước chung của thể loại game tennis

Đây là kiến thức chung về thể loại, không trích nguồn cụ thể:
- mỗi nút một kiểu xoáy (topspin, phẳng, cắt);
- giữ nút trước khi bóng tới để nạp lực;
- cần analog để chỉnh hướng;
- đánh sớm hoặc muộn làm bóng lệch hướng.

### 3.4 Bài học cho PickleVerse

1. **Con trỏ là điểm rơi rất trực quan.** Cần vòng đích rõ ràng và chỉ báo rủi ro.
2. **Chạm nhẹ để mềm, giữ lâu để mạnh** khớp với pickleball, vì phần lớn cú là cú mềm. Nhưng pickleball có cả mềm thấp (dink, drop, reset) và mềm cao (lob). Chỉ dùng lực sẽ thiếu một chiều thông tin. Thông tin này có thể lấy từ vị trí đích (A), nút thứ hai (B), hoặc cử chỉ (C).
3. **Không mượn WASD cho xoáy.** Just Volleyball làm được vì người chơi đang bay khi đập bóng. Trong pickleball, người chơi thường đang chạy hoặc bước khi đánh, nên WASD phải giữ cho di chuyển.
4. **Xoáy làm lệch điểm rơi** tạo thêm kỹ năng nhưng tăng độ khó và tăng việc phải làm cho bot và online. Nên để sau.

## 4. Nền tảng chung cho cả ba phương án

### 4.1 Vòng đích theo tọa độ sân

| Cách | Ưu | Nhược |
|---|---|---|
| (a) Tia chiếu từ con trỏ màn hình xuống mặt sân | Đúng nghĩa đen "di chuột tới đâu, bóng tới đó"; thấy ngay con trỏ hệ điều hành | Chiều sâu chật (~4,6 cm/px khi đứng cuối sân); đích trượt khi chạy ngang vì camera bám x; con trỏ dễ lọt ra ngoài cửa sổ hoặc bấm nhầm UI |
| (b) **Ẩn và khóa con trỏ, chuột di chuyển vòng đích theo mét trên sân** | Độ nhạy đều trên toàn sân; đích đứng yên khi chạy; chỉnh riêng độ nhạy chiều sâu | Phải làm vòng đích và chỉnh độ nhạy; cảm giác giống tâm ngắm hơn là con trỏ |

**Đề xuất:** dùng (b) làm mặc định, giữ (a) làm tùy chọn để so sánh khi playtest. Với người chơi, vòng đích vẫn là "con trỏ trên sân": di chuột tới đâu thì vòng đích tới đó, và bóng bay tới vòng đích.

Hành vi vòng đích:
- Chỉ nằm trong **vùng nhắm** là sân đối phương cộng lề 0,3 m. Không bao giờ sang sân mình.
- Khi giao bóng, chỉ nằm trong ô giao chéo cộng lề.
- Sau mỗi điểm, đặt lại về giữa sân đối phương. Nút giữa chuột cũng đặt lại.
- Lật theo bên sân khi đổi sân.

### 4.2 Mô hình bay: đích + nhịp → thời gian bay → vận tốc

Ngoài `BallFlight.Launch(from, target, apex)` hiện có, bổ sung bộ giải theo **nhịp** (tốc độ ngang):
- v = f(lực, họ cú);
- T = khoảng cách / v;
- vy = (y_đích − y₀ + ½·g·T²) / T.

Ràng buộc:
- Qua lưới với lề an toàn. Giữ vòng tự nâng cung hiện có, tức là giảm nhịp nếu cần.
- Đỉnh cung ≤ 5,5 m.
- Có trần tốc độ.

Hệ quả: **lob, dink, drop, drive không cần là nút riêng.** Chúng là các vùng khác nhau trong không gian (đích, nhịp):

| Ví dụ (tính tay, giả thuyết) | Kết quả |
|---|---|
| Dink 3,5 m, v = 3,5 m/s, chạm 0,6 m | T ≈ 1,0 s, đỉnh ≈ 1,56 m (khớp mức 1,5 m hiện tại) |
| Dink chéo 4,5 m, cùng nhịp | T ≈ 1,3 s, đỉnh ≈ 2,4 m: bóng bổng, dễ bị đập. Dink chéo cần nạp nhiều hơn một chút, đúng với thực tế |
| Drop từ cuối sân vào bếp (8 m), v = 6 m/s | T ≈ 1,33 s, đỉnh ≈ 2,55 m (third-shot drop hợp lý) |
| Lob sâu (11 m), nhịp thấp | Đỉnh bị chặn ở 5,5 m, T ≈ 2,0 s |
| Drive 11 m, v ≈ 14,7 m/s, chạm 0,9 m | T ≈ 0,75 s, đỉnh ≈ 1,2 m, qua lưới ở độ cao ≈ 1,1 m |
| Speed-up từ bóng thấp 0,5 m, v = 16 m/s | Không qua lưới, bộ giải tự hạ nhịp và hiện "lực bị giới hạn". Người chơi học được rằng không nên tấn công bóng thấp |

### 4.3 Sai số và rủi ro ngoài sân

- Điểm rơi thực = đích + sai số ngẫu nhiên. Hạt giống lấy theo số cú hoặc `requestId`, để server, replay và test tái lập được kết quả.
- Bán kính sai số:
  - tăng theo lực²;
  - tăng khi chạm không chuẩn (Good lớn hơn Perfect);
  - tăng khi chạm trong thế khó: bóng tới nhanh, với người, muốn đánh mạnh từ bóng thấp;
  - giảm khi đứng cân bằng.
- Giả thuyết ban đầu: Perfect 0,10 + 0,35·c² m; Good 0,25 + 0,90·c² m (c là lực, từ 0 đến 1).
- Thêm một phần sai số độ cao cho cú Good khi lực cao, để có thể mắc lưới.
- HUD vẽ **vòng sai số** quanh vòng đích, to dần khi nạp. Người chơi thấy ngay rủi ro khi nhắm sát vạch với lực mạnh. Cơ chế này thay cho việc chặn hẳn đích sát vạch.

### 4.4 Vòng đời nhấn, giữ, thả

- **Trạng thái:** Rảnh → Nạp (nhấn) → Vung (thả) → Khóa (hết `Duration`) → Rảnh. Giữ quy tắc của `ShotInput`: thao tác trong lúc khóa bị bỏ, phải nhả ra rồi nhấn lại.
- **Nạp:** đầy sau khoảng 0,55 s (giả thuyết). Chạm dưới 0,12 s tính là lực 0. Nếu tiếp tục giữ quá 0,4 s sau khi đầy, lực vẫn ở mức tối đa nhưng sai số tăng dần. Mục đích là để người chơi không giữ sẵn suốt pha bóng.
- **Thả là vung**, như hiện tại. Thời gian từ thả tới chạm hiện khác nhau theo kỹ thuật (0,233–0,533 s). Khi game tự suy ra kỹ thuật, người chơi khó cảm nhận sự khác biệt này. Có hai cách xử lý:
  1. Co giãn clip để `ContactDelay` nằm trong một dải hẹp, khoảng 0,3–0,4 s.
  2. **Đệm thả sớm:** nếu người chơi thả sớm tối đa khoảng 0,25 s, game tự lùi lúc bắt đầu vung cho khớp điểm chạm (mở rộng `PaddleContact.Anticipation`).

  Nên thử cách 2 trước, vì không phải sửa animation.
- **Thả khi bóng không trong tầm:** nếu không dự đoán được điểm chạm trong cửa sổ, game không vung và hiện "Bóng chưa tới", để tránh vung hụt vô tình. Giao bóng là ngoại lệ. Kéo theo đó, số lần `Miss` trong telemetry sẽ giảm.
- **Hủy:**
  - Backspace (giữ `GameAction.CancelShot`);
  - mất focus;
  - mở cài đặt hoặc tạm dừng;
  - riêng phương án B: đang giữ nút này mà bấm nút kia.
- **Con trỏ hệ điều hành:** khóa trong pha bóng, mở lại khi Esc, cài đặt, tạm dừng, bảng đầu hàng hoặc modal. Click lúc con trỏ đang nằm trên UI không tính là cú đánh.

### 4.5 Suy ra kỹ thuật lúc thả

Dữ liệu sẵn có lúc thả:
- `Anticipation` cho điểm chạm dự đoán, từ đó biết bóng đã nảy chưa và độ cao lúc chạm;
- vị trí chân (`InKitchen`, z);
- số cú `Rules.Stroke` (giao, trả giao, cú thứ ba);
- tốc độ bóng tới;
- thêm đích, lực, và nút đã dùng (phương án B).

Kỹ thuật suy ra quyết định các việc sau:
- clip và `ContactDelay`;
- cổng thời điểm chạm (`AfterBounce`/`BeforeBounce`);
- luật Smash (chạm ≥ 1,65 m);
- nhãn trên HUD;
- telemetry và AI coaching.

Quy ước vùng (giả thuyết):
- **Vùng đích:** Bếp (|z| ≤ 2,13 m), Giữa (2,13–4,5 m), Sâu (> 4,5 m).
- **Vùng người:** Gần lưới (|z| ≤ 3,0 m), Chuyển tiếp (3,0–5,2 m), Cuối sân (> 5,2 m).

### 4.6 Bảo vệ luật

- **Hai lần nảy.** Ở cú 1–2, game luôn chờ bóng nảy rồi mới đánh, giống phím J/K hiện tại vốn không thể vô lê. Như vậy người chơi không phạm lỗi hai lần nảy vì game suy sai. *Cần quyết định:* hiện tại bấm L ở cú 1 vẫn gây lỗi; với chuột thì lỗi này sẽ không còn xảy ra do thao tác.
- **Vô lê trong bếp.** Giữ là lỗi thật, vì luật và AI coaching dùng mã `Kitchen`. Thêm **cảnh báo**: vạch bếp sáng và vòng đích viền đỏ khi dự đoán là vô lê mà chân đang trong bếp. Có tùy chọn "Hỗ trợ bếp" cho Tutorial và bot Dễ: tự đổi sang chờ bóng nảy. Trận xếp hạng online phải dùng cùng một cấu hình cho mọi người.
- **Đà sau vô lê, chạm lưới:** không đổi.

## 5. Ba phương án

### 5.1 Phương án A: một nút, game suy ngữ cảnh

**Thao tác:**
- Chuột di chuyển vòng đích.
- Giữ chuột trái để nạp, thả để vung.
- Chuột phải dùng để hủy.
- Thanh lực chia hai dải màu: 0–35% là "mềm", 35–100% là "mạnh". Có độ trễ chuyển dải để không nhảy dải vì rung tay.

| Kỹ thuật | Cách thực hiện |
|---|---|
| Giao bóng | Vòng đích trong ô chéo. Lực thấp cho bóng bổng sâu an toàn, lực cao cho bóng căng |
| Trả giao | Game tự chờ bóng nảy. Đích sâu, dải mềm để bóng bổng sâu (kịp lên lưới) hoặc dải mạnh |
| Dink | Đứng gần lưới, đích trong bếp, chạm nhẹ |
| Drop / third-shot drop | Từ cuối sân hoặc chuyển tiếp, đích trong bếp, dải mềm phía cao (~25–35%) |
| Drive | Đích sâu, dải mạnh |
| Lob | Đích sâu, dải mềm (bộ giải ra cung cao) |
| Volley (punch) | Thả sớm để chạm trước nảy, chân ngoài bếp, dải mạnh |
| Block / Reset | Bóng tới nhanh, đích trong bếp, dải mềm (vô lê hoặc sau nảy) |
| Smash | Bóng chạm ở độ cao ≥ 1,65 m, dải mạnh |
| Speed-up | Từ thế dink, dải mạnh, đích vào người hoặc sân sau |
| Xoáy | Không chọn được. Dải mạnh mặc định có cảm giác topspin (cung thấp, nảy trượt), dải mềm có cảm giác cắt nhẹ (nảy chậm), chỉ thể hiện ở cách nảy |

- **Độ khó học:** dễ bắt đầu nhất. Nhưng cú drop "chắc tay" nằm sát ngưỡng 35%, chỉ lệch một chút là thành drive, mà hai cú có kết quả khác hẳn nhau. Lob và drop chỉ khác ở vị trí đích. Trần kỹ năng thấp.
- **Rủi ro:**
  - nhầm dải lực (vượt ngưỡng);
  - lob ngoài ý muốn khi đặt đích quá sâu với lực mềm;
  - lỗi bếp do thả sớm khi đang đứng trong bếp (có cảnh báo);
  - ngoài sân khi lực cao và nhắm sát vạch (có vòng sai số).
- **Bot AI:** đơn giản. Bot chọn đích và lực. Cần chỉnh lại độ khó vì người chơi giờ nhắm chính xác hơn.
- **Online / độ trễ:** gói "shot" thêm đích (2 số thực) và lực (1 byte). Server tự suy kỹ thuật.
- **UI/HUD:**
  - vòng đích, vòng sai số;
  - thanh lực hai dải màu;
  - nhãn kỹ thuật dự đoán ("Bóng ngắn", "Lốp bóng"…);
  - cảnh báo bếp.

### 5.2 Phương án B: hai nút, hai họ cú (khuyến nghị)

**Thao tác:**
- **Chuột trái là họ "đánh mạnh" (topspin/phẳng):** drive, punch volley, speed-up, smash, giao căng.
- **Chuột phải là họ "chạm mềm" (cắt):** dink, drop, reset, block, lob, giao bổng.
- Mỗi họ có dải nhịp riêng (giả thuyết): trái 9 → 20 m/s, phải 3,5 → 9 m/s. Nhờ vậy lực được điều chỉnh mịn bên trong từng họ, và không có ngưỡng nào khiến drop vô tình thành drive.
- Đang giữ nút này mà bấm nút kia thì hủy cú. Backspace vẫn hủy được.
- Kỹ thuật cụ thể trong họ do ngữ cảnh quyết định.

| Kỹ thuật | Nút | Ngữ cảnh và cách thực hiện |
|---|---|---|
| Giao bóng căng | Trái | Vòng đích trong ô chéo, lực là độ căng |
| Giao bổng sâu | Phải | Vòng đích sâu trong ô chéo, cung cao an toàn |
| Trả giao | Trái hoặc phải | Game tự chờ bóng nảy. Phải + đích sâu cho bóng bổng sâu để kịp lên lưới (chiến thuật chuẩn). Trái để trả căng |
| Third-shot drop | Phải | Cú thứ ba, đích trong bếp, nạp khoảng một nửa |
| Drop / Reset từ chuyển tiếp | Phải | Đích trong bếp. Nếu bóng tới nhanh, game gắn nhãn Reset |
| Dink | Phải | Đứng gần lưới, sau nảy, đích trong bếp, chạm nhẹ. Dink chéo cần nạp thêm |
| Lob | Phải | Đích sâu (lực thấp cho đỉnh cao). Có thể lob từ vô lê |
| Drive | Trái | Sau nảy, đích tùy ý, lực là tốc độ |
| Speed-up | Trái | Từ thế dink, lực cao. Bóng thấp thì bị giới hạn lực (mục 4.2) |
| Punch volley | Trái | Chạm trước nảy, chân ngoài bếp, lực cao |
| Block volley / Reset volley | Phải | Chạm trước nảy, đích trong bếp |
| Smash / overhead | Trái | Điểm chạm dự đoán ≥ 1,65 m |
| Xoáy | Ngầm theo nút | Trái nảy thấp và trượt tới (topspin), phải nảy chậm và dừng (cắt). Giai đoạn 1b chỉ làm phần nảy. Giai đoạn 3 có thể thêm vuốt ngang để bóng cong |

- **Độ khó học:** thấp đến trung bình. Quy ước "trái là tấn công, phải là mềm" dễ nhớ và khớp ngôn ngữ pickleball (hard game và soft game). Người chơi phải học hai điều: dink chéo cần nạp thêm, drop từ cuối sân cần nạp khoảng một nửa. Đây là kỹ năng thật của môn.
- **Rủi ro:**
  - bấm nhầm nút (lob thay vì drive). Ít hơn A, vì hai họ tách bằng nút chứ không bằng ngưỡng lực;
  - chuột phải trên một số laptop hoặc touchpad khó giữ: cần cho đổi nút (ví dụ chuột phải ↔ chuột bên);
  - lỗi bếp và ngoài sân như phương án A, cũng có cảnh báo và vòng sai số.
- **Bot AI:** dễ nhất. Bot dùng đúng ba tham số như người (họ, lực, đích), nên luật và vật lý hoàn toàn giống nhau.
  - BhTreeBot đã có nhánh Dink, Drop, Reset, Volley, Smash. Chỉ cần sinh đích ứng viên: góc bếp, góc sâu, lob qua đầu đối thủ đang đứng lưới, đánh vào người.
  - AimError cộng vào đích như hiện tại.
  - Cần tập cho bot lùi đỡ lob và đỡ bóng góc rộng. `PredictContact` đã quét tới |z| < 9 m.
- **Online / độ trễ:**
  - gói "shot" thêm đích (2 số thực), lực (1 byte) và họ (1 bit), kèm kỹ thuật client tự suy để làm gợi ý;
  - server tự suy lại kỹ thuật bằng trạng thái bóng của nó, rồi broadcast "swing" kèm kỹ thuật thật. Đường sửa clip này đã có trong `ScheduleSwing`;
  - đích khóa lúc thả nên không phụ thuộc trễ mạng.
- **UI/HUD:**
  - thanh lực đổi màu theo nút (cam là mạnh, xanh là mềm);
  - nhãn dự đoán ("Bỏ nhỏ • 52%");
  - vòng đích, vòng sai số, cảnh báo bếp;
  - tùy chọn cung bay xem trước (đường chấm) cho người mới.

### 5.3 Phương án C: khóa đích rồi vuốt

**Thao tác:**
- Di chuột để đặt vòng đích.
- **Nhấn chuột trái để khóa đích và bắt đầu nạp.**
- Trong lúc giữ, chuyển động chuột thành cử chỉ:
  - kéo lên: topspin (họ mạnh);
  - kéo xuống: cắt (họ mềm);
  - kéo ngang: xoáy ngang (bóng cong);
  - kéo ít: bóng phẳng;
  - kéo quá xa: hủy.
- Thả để vung.

Mô hình này gần với `TouchShotGesture` hiện có (Center, Up, Left, Right, Cancel), nên có thể dùng chung cho điện thoại.

| Kỹ thuật | Cách thực hiện |
|---|---|
| Giao bóng | Khóa đích, vuốt lên để giao căng, vuốt xuống để giao cắt, vuốt ngang để giao xoáy cong |
| Dink / Drop / Reset | Vuốt xuống, lực nhẹ hoặc vừa, đích trong bếp (game suy theo vị trí) |
| Lob | Vuốt xuống, đích sâu, hoặc vuốt lên với lực thấp (topspin lob) |
| Drive / Speed-up / Punch | Vuốt lên, lực cao |
| Smash | Bóng cao, vuốt lên |
| Xoáy | Chọn rõ ràng theo hướng và độ dài vuốt. Bóng cong lệch khỏi điểm nhắm như Just Volleyball |

- **Độ khó học:** cao nhất. Người chơi phải ngắm, nạp, vuốt và canh thời điểm cùng lúc. Đích bị khóa từ lúc nhấn, nên không chỉnh được khi chạy tới bóng. Vuốt chuột ngay trước lúc chạm dễ làm lệch thời điểm thả.
- **Rủi ro:**
  - vuốt nhầm hướng;
  - hủy vô tình;
  - bóng cong ra ngoài sân;
  - khó đánh dink khi chỉ có một khoảnh khắc ngắn.
- **Bot AI:** phải chọn thêm xoáy. Toàn bộ dự đoán bóng (bot, `Anticipation`, landing marker, server) phải tính xoáy, nếu không bot sẽ đỡ trượt.
- **Online / độ trễ:**
  - thêm véc-tơ xoáy vào gói "shot" và vào `BallFrame`;
  - client đang ngoại suy bóng ở `LateUpdate` cũng phải tính xoáy, nếu không bóng bị giật;
  - đây là thay đổi lớn nhất về mạng.
- **UI/HUD:** mũi tên cử chỉ quanh vòng đích, chỉ báo xoáy, đường bay cong xem trước.

### 5.4 Biến thể đã cân nhắc và loại

- **Shift làm bộ chọn:** Shift đang là phím chạy.
- **WASD lúc chạm để chọn xoáy** (kiểu Just Volleyball): xung đột với di chuyển (mục 3.4).
- **Con lăn chuột chọn chế độ** (Phẳng / Topspin / Cắt / Lob) trước cú đánh: đổi chế độ giữa pha bóng chậm và dễ quên. Chỉ hợp làm bộ chọn kiểu giao bóng. Có thể thêm sau như tùy chọn.
- **Nút bên của chuột:** không phải chuột nào cũng có. Chỉ dùng làm nút gán thay thế.
- **Tự vung khi bóng tới** (thả chỉ để "sẵn sàng"): dễ nhất nhưng mất kỹ năng canh thời điểm, vốn là trục kỹ năng và dữ liệu telemetry hiện có. Thay bằng "đệm thả sớm" ở mục 4.4.

## 6. So sánh và khuyến nghị

| Tiêu chí | A: một nút | **B: hai nút** | C: khóa + vuốt |
|---|---|---|---|
| Đủ kỹ thuật pickleball | Đủ, nhưng lob/drop/drive phân biệt kém | **Đủ, rõ ràng** | Đủ, cộng thêm xoáy |
| Dễ học (15 phút đầu) | **Dễ nhất** | Dễ | Khó |
| Mơ hồ ý định | Cao (ngưỡng lực) | **Thấp** | Trung bình (vuốt) |
| Đánh vô tình / nhầm | Trung bình | **Thấp** | Cao |
| Xoáy | Ngầm | Ngầm, mở rộng được | **Rõ ràng** |
| Công sức (offline) | Thấp | Thấp–trung bình | Cao (cần vật lý xoáy) |
| Tác động bot | Thấp | **Thấp** | Cao |
| Tác động online | Thấp | **Thấp** | Cao (`BallFrame`, ngoại suy) |
| Dùng chung với cảm ứng | Trung bình | Trung bình | **Tốt** |

**Khuyến nghị: phương án B.**
- Đáp ứng đủ R1–R6 với rủi ro thấp nhất.
- Hai nút tương ứng đúng với hai mảng của pickleball (đánh mạnh và chạm mềm), nên người chơi ít bị game hiểu sai ý định.
- Bot và server chỉ cần nhận ba tham số giống người chơi.
- Xoáy rõ ràng của C có thể thêm sau, dưới dạng "vuốt ngang khi đang giữ" trên nền B, mà không phải làm lại.

Phương án A có thể có trong cùng prototype mà gần như không tốn thêm công: chỉ khác bộ phân loại. Nhờ vậy có thể so sánh A và B trực tiếp trong playtest nếu muốn.

## 7. Phạm vi thay đổi dự kiến (chưa làm)

### 7.1 Giai đoạn 1: prototype offline (BotMatch, phương án B)

| Phần | Tệp / thành phần | Thay đổi |
|---|---|---|
| Nhập chuột | **Mới** `LocalMatch/MouseShotInput.cs` | Máy trạng thái nhấn/giữ/thả/hủy/khóa (C# thuần, đọc `Mouse.current` qua lớp đệm để test được) |
| Vòng đích | **Mới** `LocalMatch/AimReticle.cs` | Đổi delta chuột thành mét trên sân; kẹp vào vùng nhắm; đặt lại vị trí; lật theo bên sân. Chỉ gắn vào đối tượng đã dựng sẵn trong scene |
| Phân loại | **Mới** `LocalMatch/ShotClassifier.cs` | Hàm thuần: (họ, lực, đích, điểm chạm dự đoán, vị trí chân, `Stroke`, tốc độ bóng) → `ShotKind` + nhãn |
| Bộ giải + sai số | `ShotTrajectory.cs` (+ có thể `ShotScatter.cs` mới) | `Solve(ball, target, pace, family)`; giữ `Target` cũ làm đích mặc định |
| Ý định cú | `ShotInput.cs` | `ShotIntent` thêm `target`, `charge`, `family`; thêm `ShotKind.Lob` (dùng lại clip Groundstroke/Dink) |
| Đệm thả sớm | `PaddleContact.cs` | Mở rộng `Anticipation` |
| Trận | `BotMatch.cs` | Nhánh nhập chuột trong `Update`/`TickInput`; `ShotTarget` dùng đích của intent; `UpdateVisuals` cho vòng đích và thanh lực; khóa và mở con trỏ |
| Nhân vật | `MatchActor.cs` | `ActionName` cho Lob |
| Cài đặt | `GameSettings.cs` | Kiểu điều khiển (Bàn phím cổ điển / Chuột), độ nhạy X/Y, chế độ vòng đích (sân/màn hình), các tùy chọn hỗ trợ, gán nút chuột (mảng `keys` hiện chỉ chứa `Key`) |
| Bot | `LocalBot.cs`, `BhTreeBot.cs` | Giai đoạn 1 giữ đích mặc định để so sánh. Giai đoạn 1c sinh đích tự do |
| Scene thử | **Mới** `Scenes/BotMatch_MouseAim.unity` (bản sao `BotMatch.unity`) | Dựng trong Editor: world-space Canvas cho vòng đích và vòng sai số; screen-space uGUI cho thanh lực, nhãn dự đoán và cảnh báo bếp trong `MatchHud`; bảng trợ giúp mới. **Không tạo UI bằng code** (AGENTS.md) |
| Cài đặt UI | `Scenes/UI/Settings.unity`, `SettingsScreen.cs` | Dựng trong Editor: chọn kiểu điều khiển, thanh trượt độ nhạy |

Giai đoạn 1b (nhỏ): thêm "lớp xoáy" (1 byte) cho bóng, để `BallFlight.Rebound` nảy khác nhau theo họ cú. Topspin trượt tới, cắt nảy chậm. Chưa có Magnus.

### 7.2 Giai đoạn 2: online

| Tệp | Thay đổi |
|---|---|
| `MultiplayerTypes.cs` (`ShotIntent`), `RoomModels.cs` (`ShotKind` + Lob) | Thêm trường đích, lực, họ |
| `NetworkPlayer.cs`, `NetworkPlayer.Photon.cs` | `TickShot` đọc chuột. Gói "shot" thêm trường mới. Khi đọc gói, kiểm tra độ dài để client phím cũ vẫn chạy |
| `NetworkMatch.cs` (`TrySwing`), `NetworkMatch.Bots.cs` (`LaunchBall`), `BotMatchGameplayService.cs` | Kiểm tra đích và lực (NaN, ngoài vùng → kẹp hoặc từ chối); server phân loại; sai số có hạt giống từ `requestId` |
| `NetworkPlayer.Presentation.cs` | Sửa clip khi kỹ thuật server khác gợi ý của client |
| `NetworkMatch.Coaching.cs`, `ActorTelemetry.cs` | Ghi đích, lực, sai lệch điểm rơi |
| `MultiplayerCourtUI.cs` + `Scenes/MultiplayerCourt.unity` | Vòng đích, thanh lực, nhãn (dựng trong Editor) |

Lực do client đo. Server chỉ chặn trên: lực không vượt quá thời gian giữ hợp lý. Có thể thêm gói "arm" lúc nhấn để server đo khoảng thời gian giữ, có dung sai khoảng 120 ms. Lợi ích gian lận ở đây thấp, vì lực là lựa chọn chứ không phải kỹ năng.

Vấn đề công bằng: người dùng cảm ứng vẫn chỉ có đích thẳng/chéo cố định. Trong trận xếp hạng, người dùng chuột sẽ có lợi thế (mục 9).

### 7.3 Giai đoạn 3 (tùy chọn): xoáy thật và vuốt ngang

- `BallFlight`: Magnus giản lược và nảy theo xoáy.
- Tất cả chỗ dự đoán phải dùng chung hàm này:
  - `BotMatch.PredictContact`, `NetworkMatch.Bots.PredictContact`;
  - `PaddleContact.Anticipation`;
  - landing marker;
  - `ServeBallMotion`;
  - ngoại suy bóng ở client.
- `BallFrame` thêm xoáy.
- Bộ giải lặp nhiều lần (bắn thử) để bóng xoáy vẫn rơi đúng đích.

### 7.4 Giai đoạn 4: nội dung và nền tảng khác

- `TutorialCurriculum`/`TutorialDirector`/`TutorialHud` và `TrainingDirector`/`TrainingHud` (scene Tutorial, Training): viết lại bài theo vùng đích và mức lực. Chấm bài theo kết quả (vùng rơi, độ cao qua lưới) thay vì theo tổ hợp phím.
- AI coaching: `contracts/hybrid-ai` thêm trường tùy chọn có phiên bản (đích, lực, sai lệch). Dùng nhãn `Lob` sẵn có. Xem lại ý nghĩa mã `WrongInput`.
- Cảm ứng (`MobileTouchPad`, `TouchShotGesture`): giai đoạn 1–2 giữ nguyên. Sau đó cân nhắc kéo để nhắm.

## 8. Cách thử nghiệm

1. **EditMode mới**, đặt trong `src/Testing/Unity/EditMode/LocalMatch`, sau đó chạy `Sync-UnityTests.ps1`:
   - `MouseShotInputTests`: chạm và giữ, đường cong nạp, trần lực, giữ quá lâu, hủy bằng nút kia, Backspace hoặc mất focus, thao tác bị bỏ khi đang vung, thả trên UI, thả khi không có bóng.
   - `ShotClassifierTests`: mỗi dòng của bảng 5.2 là một ca.
   - `ShotSolverTests`: lưới điểm xuất phát × đích × nhịp. Không có sai số thì bóng rơi cách đích ≤ 2 cm. Bóng luôn qua lưới với lề. Đỉnh ≤ 5,5 m. Dink cao ≤ 1,7 m.
   - `ShotScatterTests`: cùng hạt giống cho cùng kết quả. Bán kính tăng theo lực. Perfect nhỏ hơn Good.
   - `AimReticleTests`: kẹp vùng nhắm, lật khi đổi sân, ô giao bóng.
   - Online: đọc gói "shot" mới và cũ; NaN hoặc đích ngoài vùng bị từ chối hoặc kẹp.
2. **Chạy lại test cũ:** `SinglesMatchTests`, `PaddleContactTests`, `TutorialTests`, `TouchControlsTests`, `NetworkShotLockTests`. Bàn phím cổ điển phải không đổi hành vi.
3. **Bot tự đấu** (công cụ `BotMatchDiagnostics`, `autoPlayer`) chạy song song đích cũ và đích mới. So sánh độ dài rally, tỉ lệ ngoài sân, mắc lưới, lỗi bếp, phân bố kỹ thuật.
4. **Playtest trong scene thử.** 5–8 người, mỗi người 3 lượt 15 phút.
   - Danh sách bài: 10 cú giao hợp lệ, 10 dink vào bếp, 5 third-shot drop, 5 lob, 5 smash, 5 punch volley.
   - Đo tỉ lệ thành công từng kỹ thuật và thời gian tới khi thành thạo.
   - Đếm lỗi ngoài sân, mắc lưới, bếp và hai lần nảy so với bàn phím cổ điển.
   - Thu cảm nhận theo thang 1–5.
   - Nếu muốn, so sánh A và B (chỉ khác bộ phân loại).
   - Mục tiêu giả thuyết sau 15 phút: dink ≥ 70%, giao hợp lệ ≥ 85%, drop ≥ 50%.
5. **Online:** hai client Photon trên máy cục bộ, giả lập trễ 50/100/150 ms (theo dõi bằng `NetworkQualityDiagnostics`). Chạy `PhotonGameplaySmokeRunner`. Đo tỉ lệ kỹ thuật server khác gợi ý của client.
6. **Hiệu năng:** bộ giải chạy một lần mỗi cú. Cung xem trước tốn tương đương landing marker hiện tại (≤ 300 bước tích phân mỗi frame), không đáng kể.

## 9. Câu hỏi cần người dùng quyết định

1. Chọn phương án A, B hay C cho prototype. Đề xuất: B, có thể kèm A để so sánh.
2. Có giữ bàn phím J/K/L làm "Bàn phím cổ điển" song song không? Đề xuất: có. Điện thoại giữ nút cảm ứng.
3. Vòng đích theo sân (đề xuất) hay theo con trỏ màn hình?
4. Có chấp nhận bảo vệ tự động lỗi hai lần nảy ở cú 1–2 không? Hiện tại bấm L ở cú 1 vẫn có thể gây lỗi.
5. Có thêm `ShotKind.Lob` không? Việc này đổi enum online, replay và telemetry.
6. Trận xếp hạng online có cho người dùng chuột đấu với người dùng cảm ứng khi hai bên không cùng độ chính xác nhắm không?

## 10. Tài liệu sẽ sai nếu triển khai (chưa sửa)

- **Report 3 (SRS).** Mục "3. Business Rules", dòng BR-17 mô tả phím đánh J/K/L/U/I. Use case FR-11 "Control the Player and Hit Shots", bước 1 nói người chơi giữ phím J, K, L.
- **Report 5 (Test Documentation).** Ca kiểm thử tổ hợp phím J/K/L (J+K, J+L, K+L, ba phím, Backspace hoặc mất focus) của `ShotInput`.
- **Report 6 (User Guides).** Mục "3. User Documentation by Workflow", bảng phím Drop/Smash/Reset = J+K / J+L / K+L.
- **Tài liệu quy trình:**
  - `Doc/Proccess/PickleVerse_Controls_Combo_Research.md` (sẽ bị thay thế);
  - `PickleVerse_BotMatch_Guide.md`;
  - `PickleVerse_Training_Guide.md`;
  - `Doc/PickleVerse_Project_Documentation.md`;
  - `Mobile_Touch_Controls_Implementation.md` (nếu đổi cảm ứng).
- **Nội dung trong game:**
  - bảng trợ giúp;
  - các bài Tutorial;
  - dòng nhắc "Bạn giao • giữ rồi thả J";
  - tên hành động trong màn cài đặt.

## 11. Nguồn

- RealSport101, hướng dẫn đập bóng Just Volleyball: https://realsport101.com/article/just-volleyball-spiking-guide-how-to-hit-the-sweet-spot
- RealSport101, hướng dẫn giao bóng Just Volleyball: https://realsport101.com/article/how-to-serve-in-just-volleyball-controls-jump-serves-curves-floats
- Trang giới thiệu Just Volleyball (không có chi tiết điều khiển): https://games.gg/just-volleyball/
- PicklePop (điều khiển kéo thả chuột): https://playgama.com/game/picklepop
- Pickleball Pro (một nút, game tự chọn cú theo ngữ cảnh): https://jee561.itch.io/pickleball-pro
- Code PickleVerse tại `ceb2cf9`: các tệp được dẫn trong mục 2.

## 12. Prototype giai đoạn 1 (phương án B, 09/12/2026)

Mục này ghi lại prototype. Bản chính thức ở mục 13 thay phím F2 và khóa `PKV.MouseAim.Prototype` bằng lựa chọn trong Cài đặt.

### 12.1 Cách thử

1. Vào trận đấu với máy (BotMatch).
2. Bấm **F2** để bật hoặc tắt điều khiển chuột. Lựa chọn được lưu trong PlayerPrefs `PKV.MouseAim.Prototype`. Mặc định là tắt, nên game vẫn chạy y như cũ.
3. Khi đã bật:
   - di chuột để dời vòng đích trên sân đối phương;
   - giữ chuột trái để nạp cú mạnh, giữ chuột phải để nạp cú mềm, thả để vung;
   - bấm nút kia hoặc Backspace để hủy;
   - bấm chuột giữa để đưa đích về giữa sân;
   - bấm Esc để mở cài đặt và hiện lại con trỏ.
4. WASD, Shift và J/K/L vẫn dùng được song song.

### 12.2 Đã làm

| Phần | Tệp |
|---|---|
| Nhấn, giữ, thả, hủy (C# thuần) | `LocalMatch/MouseShotInput.cs` |
| Vòng đích theo tọa độ sân, kẹp vùng nhắm và ô giao | `LocalMatch/AimReticle.cs` |
| Suy kỹ thuật và lập kế hoạch chạm theo nảy hay không nảy, có đệm thả sớm 0,25 s | `LocalMatch/MouseShotPlanner.cs` |
| Bộ giải theo nhịp, trần đỉnh cung 5,5 m, lề lưới, sai số rơi | `LocalMatch/ShotTrajectory.cs` |
| `ShotIntent` thêm đích, lực, họ cú; thêm `ShotKind.Lob` (giữ nguyên số của các kỹ thuật cũ) | `LocalMatch/ShotInput.cs` |
| Nối vào trận: F2, khóa con trỏ, chờ vung, phóng bóng có đích, hiển thị | `LocalMatch/BotMatch.MouseAim.cs` (mới), `BotMatch.cs` |
| Dòng nhắc "Thả chuột sau …s" | `MatchHud.cs` |
| Online quy đổi Lốp bóng thành Groundstroke (phòng xa, prototype không chạy online) | `Multiplayer/BotMatchGameplayService.cs` |
| 27 phương thức test (93 ca) | `src/Testing/Unity/EditMode/LocalMatch/MouseAimTests.cs` |

Các mặc định đã chọn cho câu hỏi mở ở mục 9:
- giữ bàn phím cổ điển song song;
- vòng đích theo sân;
- tự chặn lỗi hai lần nảy ở cú 1–2;
- người đứng trong bếp được ưu tiên chờ bóng nảy, nếu bóng nảy vẫn còn trong tầm;
- có `ShotKind.Lob`;
- chưa làm online.

Không tạo UI mới, đúng quy định trong AGENTS.md:
- Vòng đích dùng đĩa `ShotAim` có sẵn trong scene. Đĩa đổi kích thước theo vùng sai số và đổi màu: cam là cú mạnh, xanh là cú mềm, đỏ là cảnh báo vô lê trong bếp.
- Thanh lực và tên cú dự kiến hiện bằng chữ trong khung cú đánh hiện có (`MatchHud.selection`).
- Thanh lực, vòng đích riêng và bảng trợ giúp mới nên được dựng bằng tay trong Editor khi chốt thiết kế.

Thay đổi thiết kế phát hiện khi thử: cú đập bóng chỉ được ưu tiên khi bóng đi qua sát điểm chạm trên đầu (≤ 0,30 m). Lý do là vùng bắt bóng của cú đập chỉ khoảng 0,16 m và không có vùng hỗ trợ phía trước. Nếu không đủ sát, game chọn cú đánh khác với được.

### 12.3 Đã kiểm tra

| Kiểm tra | Kết quả |
|---|---|
| EditMode toàn bộ (batch) | 874/875. Ca hỏng duy nhất là `ArtDirectionTests.StylizedLitShaderCompilesForTheBatcher` (thông báo lỗi biên dịch shader). Ca này hỏng cả khi chạy riêng. Không có shader hay asset nào bị đổi |
| `MouseAimTests` sau khi sửa ưu tiên đập bóng | 93/93 |
| Play Mode, BotMatch thật, bộ điều khiển thử đóng vai người chơi bằng chuột (khoảng 5 phút) | Mọi lần thả đều ra cú vung. Sai lệch điểm rơi so với đích: trung vị khoảng 0,23 m, trung bình 0,27–0,32 m, lớn nhất 1,14 m. Có các cú giao, đánh bạt, bỏ nhỏ, lốp bóng. Máy (mức Vừa) thua nhiều vì không đỡ được bóng đặt góc |
| Play Mode, tình huống dựng sẵn ở cả hai đầu sân | Vô lê, hãm bóng, đập bóng (2 lần), dink, tăng tốc (đánh bạt từ thế dink) đều nhận đúng loại và chạm bóng. Vô lê khi đứng trong bếp phạm lỗi `KitchenVolley` đúng luật |
| Mức chạm | 0 cú Hoàn hảo trên 36 + 27 lần chạm bằng chuột. Đường phím cũ (bot tự chơi thay người) cũng 0 trên 22, nên đây không phải lỗi do chuột. Hệ quả: vòng sai số thực tế gần như luôn là mức Tốt |

Chưa kiểm tra:
- **Cảm giác cầm chuột thật:** độ nhạy, khóa con trỏ trong exe, nhịp nạp lực. Bộ điều khiển thử gọi thẳng hàm thả chuột, không đi qua thiết bị chuột.
- Playtest với người.
- Build exe.
- Online, luyện tập, hướng dẫn.
- Cân bằng bot.

### 12.4 Việc tiếp theo đề xuất

1. Người chơi thử thật trong Editor hoặc exe để chỉnh các thông số:
   - độ nhạy (`AimReticle.sensitivityX`, `sensitivityDepth`);
   - thời gian nạp (`MouseShotInput.FullTime`);
   - dải nhịp (`ShotTrajectory.Pace`);
   - bán kính sai số (`ShotTrajectory.ScatterRadius`).
2. Chỉnh bot (độ với, chọn đích tự do) vì đích bằng chuột chính xác hơn nhiều.
3. Dựng UI chính thức trong Editor: thanh lực, vòng đích, bảng trợ giúp, mục chọn kiểu điều khiển trong Settings.
4. Sau đó mới tới giai đoạn 2 (online) như mục 7.2.

## 13. Đưa vào chính thức ở mọi chế độ (09/12/2026)

### 13.1 Cách dùng

1. Mở **Cài đặt → Điều khiển**. Trên trang bàn phím có hàng **Kiểu đánh bóng** với hai lựa chọn **Bàn phím** và **Chuột**.
2. Chọn một kiểu rồi bấm **Áp dụng**. Lựa chọn được lưu trong cài đặt (`SettingsData.controlScheme`, phiên bản cài đặt 5). Cài đặt cũ mở ra vẫn là Bàn phím.
3. **Khôi phục điều khiển** và **Khôi phục mặc định** đưa về Bàn phím.
4. Hai kiểu không chạy song song. Khi chọn Chuột, các phím đánh J/K/L/U/I không đánh nữa. WASD, Shift, Backspace (hủy cú), F1, Enter và Esc vẫn như cũ.
5. Trên điện thoại hàng này bị ẩn và game luôn dùng cảm ứng.

Điều khiển chuột giống prototype (mục 12.1): di chuột để ngắm, giữ chuột trái để đánh mạnh, giữ chuột phải để đánh mềm, thả để vung, nút kia hoặc Backspace để hủy, chuột giữa để đặt lại đích. Con trỏ bị khóa và ẩn khi đang chơi. Con trỏ hiện lại khi mở cài đặt, tạm dừng, mất focus hoặc khi ra khỏi phần chơi.

### 13.2 Theo từng chế độ

| Chế độ | Cách chuột hoạt động |
|---|---|
| Đấu máy | Như prototype: game lập kế hoạch cú theo bóng đang tới, suy ra kỹ thuật, có đệm thả sớm 0,25 s |
| Trực tuyến, gồm xếp hạng, ghép nhanh và phòng tự tạo | Máy khách lập kế hoạch để biết lúc gửi, rồi gửi nút, lực và điểm ngắm. Máy chủ giữ điểm ngắm trong vùng hợp lệ (`AimReticle.Contain`) và tự lập kế hoạch kỹ thuật, thời điểm chạm từ bóng và vị trí thật. Điểm rơi được rải theo mức chạm. Con trỏ hiện lại khi có hộp đầu hàng cần bấm |
| Luyện tập | Mỗi bài giữ kỹ thuật và đường bóng cấp sẵn. Cú thả phải dùng đúng nút của kỹ thuật: mềm cho dink, bỏ nhỏ, hãm bóng; mạnh cho các cú còn lại; giao bóng nhận cả hai. Bài có lực cần giữ tới ít nhất 60%. Bài chéo được tính bằng cách ngắm vào vòng đích chéo. Các kiểm tra sớm, muộn, vùng cấm vô lê và vòng đích giữ nguyên |
| Hướng dẫn | 9 bài đánh bóng có lời hướng dẫn riêng cho chuột. Bài chéo cần đặt đích sang nửa sân chéo. Cú đúng được giữ tới khi bóng tới, như với phím. Con trỏ chỉ bị khóa ở các bài đánh bóng |

Vòng đích luôn là đĩa `ShotAim`. Ở đấu máy và trực tuyến đĩa đã có sẵn. Ở Training và Tutorial, một instance của prefab `ShotAim` được đặt vào scene và nối vào trường `aimMarker`.

### 13.3 Thay đổi chính

| Phần | Tệp |
|---|---|
| Lựa chọn kiểu đánh, chặn phím đánh khi chọn chuột, trợ giúp theo kiểu | `Settings/GameSettings.cs` |
| Hàng **Kiểu đánh bóng** (nhãn và hai nút chép từ các nút chọn FPS có sẵn), nối `schemeChoices`, `schemeRow` | `Scenes/UI/Settings.unity`, `Settings/SettingsScreen.cs` |
| Bộ điều khiển chuột dùng chung: đọc chuột, khóa con trỏ, chờ bóng, chữ thanh lực, vòng đích; kiểm tra bài tập (`MouseDrill`) | `LocalMatch/MouseAimControl.cs` (mới) |
| Phóng bóng có đích dùng chung | `ShotTrajectory.LaunchAimed` |
| Đấu máy: bỏ F2 và khóa prototype, theo cài đặt | `LocalMatch/BotMatch.MouseAim.cs`, `BotMatch.cs` |
| Luyện tập | `LocalMatch/TrainingDirector.MouseAim.cs` (mới), `TrainingDirector.cs`, `TrainingHud.cs`, `Scenes/Training.unity` |
| Hướng dẫn | `LocalMatch/TutorialDirector.MouseAim.cs` (mới), `TutorialDirector.cs`, `TutorialHud.cs`, `TutorialCurriculum.cs`, `Scenes/Tutorial.unity` |
| Trực tuyến | `Multiplayer/NetworkPlayer.MouseAim.cs` (mới), `NetworkPlayer.cs`, `NetworkPlayer.Photon.cs`, `NetworkMatch.cs`, `NetworkMatch.Bots.cs`, `BotMatchGameplayService.cs`, `MultiplayerTypes.cs`, `MultiplayerCourtUI.cs`, `SurrenderPanel.cs` |
| Dữ liệu huấn luyện AI: cú bằng chuột có `engineAimed = false` vì người chơi tự chọn điểm rơi; lần thả chuột ghi `rawInputMask` theo bit phím tương ứng | `LocalMatch/ActorTelemetry.cs`, `NetworkMatch.cs` |
| Bảng trợ giúp trong trận | `LocalMatch/MatchHud.cs`, `Multiplayer/MultiplayerCourtUI.cs` |

Tin nhắn mạng `shot` của cú chuột có 13 giá trị: 8 giá trị như cú phím, thêm nút, lực, giữ quá lâu và điểm ngắm x, z. Cú phím vẫn gửi 8 giá trị như trước. Số phiên bản giao thức (`ProtocolVersion = 22`) chưa tăng, vì tăng thì phải đổi cùng lúc cấu hình `Dedicated.Protocol` của backend. Hệ quả: máy chủ thi đấu chạy bản cũ sẽ bỏ qua cú chuột của máy khách bản mới. Khi phát hành phải dựng lại máy chủ thi đấu cùng lúc với bản game.

### 13.4 Đã kiểm tra

| Kiểm tra | Kết quả |
|---|---|
| `dotnet build "My project.slnx"` (toàn bộ assembly Unity, kể cả test) | Biên dịch được, không lỗi |
| EditMode toàn bộ (Unity batch, `-runTests`) | **910/910 đạt**, gồm 118 ca `MouseAimTests`, 6 ca `MouseAimNetworkTests`, 3 ca `MouseAimSceneTests`. Ca shader `StylizedLitShaderCompilesForTheBatcher` từng hỏng ở lần chạy trước nay cũng đạt |
| PlayMode toàn bộ (Unity batch) | 1/1 đạt (`RegistrationTests`) |
| Thử tạm trong Play Mode, scene Tutorial thật, chế độ Chuột (bài thử không đưa vào repo) | 9/9 bài đánh bóng hoàn thành bằng lần thả chuột. Nút sai bị từ chối với lời nhắc "Bài này dùng CHUỘT …". Vòng đích hiện ra |
| Thử tạm, scene Training thật | 7 bài (giao bóng, đánh bạt, dink, vô lê, lực và hướng, bỏ nhỏ, đập bóng) đều chạm bóng một lần và đạt "Đúng kỹ thuật và vùng đích" khi ngắm vào vòng đích |
| Thử tạm, scene BotMatch thật | 8/8 cú của người chơi đi qua đường chuột: đánh bạt, hãm bóng, vô lê, lốp bóng |

Các ca test mới bảo vệ:
- lựa chọn kiểu đánh (mặc định, kiểm tra giá trị, cài đặt cũ, cảm ứng);
- `AimReticle.Contain`;
- kiểm tra nút và lực của bài tập, ngắm chéo trong hướng dẫn, lời hướng dẫn riêng cho chuột;
- `ShotTrajectory.LaunchAimed`;
- chuyển cú có đích qua mạng (giữ cả lốp bóng);
- phần nối trong scene Settings, Training, Tutorial.

### 13.5 Chưa kiểm tra

- **Trận trực tuyến thật** (Photon, máy chủ thi đấu, phòng tự tạo, đánh đôi). Chỉ có test chuyển đổi dữ liệu và biên dịch. Cần hai máy khách và một máy chủ chạy cùng bản mới.
- **Cảm giác cầm chuột thật** và khóa con trỏ trong exe. Các bài thử gọi thẳng hàm thả chuột, không đi qua thiết bị chuột.
- Hàng **Kiểu đánh bóng** mới được xem qua ảnh render bằng Unity batch: nằm gọn phía trên danh sách phím, không đè phần nào. Chưa xem lúc chạy thật, khi màu chọn của theme được áp lên nút. Editor có giao diện bị crash vì thiếu bộ nhớ ảo trên máy này (ổ C: gần đầy nên pagefile không nới được).
- Build exe, điện thoại, bot cân bằng lại với người dùng chuột.
- Kiểm thử backend, AI Service, web admin: không chạy vì thay đổi không chạm tới các phần đó, và máy không có Docker CLI hay môi trường Python test.

### 13.6 Tài liệu báo cáo sẽ sai (chưa sửa)

Ngoài các mục ở mục 10:
- **Report 3 (SRS):** BR-17 và FR-11 cần thêm kiểu điều khiển bằng chuột và lựa chọn trong Cài đặt.
- **Report 5 (Test Documentation):** chưa có ca kiểm thử cho điều khiển chuột, lựa chọn kiểu đánh và tin nhắn `shot` 13 giá trị.
- **Report 6 (User Guides), mục 3:** cần thêm bảng điều khiển chuột và cách đổi trong Cài đặt → Điều khiển.
- Nếu báo cáo thiết kế mô tả tin nhắn mạng `shot` gồm 8 giá trị, cần thêm biến thể 13 giá trị.

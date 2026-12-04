# Thu thập và duyệt nhãn AI cho PickleVerse

## Chuẩn bị môi trường

Chạy API và AI local từ cùng phiên bản mã với schema `src/Database.sql`. Xác minh API sẵn sàng và Editor trỏ `http://127.0.0.1:8080`. Dùng `docker-compose.functional-local.yml` để bật tiếp nhận telemetry và phân tích theo luật. Khi thu thập, giữ phân loại ML và hiệu chỉnh Dink ở trạng thái tắt.

Nhóm đánh giá quản lý nhãn chuyên gia dưới dạng dataset JSON bên ngoài game. Để chạy thử bằng dữ liệu mô phỏng, dùng `src/AiService/simulate_training.py` theo hướng dẫn trong [AI Service README](../src/AiService/README.md).

## Thu thử một phiên

1. Trong Unity Editor, đăng nhập bằng tài khoản Player. Chọn **Đã thành thạo** để vào menu, rồi mở **Luyện tập → Giao bóng đúng ô**.
2. Hoàn thành cả tám lượt và chờ màn hình kết quả đồng bộ. Đây là phiên thử để đối chiếu dữ liệu trước khi thu theo nhóm.
3. Cung cấp dữ liệu cú đánh của phiên thử cho người đánh giá để đối chiếu thời điểm, vị trí trước hỗ trợ và kết quả với quan sát thực tế. Ghi nhãn có đủ căn cứ vào dataset của nhóm.

## Thu phiên người thật

1. Bố trí người chơi và người đánh giá chuyên môn. Mỗi người chơi dùng một tài khoản thử riêng và được thông báo về việc dùng dữ liệu cú đánh cho đánh giá AI. Ghi mã người tham gia trong danh sách điều phối riêng.
2. Cho người chơi hoàn thành các lượt **Luyện tập** đầu tiên trong Unity Editor và chờ đồng bộ. Thu ít nhất 20 cú có dữ liệu quan sát được trong tối đa ba phiên Training đầu tiên. Có mặt ở phiên hoặc lưu đoạn ghi hình khi cần đối chiếu một tình huống cụ thể. Ghi phiên bản game, bài, danh mục và điều kiện hỗ trợ để tái lập ngữ cảnh.
3. Đối chiếu số thứ tự cú đánh, thời điểm bấm/thả, vị trí, đường bóng và cờ hỗ trợ với quan sát thực tế. Thử toàn bộ quy trình với một phiên trước khi tổ chức thu theo nhóm.
4. Phân bổ người chơi vào các nhóm **Huấn luyện**, **Hiệu chỉnh** hoặc **Holdout**. Dùng cùng nhóm cho mọi phiên của một người. Holdout cần ít nhất 10 người đủ dữ liệu ở mỗi mức trình độ, tổng cộng ít nhất 30 người, ngoài những người thuộc nhóm huấn luyện và hiệu chỉnh. Hai nhóm còn lại cũng cần có đủ ba mức.

## Gán nhãn và lưu dataset

- Chuyên gia xác định **Mới chơi**, **Trung cấp** hoặc **Nâng cao** từ kỹ năng đã quan sát. Ghi rõ căn cứ trong bản đánh giá. Nếu bằng chứng thiếu, để trống trình độ và ghi nhận các nhãn kỹ thuật có căn cứ. Lựa chọn lúc onboarding là dữ liệu tự khai.
- Với mỗi cú được đánh giá, chọn mã lỗi, **Có lỗi** hoặc **Không có lỗi**, rồi ghi căn cứ. Bỏ qua cơ hội không quan sát được. Với `DinkTooHigh`, dùng cú Dink có số đo qua lưới và căn cứ từ quỹ đạo thực tế hoặc cú mẫu. Chú ý cờ tự ngắm khi đánh giá thao tác người chơi.
- Ghi tên, mã người đánh giá, thời điểm, phiên bản nhãn và xác nhận phiên do người thật thực hiện trong dataset. Chuyên gia nên chốt nhãn trước khi xem dự đoán hoặc điểm của thuật toán.
- Lưu dataset trình độ và dataset lỗi kỹ thuật bên ngoài Git cùng SHA-256 của mỗi file. Dùng mã người tham gia thay cho mã tài khoản. Thu dữ liệu trước khi telemetry hết thời hạn 30 ngày.

## Chạy đánh giá khi có dataset thật

Chạy từ `src/AiService` trong môi trường Python của dự án. Thay đường dẫn và giá trị phiên bản bằng dữ liệu ghi nhận. Ví dụ dưới đây chạy riêng đợt đánh giá `DinkTooHigh` với các cú Training có hỗ trợ tiếp xúc và tự ngắm.

```powershell
python train.py labels-tier.json models/tier-v1.joblib --version tier-v1 --mode training --assisted true
python calibrate_coaching.py labels-coaching.json models/coaching-candidate.json --version coaching-v1 --game-version 0.1.0 --assisted true --engine-aimed true --codes DinkTooHigh
```

- Model trình độ cần ít nhất 10 người holdout ở mỗi mức, macro-F1 ≥ 0,70 và cao hơn majority baseline ≥ 0,05. Khi dự đoán, chỉ trả mức trình độ nếu có ít nhất 20 cơ hội hợp lệ và độ tin cậy ≥ 0,65. Model dùng cho gợi ý luyện tập và bot.
- Coaching cần cả ca có lỗi và ca không lỗi cho mỗi mã lỗi được nghiệm thu. Dùng nhóm hiệu chỉnh để chọn ngưỡng và dùng nhóm holdout để đo precision ≥ 80% và recall ≥ 70%. Báo cáo riêng cho `DinkTooHigh` chỉ nghiệm thu mã lỗi đó. Cần thu và kiểm tra các mã lỗi còn lại trong ngữ cảnh có thể quan sát chúng.
- Chuyên gia xem ngưỡng, chỉ số và lời khuyên trong báo cáo. Khi duyệt, lưu file JSON với `expert`, `reviewerId`, `approvedCodes` và `reportSha256` đúng với báo cáo đã xem. Chạy lại đúng lệnh hiệu chỉnh, thêm `--review-file <đường-dẫn-file-duyệt>`. Giữ SHA-256 của artifact và báo cáo bên cạnh artifact đã duyệt.

Dữ liệu fixture chỉ dùng để kiểm tra phần mềm. Việc bật AI và triển khai Linux cuối cần dữ liệu người thật, đánh giá của chuyên gia và các kiểm tra chức năng local theo kế hoạch.

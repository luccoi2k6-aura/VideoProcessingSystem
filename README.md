# VideoProcessingSystem
Mã Đề: 14
Họ Và Tên: Nguyễn Văn Lực
Mã Sinh Viên: Dtc245200013

## 1. Giới thiệu

VideoProcessingSystem là hệ thống xử lý video bất đồng bộ được xây dựng phục vụ bài tập lớn học phần Phát triển ứng dụng phân tán.

Hệ thống cho phép người dùng tải video lên, tạo các công việc xử lý video, theo dõi tiến trình và nhận kết quả thông qua giao diện Web.

Các công việc được phân phối thông qua RabbitMQ và thực hiện bởi Media Worker độc lập.

## 2. Mục tiêu

- Xây dựng hệ thống ứng dụng phân tán.
- Tách biệt quá trình tiếp nhận yêu cầu và xử lý video.
- Áp dụng cơ chế xử lý bất đồng bộ với Message Queue.
- Theo dõi trạng thái và tiến trình xử lý công việc.
- Đảm bảo khả năng phục hồi khi xảy ra sự cố.
- Triển khai hệ thống bằng Docker Compose.

## 3. Chức năng dự kiến

- Upload và quản lý video.
- Tạo công việc xử lý video.
- Tạo ảnh đại diện video (Thumbnail).
- Trích xuất thông tin video (Metadata).
- Chuyển đổi chất lượng video (Transcode).
- Xử lý công việc bất đồng bộ thông qua RabbitMQ.
- Theo dõi trạng thái và tiến trình xử lý.
- Xem và tải xuống kết quả xử lý.
- Phục hồi công việc khi xảy ra sự cố.

## 4. Công nghệ sử dụng

| Thành phần         | Công nghệ                          |
| ------------------ | ---------------------------------- |
| Ngôn ngữ lập trình | C#                                 |
| Framework          | .NET 10                            |
| Backend            | ASP.NET Core Minimal API           |
| Background Service | .NET Worker Service                |
| Frontend           | HTML, CSS, JavaScript, Bootstrap 5 |
| Database           | PostgreSQL                         |
| ORM                | Entity Framework Core              |
| Database Provider  | Npgsql                             |
| Message Broker     | RabbitMQ                           |
| Video Processing   | FFmpeg, FFprobe                    |
| File Storage       | Docker Shared Volume               |
| Deployment         | Docker, Docker Compose             |
| Version Control    | Git, GitHub                        |
| IDE                | Visual Studio Code                 |

## 5. Kiến trúc hệ thống dự kiến

```mermaid
flowchart LR
    User[User] --> Web[Media Web]
    Web -->|REST API| API[Media API]
    API -->|Publish Job| MQ[RabbitMQ]
    MQ -->|Consume Job| Worker[Media Worker]
    API <--> DB[(PostgreSQL)]
    Worker <--> DB
    API <--> Storage[(File Storage)]
    Worker <--> Storage
```

### Các thành phần chính

- **Media Web:** Cung cấp giao diện tương tác với người dùng.
- **Media API:** Tiếp nhận yêu cầu, quản lý video và công việc.
- **RabbitMQ:** Phân phối công việc xử lý bất đồng bộ.
- **Media Worker:** Thực hiện các tác vụ xử lý video.
- **PostgreSQL:** Lưu trữ thông tin video, công việc và kết quả.
- **File Storage:** Lưu video gốc và các tệp kết quả xử lý.

## 6. Cấu trúc dự án

```text
VideoProcessingSystem/
├── src/
│   ├── Media.Api/
│   ├── Media.Worker/
│   ├── Media.Web/
│   ├── Media.Shared/
│   ├── Media.Data/
│   └── Media.Messaging/
├── tests/
├── docs/
├── VideoProcessingSystem.slnx
├── .gitignore
└── README.md
```

### Nhiệm vụ của các Project

| Project         | Nhiệm vụ                                  |
| --------------- | ----------------------------------------- |
| Media.Api       | Cung cấp REST API                         |
| Media.Worker    | Xử lý video trong nền                     |
| Media.Web       | Cung cấp giao diện Web                    |
| Media.Shared    | Chứa Entities, Enums, DTOs và Messages    |
| Media.Data      | Quản lý kết nối và truy cập cơ sở dữ liệu |
| Media.Messaging | Quản lý giao tiếp với RabbitMQ            |

## 7. Các loại công việc xử lý video

| Task Type | Mô tả                                   |
| --------- | --------------------------------------- |
| Thumbnail | Tạo ảnh đại diện từ video               |
| Metadata  | Trích xuất thông tin kỹ thuật của video |
| Transcode | Chuyển đổi chất lượng video             |

## 8. Trạng thái công việc

| Trạng thái | Mô tả                               |
| ---------- | ----------------------------------- |
| Pending    | Công việc đang chờ gửi vào hàng đợi |
| Queued     | Công việc đã được gửi vào hàng đợi  |
| Processing | Worker đang xử lý công việc         |
| Completed  | Công việc đã hoàn thành             |
| Failed     | Công việc xử lý thất bại            |

## 9. REST API dự kiến

| Method | Endpoint          | Chức năng                    |
| ------ | ----------------- | ---------------------------- |
| POST   | /videos           | Upload video                 |
| POST   | /videos/{id}/jobs | Tạo công việc xử lý video    |
| GET    | /videos           | Lấy danh sách video          |
| GET    | /videos/{id}      | Lấy thông tin chi tiết video |
| GET    | /jobs/{id}        | Lấy trạng thái công việc     |
| GET    | /jobs/{id}/result | Lấy kết quả xử lý            |

## 10. Yêu cầu môi trường

- .NET 10 SDK
- Git
- Docker Desktop
- Visual Studio Code

## 11. Build dự án

```powershell
dotnet restore
dotnet build
```

## 12. Chạy thử các ứng dụng

Các câu lệnh dưới đây áp dụng cho phiên bản khởi tạo dự án hiện tại.

### Media API

```powershell
dotnet run --project src/Media.Api --no-launch-profile -- --urls http://localhost:5000
```

### Media Worker

```powershell
dotnet run --project src/Media.Worker
```

### Media Web

```powershell
dotnet run --project src/Media.Web --no-launch-profile -- --urls http://localhost:8081
```

## 13. Địa chỉ dịch vụ dự kiến

| Dịch vụ             | Địa chỉ                |
| ------------------- | ---------------------- |
| Media API           | http://localhost:5000  |
| Media Web           | http://localhost:8081  |
| RabbitMQ Management | http://localhost:15672 |

## 14. Tiến độ phát triển

- [x] Phân tích đề tài
- [x] Chuẩn bị môi trường lập trình
- [x] Thiết kế hệ thống
- [x] Khởi tạo Solution và các Project
- [ ] Xây dựng Media API
- [ ] Tích hợp RabbitMQ
- [ ] Xây dựng Media Worker
- [ ] Xây dựng giao diện Web
- [ ] Triển khai Docker Compose
- [ ] Kiểm thử hệ thống
- [ ] Hoàn thiện báo cáo và bảo vệ

## 15. Trạng thái dự án

Dự án đang trong quá trình phát triển.

Hiện tại đã hoàn thành việc phân tích, thiết kế hệ thống, khởi tạo Solution, thiết lập Project Reference và kiểm tra khả năng khởi chạy độc lập của các ứng dụng.

Các chức năng nghiệp vụ, cơ sở dữ liệu, RabbitMQ và Docker Compose sẽ được bổ sung trong những giai đoạn tiếp theo.

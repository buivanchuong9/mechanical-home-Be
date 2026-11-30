
.NET 8 ASP.NET Core Minimal API + EF Core PostgreSQL.

## Chạy local
Tạo `.env` từ mẫu, thay các giá trị mẫu bằng secret ngẫu nhiên riêng, rồi khởi động API và PostgreSQL:

```bash
cp .env.example .env
# Chỉnh DB_PASSWORD, JWT_KEY (ít nhất 32 ký tự) và ADMIN_PASSWORD (ít nhất 12 ký tự)
docker compose up --build -d
curl http://localhost:5080/health
```

Frontend mặc định gọi API tại `http://localhost:5080`. Cơ sở dữ liệu mới không có sẵn sản phẩm; để catalog hiển thị dữ liệu, đăng nhập trang quản trị bằng `ADMIN_PASSWORD` trong `.env`, thêm sản phẩm và bật `published`. FE cấu hình cùng URL.

## Kiến trúc hiện có
`Modules/Records`: CRUD JSONB dùng chung cho 21 module; `Modules/Calculation`: tính giá diện tích, cắt First Fit Decreasing; `Infrastructure`: EF Core; `Program.cs`: composition root và routes. Đây là modular scaffold, chưa phải Clean Architecture nhiều project đầy đủ. JSONB là lựa chọn để làm khung dễ mở rộng, cần chuyển sang entity có FK, transaction và migration riêng trước production.

## API
- POST /api/auth/login {password}; Bearer token 2h, một admin duy nhất.
- GET/POST /api/admin/{module}; PUT/DELETE /api/admin/{module}/{id}.
- GET /api/public/products và projects-public: chỉ published=true, whitelist trường công khai.
- POST /api/public/inquiries {name,phone,description}.
- POST /api/media multipart file (JPG PNG WebP), lưu local, ảnh là public; không upload ảnh khảo sát riêng tư.
- POST /api/tools/price {width,height,quantity,rate,extras}, mm và VND/m².
- POST /api/tools/cut {stock,kerf,cuts}, mm; heuristic không bảo đảm tối ưu toàn cục.
- GET /api/tools/payroll?worker=...&from=2026-11-01&to=2026-11-30: tổng công và lương gốc từ bản ghi theo buổi. attendance: worker, date yyyy-MM-dd, session morning/afternoon, project, dailyRate. Unique index chống trùng worker/date/session (worker cần thống nhất ID). dailyRate nhập tay lưu tại bản ghi, chưa lấy tự động từ danh sách thợ; chưa khóa sổ.

## Triển khai sau
AWS EC2: cài Docker, đặt secrets, chạy compose; Nginx reverse proxy HTTPS tới 127.0.0.1:5080; chỉ public 443/80, hạn chế SSH, không mở PostgreSQL. Cloudflare DNS trỏ API, Pages cấu hình CORS và VITE_API_URL. Backup DB và volume ảnh định kỳ. R2 là hướng mở rộng, chưa tích hợp.

## Không đưa vào production ngay
Chưa chạy build/test .NET trong môi trường tạo file (không có SDK). Chưa có migration, audit trail, RBAC đa tài khoản, refresh token, quan hệ dữ liệu, validation đầy đủ, quản lý upload riêng tư, backup tự động, PDF, giao dịch kho/công nợ/chốt lương, BOM theo công thức xác nhận, mô hình 3D, quy tắc an toàn motor/lan can. Không dùng phác thảo để gia công. Cần kiểm chứng cùng người làm nghề.
# mechanical-home-Be

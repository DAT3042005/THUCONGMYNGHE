# Mộc Việt — ASP.NET Core MVC

Website bán hàng thủ công mỹ nghệ bằng C# / ASP.NET Core MVC, Razor, ASP.NET Core Identity, EF Core và SQL Server. Database `ThuCongMyNghe` cùng bảng và dữ liệu mẫu được tạo tự động ở lần chạy đầu.

## Chạy

1. Cài .NET 8 SDK và SQL Server Express.
2. Trong `appsettings.json`, sửa `ConnectionStrings:DefaultConnection` cho đúng tên SQL Server của máy. Mặc định là `.\SQLEXPRESS` dùng Windows Authentication.
3. Mở terminal ở thư mục chứa `ThuCongMyNghe.csproj` và chạy `dotnet run`.
4. Mở địa chỉ localhost được in trong terminal. Giữ terminal mở trong lúc dùng website.

Khi website đang chạy, Windows khóa file ứng dụng nên không thể build đè lên nó. Nhấn `Ctrl+C` trong terminal đang chạy website trước khi chạy `dotnet build` hoặc build lại. Khi đang phát triển và muốn tự build/reload, có thể dùng `dotnet watch run`.

Đặt thông tin quản trị ban đầu trong `InitialAdmin` ở `appsettings.json` (tệp này không được đưa lên GitHub). Nhân viên và khách hàng được tạo trong trang quản trị; khách có thể tự đăng ký.

## Chức năng

- Khách: tìm/lọc sản phẩm theo nhóm, chất liệu, mục đích và giá; giỏ hàng; đăng ký/đăng nhập; đặt COD hoặc chuyển khoản sandbox; xem và theo dõi đơn; cập nhật hồ sơ.
- Nhân viên: tìm đơn, cập nhật trạng thái xử lý/giao hàng, mã vận đơn và xác nhận chuyển khoản.
- Quản trị: CRUD sản phẩm, nhóm, chất liệu, mục đích, nhà cung cấp; tải nhiều ảnh; phân vai; xem thống kê tháng/quý/năm và in hoặc lưu PDF.
- Đặt hàng kiểm tra tồn kho và lưu chi tiết giá tại thời điểm mua trong transaction. Hủy đơn chưa thanh toán hoàn lại tồn kho.

Ảnh nằm trong `wwwroot/images`; ảnh tải lên nằm trong `wwwroot/images/products`. ASP.NET Core Identity lưu mật khẩu dạng băm, form POST có anti-forgery token. `database/schema.sql` là bản tham khảo mô hình ERD; ứng dụng dùng EF Core tạo schema chạy thực tế theo `Data/ApplicationDbContext.cs`, không cần import file SQL trước.

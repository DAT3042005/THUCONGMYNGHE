# Mộc Việt — ASP.NET Core MVC

Website bán hàng thủ công mỹ nghệ bằng C# / ASP.NET Core MVC, Razor, ASP.NET Core Identity, EF Core và SQL Server. Database `ThuCongMyNghe` cùng bảng và dữ liệu mẫu được tạo tự động ở lần chạy đầu.

## Chạy

1. Cài .NET 8 SDK và SQL Server Express.
2. Trong `appsettings.json`, sửa `ConnectionStrings:DefaultConnection` cho đúng tên SQL Server của máy. Mặc định là `.\SQLEXPRESS` dùng Windows Authentication.
3. Mở terminal ở thư mục chứa `ThuCongMyNghe.csproj` và chạy `dotnet run`.
4. Mở địa chỉ localhost được in trong terminal. Giữ terminal mở trong lúc dùng website.

Khi website đang chạy, Windows khóa file ứng dụng nên không thể build đè lên nó. Nhấn `Ctrl+C` trong terminal đang chạy website trước khi chạy `dotnet build` hoặc build lại. Khi đang phát triển và muốn tự build/reload, có thể dùng `dotnet watch run`.

Đặt thông tin quản trị ban đầu trong `InitialAdmin` ở `appsettings.json` (tệp này không được đưa lên GitHub). Nhân viên và khách hàng được tạo trong trang quản trị; khách có thể tự đăng ký.

### Tài khoản quản trị mặc định

| Email | Mật khẩu |
|---|---|
| `admin@mocviet.local` | `MocViet@2026` |

Đăng nhập tại `/Account/Login`, sau đó bấm **Quản trị** trên thanh menu. Tài khoản này được tạo ở lần chạy đầu tiên từ `InitialAdmin` trong `appsettings.json`. Khi tạo `appsettings.json` từ `appsettings.example.json`, điền đúng hai giá trị trên. Nếu đã đổi mật khẩu trong trang "Đổi mật khẩu" thì dùng mật khẩu mới; sửa `appsettings.json` sau đó không đổi lại mật khẩu. Đăng nhập sai 5 lần sẽ bị khóa 15 phút.

> Đây là tài khoản dùng cho chấm đồ án / chạy thử trên máy. Nếu đưa website lên mạng, hãy đổi mật khẩu ngay sau lần đăng nhập đầu tiên.

## Chức năng

- Khách: tìm/lọc sản phẩm theo nhóm, chất liệu, mục đích, giá và còn hàng; sắp xếp (mới nhất, giá, tên, đánh giá); phân trang; xem sản phẩm liên quan; giỏ hàng (thêm, sửa số lượng, xóa từng món, xóa toàn bộ); đăng ký/đăng nhập; đặt hàng thanh toán khi nhận hàng (COD); miễn phí giao hàng cho đơn từ 1.000.000₫ (dưới mức này phí 30.000₫); xem, lọc và theo dõi đơn; tự hủy đơn đang chờ xác nhận và chưa thanh toán; mua lại đơn cũ; đánh giá sản phẩm (1–5 sao) sau khi đơn được giao; cập nhật hồ sơ, đổi mật khẩu.
- Nhân viên: tìm đơn, cập nhật trạng thái xử lý/giao hàng, mã vận đơn, phí giao, xác nhận chuyển khoản cho các đơn cũ (đặt trước khi bỏ phương thức này), xem ghi chú của khách, in phiếu đơn.
- Quản trị: CRUD sản phẩm, nhóm, chất liệu, mục đích, nhà cung cấp; ẩn/hiện sản phẩm; lọc sản phẩm theo nhóm, trạng thái, sắp hết hàng; tải nhiều ảnh, chọn ảnh chính, xóa ảnh; tạo tài khoản nhân viên/khách, phân vai, khóa/mở khóa tài khoản; kiểm duyệt đánh giá; thống kê tháng/quý/năm kèm sản phẩm bán chạy, in hoặc lưu PDF.
- Đặt hàng kiểm tra tồn kho và lưu chi tiết giá tại thời điểm mua trong transaction. Hủy đơn (khách hoặc nhân viên) hoàn lại tồn kho.
- Dữ liệu mẫu gồm 25 sản phẩm thuộc 6 nhóm. Database đã có từ phiên bản trước được tự bổ sung bảng đánh giá và các sản phẩm mới ở lần chạy kế tiếp; dữ liệu cũ được giữ nguyên.

## Kiểm thử

Dự án `tests/ThuCongMyNghe.Tests` chạy ứng dụng thật trên một database SQL Server tạm (tự tạo và tự xóa), không đụng tới database đang dùng:

```
dotnet test tests/ThuCongMyNghe.Tests
```

Mặc định dùng `.\SQLEXPRESS`; đổi bằng biến môi trường `TEST_SQL_SERVER`. Nếu website đang chạy, Windows khóa file trong `bin`; khi đó dừng website hoặc thêm `-p:OutDir=<thư mục khác>/`.

Ảnh nằm trong `wwwroot/images` (ảnh minh họa SVG của sản phẩm mẫu nằm trong `wwwroot/images/catalog`); ảnh tải lên nằm trong `wwwroot/images/products`. ASP.NET Core Identity lưu mật khẩu dạng băm, form POST có anti-forgery token. `database/schema.sql` là bản tham khảo mô hình ERD; ứng dụng dùng EF Core tạo schema chạy thực tế theo `Data/ApplicationDbContext.cs`, không cần import file SQL trước.

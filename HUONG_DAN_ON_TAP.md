# HƯỚNG DẪN ÔN TẬP — WEBSITE MỘC VIỆT (ASP.NET Core MVC)

> **Cách đọc file này trong VS Code:** bấm `Ctrl + Shift + V` để xem dạng đẹp. Các chữ màu xanh dẫn tới file code, bấm vào là mở đúng file, đúng dòng.
>
> **Nếu chỉ còn ít thời gian, đọc theo thứ tự:** Phần 1 → Phần 2 → Phần 9 (luồng đặt hàng) → Phần 12 (câu hỏi cô hay hỏi). Các phần còn lại đọc khi cần tra cứu.

---

## MỤC LỤC

1. [Website này là gì, làm bằng gì](#1-website-này-là-gì-làm-bằng-gì)
2. [Mô hình MVC — hiểu cái này là hiểu 70% bài](#2-mô-hình-mvc--hiểu-cái-này-là-hiểu-70-bài)
3. [Các thư mục và file](#3-các-thư-mục-và-file)
4. [Program.cs — nơi chương trình bắt đầu](#4-programcs--nơi-chương-trình-bắt-đầu)
5. [Models — các lớp dữ liệu](#5-models--các-lớp-dữ-liệu)
6. [Database — EF Core, DbContext, tên bảng tiếng Việt](#6-database--ef-core-dbcontext-tên-bảng-tiếng-việt)
7. [Controllers — từng chức năng làm gì](#7-controllers--từng-chức-năng-làm-gì)
8. [Views — giao diện Razor](#8-views--giao-diện-razor)
9. [Luồng nghiệp vụ quan trọng (đặt hàng, trạng thái đơn, đánh giá)](#9-luồng-nghiệp-vụ-quan-trọng)
10. [Bảo mật](#10-bảo-mật)
11. [Kiểm thử (tests)](#11-kiểm-thử-tests)
12. [CÂU HỎI CÔ CÓ THỂ HỎI + CÂU TRẢ LỜI MẪU](#12-câu-hỏi-cô-có-thể-hỏi--câu-trả-lời-mẫu)
13. [Từ điển thuật ngữ](#13-từ-điển-thuật-ngữ)
14. [Cách chạy và demo](#14-cách-chạy-và-demo)

---

## 1. Website này là gì, làm bằng gì

**Mộc Việt** là website bán đồ thủ công mỹ nghệ (gốm sứ, mây tre đan, đồ gỗ, sơn mài, thêu tay, nón lá & cói).

Có **3 loại người dùng (vai trò)**:

| Vai trò | Tên trong code | Làm được gì |
|---|---|---|
| Khách hàng | `Customer` | Xem, tìm, lọc sản phẩm; giỏ hàng; đặt hàng; xem/hủy đơn; đánh giá sản phẩm; sửa hồ sơ |
| Nhân viên | `Employee` | Xem và xử lý đơn hàng (đổi trạng thái, mã vận đơn, phí giao) |
| Quản trị | `Admin` | Mọi thứ của nhân viên + quản lý sản phẩm, danh mục, chất liệu, nhà cung cấp, tài khoản, đánh giá, thống kê doanh thu |

**Công nghệ sử dụng:**

| Công nghệ | Dùng để làm gì | Nói ngắn gọn khi bị hỏi |
|---|---|---|
| **C#** | Ngôn ngữ lập trình | Ngôn ngữ của Microsoft, chạy trên .NET |
| **.NET 8** | Nền tảng chạy chương trình | |
| **ASP.NET Core MVC** | Framework làm web theo mô hình MVC | "Bộ khung" giúp viết web: nhận request, gọi controller, trả HTML |
| **Razor** (file `.cshtml`) | Viết giao diện: HTML trộn với C# | Dùng `@` để chèn dữ liệu C# vào HTML |
| **SQL Server** | Hệ quản trị cơ sở dữ liệu | Lưu sản phẩm, đơn hàng, tài khoản… |
| **Entity Framework Core (EF Core)** | ORM: làm việc với database bằng code C# thay vì viết SQL tay | Viết `db.Products.Where(...)`, EF tự dịch ra câu SQL `SELECT ... WHERE ...` |
| **ASP.NET Core Identity** | Thư viện quản lý tài khoản: đăng ký, đăng nhập, băm mật khẩu, vai trò, khóa tài khoản | Không tự viết phần mật khẩu mà dùng thư viện chuẩn, an toàn |
| **HTML / CSS / JavaScript** | Giao diện trên trình duyệt | |
| **xUnit** | Viết test tự động | 65 test kiểm tra các chức năng |

---

## 2. Mô hình MVC — hiểu cái này là hiểu 70% bài

MVC = **M**odel – **V**iew – **C**ontroller. Chia code thành 3 phần, mỗi phần một việc:

| Phần | Là gì | Ví dụ trong bài | Ví von nhà hàng |
|---|---|---|---|
| **Model** | Lớp mô tả dữ liệu | `Product` (sản phẩm), `CustomerOrder` (đơn hàng) | Nguyên liệu, món ăn |
| **View** | Giao diện hiển thị cho người dùng | `Views/CuaHang/Index.cshtml` (trang chủ) | Cái đĩa trình bày món ăn |
| **Controller** | Nhận yêu cầu, xử lý, lấy dữ liệu, chọn View để trả về | `CuaHangController` | Người phục vụ + đầu bếp |

### Một yêu cầu (request) đi như thế nào?

Ví dụ: khách gõ địa chỉ `https://localhost:5001/Shop/Product/5` (xem sản phẩm số 5).

```
1. Trình duyệt gửi yêu cầu  GET /CuaHang/SanPham/5
          │
2. ASP.NET đọc URL theo mẫu "{controller}/{action}/{id}"
   → controller = Shop, action = Product, id = 5
          │
3. Gọi hàm  CuaHangController.SanPham(int id = 5)
          │
4. Controller hỏi database qua EF Core:
   db.Products.Where(p => p.Id == 5)...      ──►  SQL Server
          │                                        (SELECT ... FROM SAN_PHAM WHERE MaSP = 5)
5. Nhận được đối tượng Product (C#)        ◄──
          │
6. return View(model)  → gửi dữ liệu sang file Views/CuaHang/SanPham.cshtml
          │
7. Razor chạy, thay @p.Name, @p.Price... thành chữ thật → ra HTML hoàn chỉnh
          │
8. Server gửi HTML về trình duyệt → khách thấy trang sản phẩm
```

**Quy tắc đặt tên URL** (cấu hình ở [Program.cs:70](Program.cs#L70)):

```
{controller=Shop}/{action=Index}/{id?}
```

- `/` → `Shop/Index` (vì mặc định controller là Shop, action là Index) → trang chủ
- `/GioHang` → `GioHangController.Index` → giỏ hàng
- `/QuanTri/DanhSachSanPham` → `QuanTriController.DanhSachSanPham` → danh sách sản phẩm quản trị
- `/CuaHang/SanPham/5` → `CuaHangController.SanPham(5)`

### GET và POST

| | GET | POST |
|---|---|---|
| Dùng khi | **Xem** dữ liệu | **Gửi/thay đổi** dữ liệu (thêm, sửa, xóa, đăng nhập, đặt hàng) |
| Dữ liệu nằm ở | Trên URL: `/?q=bình&sort=price_asc` | Trong thân request (không thấy trên URL) |
| Trong code | Hàm bình thường | Có `[HttpPost]` phía trên |
| Ví dụ | Trang chủ, lọc sản phẩm, xem đơn | Thêm vào giỏ, đặt hàng, lưu sản phẩm |

Sau một POST thành công, controller luôn **chuyển hướng (redirect)** sang một trang GET. Kỹ thuật này gọi là **Post/Redirect/Get (PRG)**: nhờ nó, khi người dùng bấm F5 thì trình duyệt không gửi lại form (không bị đặt hàng 2 lần).

---

## 3. Các thư mục và file

```
THUCONGMYNGHE/
├── Program.cs                  ← Điểm bắt đầu: cấu hình và khởi động web
├── appsettings.json            ← Cấu hình: chuỗi kết nối SQL Server, tài khoản admin ban đầu
├── ThuCongMyNghe.csproj        ← File dự án: .NET 8, các thư viện dùng (EF Core, Identity)
│
├── Models/
│   └── ThucThe.cs              ← TẤT CẢ các lớp dữ liệu (Product, Order...) và lớp form nhập liệu
│
├── DuLieu/                     ← Mọi thứ liên quan database
│   ├── ApplicationDbContext.cs ← "Cầu nối" giữa C# và SQL Server
│   ├── LuocDoTiengViet.cs      ← Đổi tên bảng/cột sang tiếng Việt theo ERD
│   ├── KhoiTaoDuLieu.cs        ← Tạo database + dữ liệu mẫu lần đầu chạy
│   ├── NangCapErd.cs           ← Nâng cấp database cũ cho khớp ERD mới
│   ├── DuLieuDiaChi.cs         ← Dữ liệu mẫu tỉnh/thành, phường/xã
│   ├── HoSoNguoiDung.cs        ← Hồ sơ khách hàng / nhân viên
│   ├── XuLyDonHang.cs          ← Quy tắc hủy đơn và chuyển trạng thái đơn
│   └── ThongBaoLoiTiengViet.cs ← Dịch thông báo lỗi tài khoản sang tiếng Việt
│
├── Controllers/                ← Xử lý yêu cầu
│   ├── CuaHangController.cs    ← Trang chủ, chi tiết sản phẩm
│   ├── GioHangController.cs    ← Giỏ hàng, đặt hàng, đơn hàng của khách
│   ├── TaiKhoanController.cs   ← Đăng nhập, đăng ký, hồ sơ, đổi mật khẩu
│   ├── NhanVienController.cs   ← Nhân viên xử lý đơn
│   ├── QuanTriController.cs    ← Quản trị: sản phẩm, danh mục, tài khoản, thống kê
│   └── TrangChuController.cs   ← Trang lỗi, trang ghi nguồn ảnh
│
├── Views/                      ← Giao diện (.cshtml); mỗi thư mục ứng với 1 controller
│   ├── Shared/_Layout.cshtml   ← Khung chung: header, menu, footer cho mọi trang
│   ├── _ViewImports.cshtml     ← Khai báo dùng chung (using, tag helper)
│   ├── _ViewStart.cshtml       ← Chỉ định mọi trang dùng _Layout
│   ├── CuaHang/  GioHang/  TaiKhoan/  NhanVien/  QuanTri/  TrangChu/
│
├── wwwroot/                    ← File tĩnh gửi thẳng cho trình duyệt
│   ├── css/                    ← Giao diện: giaodien.css, quantri.css, quanly.css, thuvienanh.css
│   ├── js/ungdung.js           ← JavaScript nhỏ
│   └── images/                 ← Ảnh sản phẩm; images/products/ chứa ảnh admin tải lên
│
├── CoSoDuLieu/LuocDo.sql       ← Script SQL tham khảo theo ERD (không bắt buộc chạy)
└── KiemThu/                    ← Test tự động (xUnit)
```

---

## 4. Program.cs — nơi chương trình bắt đầu

File: [Program.cs](Program.cs). Khi chạy `dotnet run`, máy chạy file này **từ trên xuống dưới**. Nó có 2 nửa:

### Nửa 1: Đăng ký dịch vụ (`builder.Services...`)

"Dịch vụ" là những thứ chương trình cần dùng. Đăng ký ở đây rồi controller nào cần thì **tự được đưa vào** (gọi là **Dependency Injection** — xem phần 13).

| Dòng | Code | Ý nghĩa |
|---|---|---|
| 7–22 | `AddControllersWithViews(...)` | Bật MVC. Phần bên trong đổi thông báo lỗi dữ liệu (ví dụ gõ chữ vào ô số) sang tiếng Việt |
| 24 | `WebEncoderOptions` | Giữ nguyên chữ tiếng Việt có dấu trong HTML (không biến thành `&#x1EA1;`) |
| [25](Program.cs#L25) | `AddDbContext<ApplicationDbContext>(... UseSqlServer(...))` | Kết nối SQL Server. Chuỗi kết nối lấy từ `appsettings.json` → `ConnectionStrings:DefaultConnection` |
| [26–40](Program.cs#L26) | `AddIdentity<ApplicationUser, IdentityRole>(...)` | Bật hệ thống tài khoản. Quy định mật khẩu: **ít nhất 8 ký tự, có số, chữ hoa, chữ thường, ký tự đặc biệt**. Email không được trùng. **Sai mật khẩu 5 lần → khóa 15 phút** |
| [41–48](Program.cs#L41) | `ConfigureApplicationCookie` | Cookie đăng nhập: chưa đăng nhập thì chuyển tới `/TaiKhoan/DangNhap`; không đủ quyền thì tới `/TaiKhoan/KhongCoQuyen`. `HttpOnly` = JavaScript không đọc được cookie (chống đánh cắp) |
| [49–56](Program.cs#L49) | `AddSession` | Bật **Session**: bộ nhớ tạm phía server cho từng người. **Giỏ hàng được lưu trong Session**. Hết hạn sau 2 giờ không hoạt động |

### Nửa 2: Pipeline xử lý request (`app.Use...`)

Mỗi request đi qua lần lượt các "trạm" theo đúng thứ tự:

```
UseExceptionHandler / UseHsts  → bắt lỗi, bắt buộc HTTPS (chỉ khi chạy thật)
UseHttpsRedirection            → http:// tự chuyển sang https://
UseStaticFiles                 → nếu là file css/js/ảnh trong wwwroot thì trả luôn
UseRouting                     → xác định controller/action nào xử lý
UseSession                     → nạp giỏ hàng (session)
UseAuthentication              → đọc cookie: "người này là ai?"
UseAuthorization               → kiểm tra: "người này có được vào trang này không?"
MapControllerRoute             → gọi đúng hàm trong controller
```

**Vì sao thứ tự quan trọng?** Phải biết "là ai" (Authentication) trước rồi mới kiểm tra "được phép không" (Authorization).

[Dòng 71](Program.cs#L71): `KhoiTaoDuLieu.InitializeAsync(...)` → tạo database và dữ liệu mẫu trước khi web chạy (xem phần 6.4).

---

## 5. Models — các lớp dữ liệu

File: [Models/ThucThe.cs](Models/ThucThe.cs). Mỗi lớp (class) = **một bảng** trong database. Mỗi thuộc tính (property) = **một cột**.

### 5.1. Đọc hiểu một lớp

```csharp
public sealed class Product                       // → bảng SAN_PHAM
{
    public int Id { get; set; }                   // → cột MaSP, khóa chính (tên "Id" được EF tự hiểu là khóa chính, tự tăng)
    public int CategoryId { get; set; }           // → cột MaNhom, khóa ngoại tới NHOM_SAN_PHAM
    public ProductCategory Category { get; set; } // → "navigation property": đi từ sản phẩm sang nhóm của nó (không phải cột)
    [Required, StringLength(150)]                 // → bắt buộc nhập, tối đa 150 ký tự (NOT NULL, nvarchar(150))
    public string Name { get; set; } = "";        // → cột TenSP
    [Range(0, 999999999)] public decimal Price    // → giá trị phải từ 0 tới 999.999.999
    ...
    public ICollection<ProductImage> Images       // → 1 sản phẩm có NHIỀU ảnh (quan hệ 1–n)
}
```

- `[Required]`, `[StringLength]`, `[Range]` là **Data Annotations** (chú thích dữ liệu). Chúng dùng cho 2 việc: (1) EF Core tạo ràng buộc cột trong database, (2) MVC kiểm tra dữ liệu người dùng nhập vào form.
- `{ get; set; }` = thuộc tính đọc được, ghi được.
- `string?` (có dấu `?`) = được phép rỗng (NULL). `string` không có `?` = bắt buộc.
- `sealed` = không cho lớp khác kế thừa (chỉ là thói quen code chặt chẽ, không ảnh hưởng chức năng).

### 5.2. Các lớp thực thể (lưu vào database)

| Lớp C# | Bảng (ERD) | Mô tả | Dòng |
|---|---|---|---|
| `ApplicationUser` | NGUOI_DUNG | Tài khoản. Kế thừa `IdentityUser` (đã có sẵn Email, PasswordHash, PhoneNumber…), thêm `FullName`, `Address`, `CreatedAt` | [6](Models/ThucThe.cs#L6) |
| `ProductCategory` | NHOM_SAN_PHAM | Nhóm sản phẩm (Gốm sứ, Đồ gỗ…) | [13](Models/ThucThe.cs#L13) |
| `Supplier` | NHA_CUNG_CAP | Nhà cung cấp | [21](Models/ThucThe.cs#L21) |
| `Material` | CHAT_LIEU | Chất liệu (Gỗ hương, Tre…) | [31](Models/ThucThe.cs#L31) |
| `UsagePurpose` | MUC_DICH | Mục đích (Quà tặng, Trang trí…) | [38](Models/ThucThe.cs#L38) |
| `Product` | SAN_PHAM | Sản phẩm | [45](Models/ThucThe.cs#L45) |
| `ProductImage` | HINH_ANH | Ảnh sản phẩm (`IsPrimary` = ảnh chính) | [73](Models/ThucThe.cs#L73) |
| `ProductMaterial` | LAM_TU | Bảng nối sản phẩm ↔ chất liệu (nhiều–nhiều) | [83](Models/ThucThe.cs#L83) |
| `ProductPurpose` | PHU_HOP | Bảng nối sản phẩm ↔ mục đích | [84](Models/ThucThe.cs#L84) |
| `ProductSupplier` | CUNG_CAP | Bảng nối sản phẩm ↔ nhà cung cấp | [85](Models/ThucThe.cs#L85) |
| `CustomerOrder` | DON_HANG | Đơn hàng. `Code` = mã đơn hiển thị cho khách (vd `MV2612141530ABCDE`) | [87](Models/ThucThe.cs#L87) |
| `OrderItem` | CHI_TIET_DON_HANG | Từng dòng trong đơn: sản phẩm, số lượng, **đơn giá tại lúc mua** | [102](Models/ThucThe.cs#L102) |
| `Payment` | THANH_TOAN | Thanh toán của đơn (1 đơn – 1 thanh toán) | [114](Models/ThucThe.cs#L114) |
| `Shipment` | GIAO_HANG | Giao hàng: người nhận, SĐT, địa chỉ, phí, mã vận đơn | [126](Models/ThucThe.cs#L126) |
| `ProductReview` | DANH_GIA | Đánh giá 1–5 sao | [169](Models/ThucThe.cs#L169) |

**Vì sao `OrderItem` lưu cả `ProductName` và `UnitPrice`?** Vì giá và tên sản phẩm có thể thay đổi sau này. Đơn hàng cũ phải giữ đúng giá **tại thời điểm mua**, giống hóa đơn giấy.

**Vì sao `Product` có `RowVersion` với `[Timestamp]`?** Đây là cơ chế chống **2 người sửa cùng lúc** (concurrency). SQL Server tự tăng giá trị này mỗi lần dòng bị sửa. Nếu 2 người cùng đặt mua món cuối cùng, người lưu sau sẽ bị báo lỗi thay vì làm tồn kho âm.

### 5.3. Các lớp "Input" (dữ liệu form, KHÔNG lưu database)

Chúng chỉ dùng để nhận dữ liệu người dùng gõ vào form và kiểm tra hợp lệ. Thông báo lỗi tiếng Việt được viết sẵn ở `ErrorMessage`:

| Lớp | Form | Dòng |
|---|---|---|
| `LoginInput` | Đăng nhập | [217](Models/ThucThe.cs#L217) |
| `RegisterInput` | Đăng ký (có `[Compare]` kiểm tra nhập lại mật khẩu khớp) | [223](Models/ThucThe.cs#L223) |
| `ProfileInput` | Sửa hồ sơ | [232](Models/ThucThe.cs#L232) |
| `ChangePasswordInput` | Đổi mật khẩu | [194](Models/ThucThe.cs#L194) |
| `CustomerInput` | Thông tin giao hàng khi đặt | [141](Models/ThucThe.cs#L141) |
| `ProductInput` | Form thêm/sửa sản phẩm của admin (có cả file ảnh `IFormFile`) | [150](Models/ThucThe.cs#L150) |
| `ReviewInput` | Viết đánh giá | [188](Models/ThucThe.cs#L188) |
| `CreateUserInput` | Admin tạo tài khoản | [201](Models/ThucThe.cs#L201) |

**Vì sao tách lớp Input riêng mà không dùng thẳng lớp `Product`?** Để người dùng chỉ gửi được đúng các trường cho phép. Nếu dùng thẳng lớp thực thể, kẻ xấu có thể gửi thêm trường ẩn (ví dụ `Stock=99999`). Lỗi này gọi là **over-posting**.

### 5.4. Lớp phụ

- `CartItem` ([66](Models/ThucThe.cs#L66)): một dòng trong giỏ hàng (sản phẩm + số lượng + thành tiền). Không lưu database.
- `ShopRules` ([181](Models/ThucThe.cs#L181)): quy tắc phí ship. **Đơn từ 1.000.000₫ miễn phí giao hàng, dưới mức đó phí 30.000₫.**
- `InputRules` ([210](Models/ThucThe.cs#L210)): mẫu kiểm tra số điện thoại (biểu thức chính quy – Regex) dùng chung cho mọi form.

---

## 6. Database — EF Core, DbContext, tên bảng tiếng Việt

### 6.1. EF Core là gì? (rất hay bị hỏi)

**ORM** (Object-Relational Mapping) = công cụ "phiên dịch" giữa **đối tượng C#** và **bảng SQL**. Thay vì viết SQL tay:

```sql
SELECT TOP 9 * FROM SAN_PHAM WHERE TrangThaiSP = N'Active' AND GiaBan <= 500000 ORDER BY GiaBan
```

ta viết C#:

```csharp
db.Products.Where(p => p.Status == "Active" && p.Price <= 500000).OrderBy(p => p.Price).Take(9).ToListAsync();
```

EF Core tự dịch ra câu SQL ở trên. Cách viết `Where`, `OrderBy`, `Select`… này gọi là **LINQ**.

**Lợi ích:** code gọn; kiểm tra lỗi ngay lúc biên dịch; **tự chống SQL Injection** (vì EF luôn dùng tham số, không ghép chuỗi).

### 6.2. ApplicationDbContext — "cầu nối" với database

File: [DuLieu/ApplicationDbContext.cs](DuLieu/ApplicationDbContext.cs)

```csharp
public sealed class ApplicationDbContext(...) : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<Product> Products => Set<Product>();   // db.Products ≈ bảng SAN_PHAM
    public DbSet<CustomerOrder> Orders => ...;           // db.Orders   ≈ bảng DON_HANG
    ...
```

- Kế thừa `IdentityDbContext` → tự có các bảng tài khoản, vai trò của Identity.
- Mỗi `DbSet<T>` = một bảng. Controller viết `db.Products...` là đang làm việc với bảng sản phẩm.
- Hàm `OnModelCreating` cấu hình thêm những gì Data Annotations không nói được:
  - `HasPrecision(18, 2)`: kiểu tiền `decimal(18,2)` (18 chữ số, 2 số lẻ).
  - `HasKey(x => new { x.ProductId, x.MaterialId })`: **khóa chính kép** cho bảng nối.
  - `HasIndex(x => x.Code).IsUnique()`: mã đơn **không được trùng**.
  - `OnDelete(DeleteBehavior.Restrict)`: **không cho xóa** sản phẩm đã nằm trong đơn hàng (giữ lịch sử).
  - `OnDelete(DeleteBehavior.Cascade)`: xóa sản phẩm thì **xóa luôn** đánh giá của nó.
  - Một khách chỉ đánh giá một sản phẩm một lần: index unique trên `(ProductId, UserId)`.
  - Cuối cùng gọi `LuocDoTiengViet.Apply(b)` để đổi tên bảng/cột sang tiếng Việt.

### 6.3. LuocDoTiengViet — tên bảng tiếng Việt theo ERD

File: [DuLieu/LuocDoTiengViet.cs](DuLieu/LuocDoTiengViet.cs)

Trong C#, lớp vẫn tên tiếng Anh (`Product`, `Price`), nhưng trong SQL Server bảng/cột tên tiếng Việt (`SAN_PHAM`, `GiaBan`). File này chứa bảng ánh xạ:

```csharp
Map<Product>("Products", "SAN_PHAM", ("Id", "MaSP"), ("Name", "TenSP"), ("Price", "GiaBan"), ...)
//   lớp C#    tên cũ     tên mới      thuộc tính → cột
```

- Hàm `Apply`: báo cho EF Core dùng tên mới (`ToTable`, `HasColumnName`).
- Hàm `UpgradeSql`: sinh câu lệnh `sp_rename` để đổi tên database cũ (đã tạo bằng tên tiếng Anh) sang tiếng Việt **mà không mất dữ liệu**.

**Nếu cô hỏi "sao code tiếng Anh mà database tiếng Việt?":** "Em đặt tên lớp theo quy ước tiếng Anh của C#, còn tên bảng/cột trong database em ánh xạ sang tiếng Việt cho khớp ERD bằng Fluent API (`ToTable`, `HasColumnName`) trong `OnModelCreating`."

**Bảng đối chiếu đầy đủ:**

| Bảng | Cột |
|---|---|
| NGUOI_DUNG | MaND, HoTen, Email, TenDangNhap, MatKhauHash, SDT, DiaChi, NgayTaoTK, KhoaDen (+ các cột kỹ thuật của Identity) |
| VAI_TRO | MaVaiTro, TenVaiTro |
| NGUOI_DUNG_VAI_TRO | MaND, MaVaiTro |
| NHOM_SAN_PHAM | MaNhom, TenNhom, MoTaNhom |
| CHAT_LIEU | MaChatLieu, TenChatLieu |
| MUC_DICH | MaMucDich, TenMucDich |
| NHA_CUNG_CAP | MaNCC, TenNCC, SDTNCC, EmailNCC, DiaChiNCC |
| SAN_PHAM | MaSP, MaNhom, TenSP, MoTaSP, GiaBan, SoLuongTon, KichThuoc, TrongLuong, XuatXu, TrangThaiSP, NgayTaoSP, PhienBan |
| HINH_ANH | MaHinh, MaSP, DuongDan, LaAnhChinh, ThuTu |
| LAM_TU / PHU_HOP / CUNG_CAP | (MaSP, MaChatLieu) / (MaSP, MaMucDich) / (MaSP, MaNCC) |
| DON_HANG | MaDH, MaTraCuu, MaND, NgayDat, TongTien, TrangThaiDH, GhiChuDH |
| CHI_TIET_DON_HANG | MaCTDH, MaDH, MaSP, TenSP, SoLuong, DonGia |
| THANH_TOAN | MaTT, MaDH, PhuongThucTT, SoTien, TrangThaiTT, NgayTT, MaGiaoDich |
| GIAO_HANG | MaGiao, MaDH, TenNguoiNhan, SDTNhan, DiaChiGiao, PhiVanChuyen, MaVanDon, TrangThaiGiao, NgayGui, NgayNhan |
| DANH_GIA | MaDG, MaSP, MaND, SoSao, NoiDung, NgayDG |

### 6.4. KhoiTaoDuLieu — tự tạo database và dữ liệu mẫu

File: [DuLieu/KhoiTaoDuLieu.cs](DuLieu/KhoiTaoDuLieu.cs). Chạy mỗi lần web khởi động:

1. Nếu database cũ dùng tên tiếng Anh → đổi tên sang tiếng Việt.
2. `EnsureCreatedAsync()`: **chưa có database thì tạo** toàn bộ bảng theo model. Có rồi thì bỏ qua.
3. `UpgradeSchemaAsync`: tạo bổ sung bảng `DANH_GIA` nếu database cũ chưa có.
4. Tạo 3 vai trò `Admin`, `Employee`, `Customer` nếu chưa có.
5. Tạo tài khoản admin từ `appsettings.json` (`InitialAdmin:Email` / `Password`).
6. Thêm 25 sản phẩm mẫu (6 sản phẩm ban đầu + 19 sản phẩm mở rộng) nếu chưa có.

Chạy lại nhiều lần **không bị nhân đôi dữ liệu**, vì bước nào cũng kiểm tra "đã có chưa" trước khi thêm. Tính chất này gọi là **idempotent**.

**Vì sao không dùng Migration?** Dự án dùng `EnsureCreated` cho đơn giản: chỉ cần chạy là có database, không phải gõ lệnh migration. Nhược điểm: `EnsureCreated` không tự cập nhật bảng khi model thay đổi, nên phần nâng cấp được viết tay bằng SQL.

### 6.5. Dữ liệu lấy về và ghi xuống thế nào

**Đọc:**
```csharp
var product = await db.Products
    .AsNoTracking()                  // chỉ đọc để hiển thị → nhanh hơn
    .Include(p => p.Images)          // lấy kèm ảnh (JOIN bảng HINH_ANH)
    .FirstOrDefaultAsync(p => p.Id == id);   // lấy 1 dòng, không có thì null
```

**Ghi:**
```csharp
db.Reviews.Add(review);              // đánh dấu "sẽ thêm"
product.Stock -= 1;                  // sửa thuộc tính → EF tự nhận biết "đã thay đổi"
await db.SaveChangesAsync();         // LÚC NÀY mới thật sự chạy INSERT / UPDATE xuống SQL Server
```

**`async` / `await` là gì?** Khi chờ database trả lời, server không đứng im mà đi phục vụ người khác. Nhờ vậy web chịu được nhiều người dùng cùng lúc hơn.

---

## 7. Controllers — từng chức năng làm gì

**Mẫu chung của một controller:**

```csharp
public sealed class CuaHangController(ApplicationDbContext db) : Controller   // db được "tiêm" vào tự động
{
    public async Task<IActionResult> Index(...) { ... return View(model); }    // trả về trang HTML
    [HttpPost, ValidateAntiForgeryToken]                                        // chỉ nhận POST, kiểm tra token chống giả mạo
    public async Task<IActionResult> Review(...) { ... return Redirect(...); }  // xử lý xong thì chuyển trang
}
```

**Các kiểu trả về thường gặp:**

| Lệnh | Nghĩa |
|---|---|
| `View(model)` | Hiển thị file `.cshtml` cùng tên action, kèm dữ liệu |
| `RedirectToAction("Index")` | Chuyển trình duyệt sang trang khác |
| `NotFound()` | Lỗi 404 – không tìm thấy |
| `BadRequest()` | Lỗi 400 – dữ liệu gửi lên sai |
| `Challenge()` | Bắt đăng nhập |

**Cách truyền thông tin sang View:**

| Cách | Dùng khi |
|---|---|
| `View(model)` + `@model` trong view | Dữ liệu chính của trang (cách chuẩn nhất) |
| `ViewBag.Xxx = ...` | Vài dữ liệu phụ (danh sách cho ô chọn, từ khóa tìm kiếm…) |
| `TempData["Notice"] = "..."` | Thông báo **sống qua 1 lần chuyển trang** (vd "Đặt hàng thành công!") — hiển thị ở `_Layout` |

**Kiểm tra quyền:**

| Thuộc tính | Nghĩa |
|---|---|
| `[Authorize]` | Phải đăng nhập |
| `[Authorize(Roles = "Admin")]` | Phải là Admin |
| `[Authorize(Roles = "Admin,Employee")]` | Admin **hoặc** nhân viên |
| `[AllowAnonymous]` | Ai cũng vào được |

---

### 7.1. CuaHangController — cửa hàng

File: [Controllers/CuaHangController.cs](Controllers/CuaHangController.cs)

**`Index` — Trang chủ: tìm kiếm, lọc, sắp xếp, phân trang** ([dòng 22](Controllers/CuaHangController.cs#L22))

1. Tham số (`q`, `category`, `minPrice`, `sort`, `page`…) **tự lấy từ URL** (gọi là **Model Binding**). Ví dụ `/?category=Gốm sứ&sort=price_asc&page=2`.
2. Bắt đầu với "sản phẩm đang bán": `db.Products.Where(p => p.Status == "Active")`.
3. Người dùng chọn bộ lọc nào thì **nối thêm** `Where` đó: tìm theo tên/mô tả, nhóm, chất liệu, mục đích, khoảng giá, còn hàng. Đến đây **chưa chạy SQL**; EF chỉ đang "ghép" câu truy vấn.
4. Sắp xếp bằng `switch`: mới nhất / giá tăng / giá giảm / tên A–Z / đánh giá cao.
5. `CountAsync()` đếm tổng số sản phẩm → tính tổng số trang (9 sản phẩm/trang). `Math.Clamp` giữ số trang trong khoảng hợp lệ (gõ `page=999` thì về trang cuối).
6. `Skip((page-1)*9).Take(9)` → **phân trang**: bỏ qua các trang trước, lấy 9 cái.
7. Lấy điểm đánh giá trung bình (`RatingsAsync`: `GroupBy` theo sản phẩm, tính `Average` và `Count`).
8. Gói tất cả vào `ShopIndexViewModel` → `return View(model)`.

**`SanPham(id)` — Chi tiết sản phẩm** ([dòng 56](Controllers/CuaHangController.cs#L56))

- Lấy sản phẩm kèm nhóm, ảnh, chất liệu, mục đích. Không có hoặc đang ẩn → 404.
- Lấy tối đa 4 **sản phẩm liên quan** (cùng nhóm, ưu tiên còn hàng).
- Lấy danh sách đánh giá.
- Kiểm tra người đang xem **đã mua và nhận món này chưa** (có đơn "Đã giao" chứa sản phẩm) → nếu có thì hiện nút "Viết đánh giá".

**`Review` — Gửi đánh giá** ([dòng 71](Controllers/CuaHangController.cs#L71))

- `[Authorize]`: phải đăng nhập.
- **Chỉ ai đã nhận hàng thành công** mới được đánh giá (`HasReceivedAsync`).
- Mỗi người 1 đánh giá cho 1 sản phẩm: đã có thì **sửa**, chưa có thì **thêm**.

---

### 7.2. GioHangController — giỏ hàng và đơn hàng của khách

File: [Controllers/GioHangController.cs](Controllers/GioHangController.cs)

**Giỏ hàng lưu ở đâu?** Trong **Session** (bộ nhớ phía server), không lưu database. Giỏ là một `Dictionary<int, int>` (mã sản phẩm → số lượng), được chuyển thành chuỗi JSON để cất vào session:

```csharp
private Dictionary<int, int> Cart => ... JsonSerializer.Deserialize(...)   // đọc giỏ
private void SaveCart(...) => HttpContext.Session.SetString("cart", JsonSerializer.Serialize(cart));  // lưu giỏ
```

Nhờ vậy **chưa đăng nhập vẫn thêm được vào giỏ**; chỉ lúc đặt hàng mới bắt đăng nhập.

| Action | Làm gì | Dòng |
|---|---|---|
| `Index` | Xem giỏ. `ItemsAsync` đọc lại giá và tồn kho **mới nhất từ database** (không tin số lưu trong giỏ) | [24](Controllers/GioHangController.cs#L24) |
| `Them` | Thêm vào giỏ. Không vượt tồn kho, tối đa 20 cái/món | [26](Controllers/GioHangController.cs#L26) |
| `CapNhat` | Sửa số lượng; nhập 0 = xóa | [34](Controllers/GioHangController.cs#L34) |
| `Xoa` / `XoaHet` | Xóa 1 món / xóa hết | [41](Controllers/GioHangController.cs#L41) |
| `DatHang` (GET) | Trang điền thông tin giao hàng; điền sẵn tên, SĐT, địa chỉ từ hồ sơ | [51](Controllers/GioHangController.cs#L51) |
| **`DatHang` (POST)** | **ĐẶT HÀNG** — xem kỹ ở [phần 9.1](#91-đặt-hàng--quan-trọng-nhất) | [58](Controllers/GioHangController.cs#L58) |
| `DonHang` | Danh sách đơn của tôi, lọc theo trạng thái | [87](Controllers/GioHangController.cs#L87) |
| `ChiTietDonHang` | Chi tiết 1 đơn (chỉ xem được **đơn của chính mình**) + chỗ viết đánh giá nếu đã giao | [96](Controllers/GioHangController.cs#L96) |
| `HuyDon` | Khách tự hủy — chỉ khi đơn còn "Chờ xác nhận" và chưa thanh toán | [113](Controllers/GioHangController.cs#L113) |
| `DatLai` | Mua lại: bỏ các món của đơn cũ vào giỏ (chỉ món còn bán, còn hàng) | [125](Controllers/GioHangController.cs#L125) |

---

### 7.3. TaiKhoanController — tài khoản

File: [Controllers/TaiKhoanController.cs](Controllers/TaiKhoanController.cs). Hai dịch vụ của Identity được tiêm vào:
- `UserManager` (`users`): tạo / sửa / tìm tài khoản, đổi mật khẩu, gán vai trò.
- `SignInManager` (`signIn`): đăng nhập, đăng xuất (tạo / xóa cookie).

| Action | Làm gì | Dòng |
|---|---|---|
| `DangNhap` (POST) | `PasswordSignInAsync(email, mật khẩu, false, true)`; tham số cuối `true` = **bật khóa khi sai nhiều lần**. Thành công → về trang trước đó (`returnUrl`) | [12](Controllers/TaiKhoanController.cs#L12) |
| `DangKy` (POST) | Kiểm tra form → `users.CreateAsync(user, password)` (**tự băm mật khẩu**) → gán vai trò `Customer` → đăng nhập luôn | [22](Controllers/TaiKhoanController.cs#L22) |
| `DangXuat` | Xóa cookie đăng nhập. Là POST để trang lạ không đăng xuất mình được | [35](Controllers/TaiKhoanController.cs#L35) |
| `HoSo` | Xem/sửa họ tên, SĐT, địa chỉ | [37](Controllers/TaiKhoanController.cs#L37) |
| `DoiMatKhau` | `ChangePasswordAsync` (phải đúng mật khẩu cũ) → `RefreshSignInAsync` làm mới cookie | [51](Controllers/TaiKhoanController.cs#L51) |
| `RedirectToLocal` | Chỉ cho chuyển về **địa chỉ nội bộ** (`Url.IsLocalUrl`) → chống **Open Redirect** (kẻ xấu gửi link đăng nhập rồi đẩy nạn nhân sang web lừa đảo) | |

**`ModelState.IsValid`** là gì? Sau khi Model Binding đổ dữ liệu form vào lớp Input, MVC kiểm tra các `[Required]`, `[Range]`, `[EmailAddress]`… Có lỗi thì `IsValid = false` → trả lại form kèm thông báo lỗi.

---

### 7.4. NhanVienController — nhân viên xử lý đơn

File: [Controllers/NhanVienController.cs](Controllers/NhanVienController.cs). Có `[Authorize(Roles = "Admin,Employee")]`.

| Action | Làm gì | Dòng |
|---|---|---|
| `DonHang` | Danh sách mọi đơn; tìm theo mã đơn / tên khách / SĐT; lọc trạng thái | [12](Controllers/NhanVienController.cs#L12) |
| `ChiTietDonHang` | Chi tiết đơn (in phiếu được) | [21](Controllers/NhanVienController.cs#L21) |
| `CapNhatTrangThai` | Đổi trạng thái đơn theo quy tắc của `OrderWorkflow` (phần 9.2). Giao thành công thì ghi ngày nhận; đơn COD tự chuyển "Đã thanh toán" | [28](Controllers/NhanVienController.cs#L28) |
| `CapNhatVanChuyen` | Nhập mã vận đơn, sửa phí ship → **tính lại tổng tiền** | [65](Controllers/NhanVienController.cs#L65) |
| `XacNhanThanhToan` | Xác nhận đã nhận chuyển khoản (cho các đơn cũ dùng chuyển khoản; hiện tại khi đặt hàng chỉ còn COD) | [87](Controllers/NhanVienController.cs#L87) |

---

### 7.5. QuanTriController — quản trị

File: [Controllers/QuanTriController.cs](Controllers/QuanTriController.cs). Có `[Authorize(Roles = "Admin")]` → **chỉ Admin vào được**.

**Bảng điều khiển** — `Index` ([16](Controllers/QuanTriController.cs#L16)): đếm số sản phẩm, đơn, đơn chờ xử lý, doanh thu (chỉ tính đơn **đã thanh toán và không bị hủy**), số khách, sản phẩm sắp hết hàng (tồn < 5), 8 đơn mới nhất.

**Quản lý sản phẩm:**

| Action | Làm gì | Dòng |
|---|---|---|
| `DanhSachSanPham` | Danh sách; lọc theo tên, trạng thái, nhóm, sắp hết hàng | [28](Controllers/QuanTriController.cs#L28) |
| `SanPham(id)` | Form thêm (id rỗng) hoặc sửa | [39](Controllers/QuanTriController.cs#L39) |
| **`LuuSanPham`** | Lưu sản phẩm, xem chi tiết bên dưới | [48](Controllers/QuanTriController.cs#L48) |
| `XoaSanPham` | Sản phẩm **đã có trong đơn hàng → chỉ ẩn**, không xóa (giữ lịch sử đơn). Chưa ai mua → xóa thật, xóa cả file ảnh | [89](Controllers/QuanTriController.cs#L89) |
| `DoiTrangThaiSanPham` | Ẩn ↔ hiện | [97](Controllers/QuanTriController.cs#L97) |
| `DatAnhChinh` / `XoaAnh` | Chọn ảnh chính / xóa ảnh (xóa ảnh chính thì ảnh kế tiếp thành ảnh chính) | [105](Controllers/QuanTriController.cs#L105) |

**`LuuSanPham` làm gì, theo thứ tự:**
1. Kiểm tra nhóm sản phẩm có tồn tại.
2. Kiểm tra ảnh tải lên: **≤ 5 MB**, đuôi `.jpg/.png/.webp`, **và đọc vài byte đầu của file** xem có đúng là ảnh thật không (`IsImageAsync` — [dòng 271](Controllers/QuanTriController.cs#L271)). Kỹ thuật này gọi là kiểm tra "magic number": file JPG luôn bắt đầu bằng `FF D8 FF`, PNG bắt đầu bằng `89 50 4E 47…`. Nhờ vậy, đổi tên file `virus.exe` thành `virus.jpg` vẫn bị chặn.
3. Chất liệu được gõ tự do, cách nhau bằng dấu phẩy ("Tre, vải lụa"). `ParseMaterialNames` tách chuỗi, bỏ trùng; `ResolveMaterialsAsync` dùng lại chất liệu đã có hoặc tạo mới.
4. Lưu file ảnh vào `wwwroot/images/products/` với **tên ngẫu nhiên GUID** (không dùng tên gốc → tránh trùng tên và tránh tên file độc hại).
5. Gán dữ liệu từ form vào `Product`, cập nhật các liên kết chất liệu / mục đích / nhà cung cấp.
6. `SaveChangesAsync()`.

**Danh mục phụ** (dòng 121–167): Thêm / sửa / xóa **nhóm sản phẩm, chất liệu, mục đích, nhà cung cấp**. Quy tắc chung: **đang có sản phẩm dùng thì không cho xóa**.

**Tài khoản:**

| Action | Làm gì | Dòng |
|---|---|---|
| `NguoiDung` | Danh sách, tìm, lọc theo vai trò | [169](Controllers/QuanTriController.cs#L169) |
| `TaoNguoiDung` | Tạo tài khoản nhân viên / khách / admin | [182](Controllers/QuanTriController.cs#L182) |
| `DatVaiTro` | Đổi vai trò. **Admin không thể tự gỡ quyền admin của mình** (tránh mất quyền quản trị). `UpdateSecurityStampAsync` buộc người đó đăng nhập lại để nhận quyền mới | [198](Controllers/QuanTriController.cs#L198) |
| `KhoaTaiKhoan` | Khóa / mở khóa. Khóa = đặt `LockoutEnd` = vô hạn. **Không tự khóa chính mình** | [207](Controllers/QuanTriController.cs#L207) |

**Đánh giá:** `Reviews` / `DeleteReview` — xem, lọc theo số sao, xóa đánh giá xấu.

**Thống kê** — `BaoCao` ([220](Controllers/QuanTriController.cs#L220)):
- Chọn **năm / quý / tháng** → tính ngày bắt đầu, ngày kết thúc.
- Thời gian lưu trong DB theo **giờ UTC** (giờ quốc tế), nên phải đổi sang UTC trước khi so sánh.
- Doanh thu = tổng tiền các đơn **đã thanh toán, không bị hủy**.
- **Top 10 sản phẩm bán chạy**: `GroupBy` theo sản phẩm, `Sum` số lượng và doanh thu, sắp xếp giảm dần.
- Đếm số đơn theo từng trạng thái.

---

### 7.6. TrangChuController

File: [Controllers/TrangChuController.cs](Controllers/TrangChuController.cs)
- `Loi`: trang báo lỗi chung.
- `NguonAnh`: đọc file `credits.json` → hiển thị nguồn và giấy phép ảnh lấy từ Wikimedia Commons. Giấy phép CC BY bắt buộc ghi nguồn tác giả.

---

### 7.7. XuLyDonHang / OrderWorkflow — quy tắc đơn hàng

File: [DuLieu/XuLyDonHang.cs](DuLieu/XuLyDonHang.cs)

- `CancelAsync`: hủy đơn = **cộng trả lại tồn kho** + đổi trạng thái đơn, giao hàng, thanh toán thành "Đã hủy". Dùng chung cho khách hủy và nhân viên hủy (viết một chỗ, dùng hai nơi).
- `OrderWorkflow`: các trạng thái và **luật chuyển trạng thái**, xem [phần 9.2](#92-trạng-thái-đơn-hàng).

### 7.8. ThongBaoLoiTiengViet

File: [DuLieu/ThongBaoLoiTiengViet.cs](DuLieu/ThongBaoLoiTiengViet.cs). Identity mặc định báo lỗi tiếng Anh ("Passwords must have at least one digit"). Lớp này **ghi đè (override)** từng hàm để trả về tiếng Việt. Được đăng ký ở `Program.cs` bằng `.AddErrorDescriber<...>()`.

---

## 8. Views — giao diện Razor

### 8.1. Cú pháp Razor cơ bản

File `.cshtml` = HTML + C#. Dấu `@` chuyển sang C#:

```cshtml
@model ShopIndexViewModel                          @* khai báo kiểu dữ liệu trang nhận từ controller *@

<span>@Model.TotalCount sản phẩm</span>             @* in giá trị ra HTML *@

@foreach (var p in Model.Products) {               @* vòng lặp: mỗi sản phẩm 1 thẻ *@
    <article class="product-card">
        <a asp-action="Product" asp-route-id="@p.Id">@p.Name</a>
        <strong>@p.Price.ToString("N0")₫</strong>   @* N0 = định dạng 485,000 *@
    </article>
}

@if (Model.Products.Count == 0) { <div>Không tìm thấy sản phẩm</div> }
```

**Razor tự mã hóa HTML (HTML encoding).** Nếu ai đó đặt tên `<script>alert(1)</script>` thì trang chỉ hiện ra đúng dòng chữ đó, không chạy script. Nhờ vậy **chống được tấn công XSS**.

### 8.2. Tag Helper — thuộc tính `asp-...`

| Tag helper | Ý nghĩa |
|---|---|
| `asp-controller="GioHang" asp-action="Them"` | Tự sinh đường dẫn `/GioHang/Them` |
| `asp-route-id="@p.Id"` | Thêm tham số → `/CuaHang/SanPham/5` |
| `asp-for="Email"` | Nối ô nhập với thuộc tính `Email` của model: tự đặt `name`, `value`, kiểu ô (email/password) |
| `asp-validation-summary="All"` | Chỗ hiện danh sách lỗi của form |
| `asp-append-version="true"` | Thêm mã phiên bản vào file css/js để trình duyệt không dùng bản cũ trong bộ nhớ đệm |
| `<form method="post">` có `asp-action` | **Tự chèn token chống giả mạo** (`__RequestVerificationToken`) |

### 8.3. Layout và các file đặc biệt

- [Views/Shared/_Layout.cshtml](Views/Shared/_Layout.cshtml): **khung chung** của mọi trang (thanh thông báo, header, menu, số lượng giỏ hàng, footer). Nội dung riêng từng trang được chèn vào chỗ `@RenderBody()`. Menu đổi theo vai trò: `User.IsInRole("Admin")` thì hiện "Quản trị", là nhân viên thì hiện "Xử lý đơn". Nơi đây cũng hiển thị `TempData["Notice"]` (xanh) và `TempData["Error"]` (đỏ).
- [Views/_ViewStart.cshtml](Views/_ViewStart.cshtml): `Layout = "_Layout"` → mọi trang dùng layout trên.
- [Views/_ViewImports.cshtml](Views/_ViewImports.cshtml): các `using` và bật tag helper cho mọi view.

### 8.4. Danh sách trang

| Thư mục | File → Trang |
|---|---|
| `CuaHang/` | `Index` trang chủ + lọc; `SanPham` chi tiết sản phẩm |
| `GioHang/` | `Index` giỏ; `DatHang` đặt hàng; `DonHang` đơn của tôi; `ChiTietDonHang` chi tiết đơn |
| `TaiKhoan/` | `DangNhap`, `DangKy`, `HoSo`, `DoiMatKhau`, `KhongCoQuyen` (không đủ quyền) |
| `NhanVien/` | `DonHang`, `ChiTietDonHang` |
| `QuanTri/` | `Index` (dashboard), `DanhSachSanPham`, `SanPham` (form), `NhomSanPham`, `ChatLieu`, `MucDichSuDung`, `NhaCungCap`, `TinhThanh`, `QuocGia`, `PhuongThucThanhToan`, `NguoiDung`, `BaoCao` |
| `TrangChu/` | `Loi`, `NguonAnh` |

### 8.5. JavaScript — [wwwroot/js/ungdung.js](wwwroot/js/ungdung.js)

Chỉ có 3 việc nhỏ (website vẫn chạy được khi tắt JavaScript):
1. Bấm nút gửi form → nút đổi thành "Đang xử lý…" và bị vô hiệu hóa → **chống bấm 2 lần** (đặt hàng 2 lần).
2. Trang chi tiết: bấm ảnh nhỏ → đổi ảnh lớn.
3. Bấm nút Back của trình duyệt → trả nút về trạng thái bình thường.

---

## 9. Luồng nghiệp vụ quan trọng

### 9.1. Đặt hàng — QUAN TRỌNG NHẤT

[GioHangController.DatHang (POST) — dòng 58](Controllers/GioHangController.cs#L58)

```
Khách bấm "Xác nhận đặt hàng"
 │
 ├─ 1. Kiểm tra phương thức thanh toán = COD, giỏ không rỗng, form hợp lệ (tên, SĐT, địa chỉ)
 │
 ├─ 2. BẮT ĐẦU TRANSACTION  (BeginTransactionAsync)
 │
 ├─ 3. Đọc lại sản phẩm từ database → còn đủ hàng không? còn đang bán không?
 │      └─ Không đủ → Rollback (hủy transaction), báo "Có sản phẩm vừa hết hàng"
 │
 ├─ 4. Tính tiền: tạm tính = Σ (giá × số lượng);  phí ship = 0 nếu ≥ 1.000.000₫, ngược lại 30.000₫
 │
 ├─ 5. Tạo đơn hàng (CustomerOrder):
 │      - Mã đơn = "MV" + ngày giờ + 5 ký tự ngẫu nhiên   (vd MV2612141530A1B2C)
 │      - Mỗi món: TRỪ TỒN KHO, tạo OrderItem lưu tên + giá lúc mua
 │      - Tạo Payment (COD, "Thanh toán khi nhận hàng")
 │      - Tạo Shipment (người nhận, SĐT, địa chỉ, phí, "Chờ lấy hàng")
 │
 ├─ 6. SaveChangesAsync()  →  INSERT vào DON_HANG, CHI_TIET_DON_HANG, THANH_TOAN, GIAO_HANG; UPDATE SAN_PHAM
 │
 ├─ 7. COMMIT TRANSACTION  → mọi thay đổi chính thức có hiệu lực
 │
 ├─ 8. Xóa giỏ hàng; lưu địa chỉ vào hồ sơ nếu khách chưa có
 │
 └─ 9. Chuyển sang trang chi tiết đơn + thông báo "Đặt hàng thành công!"
```

**Transaction là gì, vì sao cần?** Transaction = gom nhiều thao tác thành **một khối: hoặc thành công hết, hoặc không có gì xảy ra** (tính *Atomicity* trong ACID). Nếu đang trừ tồn kho mà lỗi giữa chừng, nó tự **hoàn tác** (rollback), tránh cảnh "đã trừ hàng mà không có đơn".

**Vì sao đọc lại giá từ database mà không lấy giá trong giỏ/form?** Vì dữ liệu gửi từ trình duyệt **có thể bị sửa**. Giá luôn lấy từ database (server) mới đáng tin.

### 9.2. Trạng thái đơn hàng

```
 Chờ xác nhận ──► Đang chuẩn bị ──► Đang giao ──► Đã giao
      │                 │               │
      └────────┬────────┴───────────────┘
               ▼
            Đã hủy   (hoàn lại tồn kho)
```

Luật (trong `OrderWorkflow.BlockReason` — [XuLyDonHang.cs:39](DuLieu/XuLyDonHang.cs#L39)):
- **Không quay lui** (đang giao → chờ xác nhận: không được).
- Được **nhảy bước** (chờ xác nhận → đã giao).
- Đơn "Đã giao" hoặc "Đã hủy" thì **không đổi được nữa**.
- Đơn **đã thanh toán thì không hủy** được (phải hoàn tiền trước).
- Khi chuyển sang "Đã giao": ghi ngày nhận; **đơn COD tự chuyển thành "Đã thanh toán"** (vì shipper đã thu tiền).

**Khách tự hủy:** chỉ khi đơn còn "Chờ xác nhận" **và** chưa thanh toán (`CanCustomerCancel`).

### 9.3. Đánh giá sản phẩm

Khách phải **đăng nhập** + có đơn chứa sản phẩm ở trạng thái **"Đã giao"** → vào trang chi tiết đơn, viết đánh giá 1–5 sao. Mỗi người 1 đánh giá / sản phẩm (gửi lần nữa = sửa lại). Admin xóa được đánh giá.

### 9.4. Đăng ký → đăng nhập

Đăng ký → Identity **băm mật khẩu** rồi lưu vào `MatKhauHash` (không lưu mật khẩu gốc) → gán vai trò Customer → tạo cookie đăng nhập. Những lần sau, mỗi request gửi kèm cookie, server đọc cookie biết người đó là ai và có vai trò gì.

---

## 10. Bảo mật

Đây là phần cô rất hay hỏi "em bảo mật thế nào?". Bài có đủ các lớp sau:

| Mối nguy | Cách chống trong bài | Ở đâu |
|---|---|---|
| Lộ mật khẩu | Identity **băm mật khẩu** (PBKDF2 + salt), không lưu mật khẩu gốc | Identity |
| Đoán mật khẩu (brute force) | Sai 5 lần → khóa 15 phút; mật khẩu mạnh bắt buộc | `Program.cs` |
| **CSRF** (trang lạ gửi form giả mạo thay mình) | `[ValidateAntiForgeryToken]` trên mọi POST + token ẩn trong form | Mọi controller |
| **SQL Injection** | EF Core luôn dùng truy vấn có tham số | Toàn bộ |
| **XSS** (chèn mã JavaScript độc) | Razor tự mã hóa HTML khi in `@...` | Views |
| Vào trang không đủ quyền | `[Authorize]`, `[Authorize(Roles=...)]` | Controllers |
| Xem đơn của người khác | Luôn lọc `o.CustomerId == id` (id của người đang đăng nhập) | `GioHangController.ChiTietDonHang` |
| **Over-posting** (gửi thêm trường lạ) | Dùng lớp Input riêng | `Models` |
| **Open Redirect** | `Url.IsLocalUrl(returnUrl)` | `TaiKhoanController` |
| Tải file độc hại | Giới hạn 5 MB, kiểm tra đuôi **và** magic bytes, đổi tên GUID | `QuanTriController` |
| Xóa nhầm file ngoài thư mục ảnh | `DeleteUploadedFile` kiểm tra đường dẫn phải nằm trong `images/products` | `QuanTriController` |
| Sửa giá phía trình duyệt | Giá luôn đọc lại từ database khi đặt hàng | `GioHangController` |
| 2 người mua món cuối cùng cùng lúc | Transaction + `RowVersion` (kiểm soát đồng thời) | `DatHang` |
| Đánh cắp cookie bằng JS | Cookie `HttpOnly` | `Program.cs` |
| Admin tự khóa / tự gỡ quyền mình | Chặn trong `DatVaiTro`, `KhoaTaiKhoan` | `QuanTriController` |

---

## 11. Kiểm thử (tests)

Thư mục [KiemThu/ThuCongMyNghe.KiemThu](KiemThu/ThuCongMyNghe.KiemThu) — **65 test tự động** viết bằng xUnit.

- Mỗi lần chạy, bộ test **tạo một database tạm riêng** (`ThuCongMyNghe_Test_xxxx`), chạy web thật trong bộ nhớ (`WebApplicationFactory`), gửi request như trình duyệt thật, rồi kiểm tra kết quả. Chạy xong thì **xóa database tạm**, không đụng dữ liệu thật.
- Kiểm tra: phân trang, lọc, sắp xếp, giỏ hàng, đặt hàng trừ tồn kho, hủy đơn hoàn kho, phân quyền, khóa tài khoản, tải ảnh, đánh giá, đổi tên database tiếng Việt…
- Chạy: `dotnet test KiemThu/ThuCongMyNghe.KiemThu`

| File test | Kiểm tra |
|---|---|
| `ShopTests.cs` | Trang chủ, lọc, sắp xếp, phân trang, dữ liệu mẫu, nâng cấp database |
| `CartAndOrderTests.cs` | Giỏ hàng, đặt hàng, tồn kho |
| `OrderWorkflowTests.cs` | Luật chuyển trạng thái đơn |
| `AccountAndAdminTests.cs` | Tài khoản, quyền admin |
| `RegistrationTests.cs` | Đăng ký |
| `ReviewAndStaffTests.cs` | Đánh giá, nhân viên |
| `AdminProductFormTests.cs` | Form sản phẩm, ảnh |
| `FormAuditTests.cs`, `BrowserFormTests.cs` | Mọi form có token, kiểm tra dữ liệu nhập |

---

## 12. CÂU HỎI CÔ CÓ THỂ HỎI + CÂU TRẢ LỜI MẪU

> Học thuộc **ý chính**, không cần thuộc từng chữ. Trả lời bằng lời của mình và chỉ vào code khi nói.

**1. Em làm web bằng công nghệ gì? Mô hình gì?**
> ASP.NET Core MVC trên .NET 8, ngôn ngữ C#. Cơ sở dữ liệu SQL Server, truy cập bằng Entity Framework Core. Tài khoản và phân quyền dùng ASP.NET Core Identity. Giao diện viết bằng Razor (.cshtml) kết hợp HTML, CSS và một ít JavaScript.

**2. MVC là gì? Chỉ cô xem M, V, C trong bài.**
> Model là dữ liệu — trong `Models/ThucThe.cs`, ví dụ `Product`. View là giao diện — trong `Views`, ví dụ `Views/CuaHang/Index.cshtml`. Controller nhận yêu cầu, xử lý và chọn View — ví dụ `CuaHangController`. Khi vào trang chủ, `CuaHangController.Index` lấy sản phẩm từ database rồi `return View(model)`, Razor dựng ra HTML gửi về trình duyệt.

**3. Dữ liệu lấy từ database lên web như thế nào?**
> Controller dùng `ApplicationDbContext` viết truy vấn LINQ, ví dụ `db.Products.Where(...).ToListAsync()`. EF Core dịch thành câu SQL gửi xuống SQL Server, nhận kết quả về thành đối tượng C#. Controller đưa đối tượng sang View qua `return View(model)`, View dùng `@Model...` để in ra HTML.

**4. Lưu dữ liệu xuống database như thế nào?**
> Người dùng gửi form bằng POST. Model Binding đổ dữ liệu vào lớp Input, `ModelState.IsValid` kiểm tra hợp lệ. Sau đó em tạo hoặc sửa đối tượng, gọi `db.Add(...)` hoặc gán thuộc tính, rồi `SaveChangesAsync()` thì EF sinh lệnh INSERT/UPDATE. Lưu xong em redirect (mẫu Post-Redirect-Get) để F5 không gửi lại form.

**5. Chuỗi kết nối database nằm ở đâu?**
> Trong `appsettings.json`, mục `ConnectionStrings:DefaultConnection`: `Server=.\SQLEXPRESS;Database=ThuCongMyNghe;Trusted_Connection=True`. `Program.cs` đọc nó ở `AddDbContext(... UseSqlServer(...))`.

**6. Database được tạo thế nào? Em có chạy script SQL không?**
> Không cần. Lần chạy đầu, `KhoiTaoDuLieu` gọi `EnsureCreatedAsync()` để EF Core tự tạo toàn bộ bảng theo các lớp Model, rồi thêm vai trò, tài khoản admin và 25 sản phẩm mẫu. File `CoSoDuLieu/LuocDo.sql` chỉ là bản tham khảo theo ERD.

**7. Sao tên lớp tiếng Anh mà bảng trong SQL lại tiếng Việt?**
> Em đặt tên lớp theo quy ước C#, rồi dùng Fluent API `ToTable` và `HasColumnName` trong `OnModelCreating` (file `LuocDoTiengViet.cs`) để ánh xạ sang tên bảng/cột tiếng Việt cho khớp ERD. Ví dụ lớp `Product` ↔ bảng `SAN_PHAM`, thuộc tính `Price` ↔ cột `GiaBan`.

**8. Quan hệ giữa các bảng? Nhiều–nhiều làm thế nào?**
> Một–nhiều: một nhóm có nhiều sản phẩm (`SAN_PHAM.MaNhom` là khóa ngoại), một đơn có nhiều chi tiết, một sản phẩm có nhiều ảnh. Một–một: một đơn có một thanh toán và một giao hàng. Nhiều–nhiều: sản phẩm–chất liệu, sản phẩm–mục đích, sản phẩm–nhà cung cấp, mỗi quan hệ dùng một bảng nối (`LAM_TU`, `PHU_HOP`, `CUNG_CAP`) có khóa chính kép.

**9. Giỏ hàng lưu ở đâu? Sao không lưu database?**
> Lưu trong Session phía server dưới dạng JSON (mã sản phẩm → số lượng). Ưu điểm: khách chưa đăng nhập vẫn dùng được giỏ, và không tạo dữ liệu rác trong database. Khi đặt hàng mới lưu chính thức thành đơn trong database.

**10. Trình bày quy trình đặt hàng.**
> (Kể theo sơ đồ ở mục 9.1.) Điểm quan trọng: dùng **transaction**; **đọc lại tồn kho và giá** từ database; **trừ tồn kho**; lưu đơn giá tại thời điểm mua; tính phí ship; lưu đơn, chi tiết, thanh toán, giao hàng; commit; xóa giỏ.

**11. Transaction là gì? Dùng ở đâu?**
> Là nhóm thao tác thực hiện trọn vẹn hoặc không thực hiện gì. Em dùng ở chức năng đặt hàng: trừ kho và tạo đơn phải cùng thành công; lỗi giữa chừng thì rollback để không bị trừ kho mà không có đơn.

**12. Nếu hai người cùng mua món cuối cùng?**
> Khi đặt, em kiểm tra lại tồn kho trong transaction. Thêm vào đó, cột `RowVersion` ([Timestamp]) giúp EF phát hiện dòng sản phẩm đã bị người khác sửa trước, nên người lưu sau bị báo lỗi chứ không làm tồn kho âm.

**13. Phân quyền làm thế nào?**
> Dùng ASP.NET Core Identity với 3 vai trò Admin, Employee, Customer. Trên controller em đặt `[Authorize(Roles = "Admin")]` cho `QuanTriController` và `[Authorize(Roles = "Admin,Employee")]` cho `NhanVienController`. Người không đủ quyền bị chuyển sang trang `/TaiKhoan/KhongCoQuyen`. Menu trong `_Layout` cũng hiện theo `User.IsInRole(...)`.

**14. Mật khẩu lưu thế nào? Có xem được mật khẩu người dùng không?**
> Không xem được. Identity băm mật khẩu (thuật toán PBKDF2 có salt) và chỉ lưu chuỗi băm vào cột `MatKhauHash`. Khi đăng nhập, hệ thống băm mật khẩu vừa nhập rồi so sánh với chuỗi băm đã lưu.

**15. Chống tấn công thế nào?**
> (Xem bảng phần 10.) Nêu 4 ý chính: CSRF dùng `[ValidateAntiForgeryToken]`; SQL Injection được EF Core tham số hóa; XSS được Razor mã hóa HTML; phân quyền bằng `[Authorize]`. Nếu còn thời gian thì nói thêm: khóa tài khoản sau 5 lần sai, kiểm tra file ảnh tải lên.

**16. Kiểm tra dữ liệu nhập (validation) thế nào?**
> Dùng Data Annotations trên lớp Input: `[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[RegularExpression]` cho số điện thoại, `[Compare]` cho nhập lại mật khẩu. Controller kiểm tra `ModelState.IsValid`; sai thì trả lại form kèm thông báo lỗi tiếng Việt. Kiểm tra luôn được làm ở server, nên tắt JavaScript cũng không lách được.

**17. Phân trang làm thế nào?**
> Đếm tổng số sản phẩm bằng `CountAsync`, tính số trang = làm tròn lên (tổng / 9). Lấy dữ liệu trang hiện tại bằng `Skip((page - 1) * 9).Take(9)`. EF dịch thành `OFFSET ... FETCH` trong SQL, nên chỉ lấy đúng 9 dòng cần thiết.

**18. Tìm kiếm / lọc làm thế nào?**
> Bắt đầu từ truy vấn sản phẩm đang bán; người dùng chọn điều kiện nào thì nối thêm `.Where(...)` đó: tên chứa từ khóa (`Contains` → `LIKE`), theo nhóm, chất liệu, mục đích, khoảng giá, còn hàng. Các tham số nằm trên URL (form GET) nên có thể copy link gửi người khác.

**19. Xóa sản phẩm đã có người mua thì sao?**
> Không xóa thật mà chỉ ẩn (Status = Hidden) để giữ lịch sử đơn hàng. Khóa ngoại cũng được đặt `Restrict` để database không cho xóa. Sản phẩm chưa ai mua thì xóa thật, kèm file ảnh.

**20. Thống kê doanh thu tính thế nào?**
> Lọc đơn theo khoảng thời gian năm/quý/tháng, chỉ cộng tiền các đơn đã thanh toán và không bị hủy. Top sản phẩm bán chạy: `GroupBy` theo sản phẩm, `Sum` số lượng và doanh thu, sắp giảm dần, lấy 10.

**21. Dependency Injection là gì? Trong bài ở đâu?**
> Là cơ chế framework tự tạo và đưa đối tượng cần thiết vào class, class không phải tự `new`. Ví dụ `public CuaHangController(ApplicationDbContext db)`: ASP.NET thấy controller cần `db` thì tự tạo và truyền vào. Các dịch vụ được đăng ký trong `Program.cs` (`AddDbContext`, `AddIdentity`, `AddSession`).

**22. `async`/`await` để làm gì?**
> Để khi chờ database, luồng xử lý được giải phóng phục vụ request khác, giúp web chịu tải tốt hơn. Các hàm truy vấn đều có hậu tố `Async` (`ToListAsync`, `SaveChangesAsync`).

**23. `Include` để làm gì?**
> Để lấy kèm dữ liệu bảng liên quan (EF dịch thành JOIN). Ví dụ `db.Products.Include(p => p.Images)` lấy sản phẩm cùng ảnh của nó. Không `Include` thì `p.Images` sẽ rỗng.

**24. `AsNoTracking` để làm gì?**
> Báo EF rằng dữ liệu chỉ để đọc và hiển thị, không cần theo dõi thay đổi, nên chạy nhanh hơn và tốn ít bộ nhớ hơn. Dữ liệu cần sửa rồi lưu thì không dùng.

**25. `TempData` khác `ViewBag` thế nào?**
> `ViewBag` chỉ sống trong 1 request (controller → view). `TempData` sống qua 1 lần chuyển trang (redirect), nên dùng cho thông báo kiểu "Đã lưu thành công" sau khi POST rồi redirect.

**26. Bài em khác ERD ở đâu?** *(trả lời thành thật)*
> Tên bảng/cột đã theo ERD. Khác biệt: chưa tách bảng con `NHAN_VIEN`/`KHACH_HANG` mà phân biệt bằng vai trò; chưa có bảng địa giới (`TINH_THANH`, `PHUONG_XA`, `QUOC_GIA`) và `PHUONG_THUC_TT`, nên địa chỉ và phương thức thanh toán đang lưu dạng chữ; chất liệu và nhà cung cấp em làm nhiều–nhiều vì thực tế một sản phẩm có thể làm từ nhiều chất liệu; khóa `MaND` là chuỗi GUID do Identity quy định. Em có thêm bảng `DANH_GIA` để làm chức năng đánh giá.

**27. Hướng phát triển?**
> Thanh toán online (VNPay/MoMo), chọn tỉnh/phường khi giao hàng, gửi email xác nhận đơn, quên mật khẩu qua email, đưa web lên hosting, dùng Migration để quản lý thay đổi database.

---

## 13. Từ điển thuật ngữ

| Thuật ngữ | Giải thích dễ hiểu |
|---|---|
| **Request / Response** | Yêu cầu trình duyệt gửi lên / kết quả server trả về |
| **Action** | Một hàm public trong controller, ứng với một URL |
| **Routing** | Quy tắc ghép URL → controller/action |
| **Model Binding** | ASP.NET tự lấy dữ liệu từ URL/form đổ vào tham số hàm hoặc lớp Input |
| **ModelState** | Kết quả kiểm tra hợp lệ của dữ liệu vừa binding |
| **ViewModel** | Lớp gom đủ dữ liệu cho một trang (vd `ShopIndexViewModel` gồm sản phẩm + danh mục + bộ lọc + phân trang) |
| **Entity** | Lớp ứng với một bảng trong database |
| **ORM** | Công cụ ánh xạ đối tượng ↔ bảng (EF Core) |
| **DbContext** | Đối tượng đại diện cho database trong code |
| **DbSet** | Đại diện một bảng (`db.Products`) |
| **LINQ** | Cú pháp truy vấn trong C# (`Where`, `OrderBy`, `Select`, `GroupBy`…) |
| **Lambda** `p => p.Price > 0` | Hàm viết gọn: "với mỗi p, trả về điều kiện p.Price > 0" |
| **Navigation property** | Thuộc tính đi sang đối tượng liên quan (`product.Category`) |
| **Fluent API** | Cấu hình model bằng code trong `OnModelCreating` (`HasKey`, `ToTable`…) |
| **Data Annotations** | Cấu hình/kiểm tra bằng thuộc tính `[Required]`, `[Range]`… |
| **Dependency Injection (DI)** | Framework tự tạo và "tiêm" đối tượng cần dùng vào class |
| **Middleware / Pipeline** | Chuỗi các bước xử lý mỗi request (`UseRouting`, `UseAuthentication`…) |
| **Session** | Bộ nhớ tạm phía server riêng cho từng người dùng (giữ giỏ hàng) |
| **Cookie** | Mẩu dữ liệu trình duyệt giữ và gửi kèm mỗi request (giữ trạng thái đăng nhập) |
| **Authentication** | Xác thực: "bạn là ai?" |
| **Authorization** | Phân quyền: "bạn được làm gì?" |
| **Identity** | Thư viện tài khoản của ASP.NET Core |
| **Hash (băm)** | Biến mật khẩu thành chuỗi không đảo ngược được |
| **CSRF / Anti-forgery token** | Tấn công giả mạo form / mã bí mật trong form để chống |
| **XSS** | Chèn mã JavaScript độc vào trang |
| **SQL Injection** | Chèn câu lệnh SQL độc qua ô nhập |
| **Transaction** | Nhóm thao tác "được ăn cả, ngã về không" |
| **Rollback / Commit** | Hủy bỏ / xác nhận transaction |
| **Concurrency** | Nhiều người thao tác cùng lúc trên cùng dữ liệu |
| **PRG (Post/Redirect/Get)** | Sau POST thì redirect sang GET để tránh gửi lại form |
| **Seed data** | Dữ liệu mẫu nạp sẵn |
| **GUID** | Mã ngẫu nhiên 32 ký tự, gần như không bao giờ trùng |
| **UTC** | Giờ quốc tế; giờ Việt Nam = UTC + 7 |
| **Razor** | Cú pháp HTML + C# trong file `.cshtml` |
| **Tag Helper** | Thuộc tính `asp-...` giúp sinh HTML/đường dẫn |
| **Layout** | Khung trang dùng chung |
| **Partial view** | Mảnh giao diện tái sử dụng (`_OrderReviews.cshtml`) |

---

## 14. Cách chạy và demo

**Chạy:**
1. Mở SQL Server (SQLEXPRESS phải đang chạy).
2. Mở terminal ở thư mục dự án → gõ `dotnet run`.
3. Mở địa chỉ `https://localhost:xxxx` in ra trong terminal.

**Tài khoản admin:** `admin@mocviet.local` / `MocViet@2026`

**Kịch bản demo gợi ý (khoảng 5 phút):**
1. Trang chủ → lọc theo nhóm "Gốm sứ", sắp xếp giá tăng dần, sang trang 2.
2. Xem chi tiết 1 sản phẩm → thêm vào giỏ.
3. Giỏ hàng → sửa số lượng → Đặt hàng → bị bắt đăng nhập → **Đăng ký** tài khoản mới → điền thông tin → đặt hàng thành công.
4. Mở SSMS → `SELECT * FROM DON_HANG` → thấy đơn vừa đặt; `SELECT TenSP, SoLuongTon FROM SAN_PHAM` → thấy tồn kho đã giảm.
5. Đăng xuất → đăng nhập **admin** → Quản trị → bảng điều khiển → xử lý đơn: chuyển "Đang chuẩn bị" → "Đang giao" → "Đã giao".
6. Đăng nhập lại tài khoản khách → vào đơn → **viết đánh giá** → về trang sản phẩm thấy đánh giá.
7. Admin → Thống kê → xem doanh thu và top sản phẩm.
8. Admin → thêm sản phẩm mới có ảnh → ra trang chủ thấy sản phẩm.

**Câu SQL hay dùng khi cô bảo mở database:**
```sql
USE ThuCongMyNghe;
SELECT * FROM SAN_PHAM;
SELECT * FROM DON_HANG ORDER BY NgayDat DESC;
SELECT dh.MaTraCuu, nd.HoTen, dh.TongTien, dh.TrangThaiDH
FROM DON_HANG dh JOIN NGUOI_DUNG nd ON dh.MaND = nd.MaND;
SELECT ct.TenSP, ct.SoLuong, ct.DonGia FROM CHI_TIET_DON_HANG ct WHERE ct.MaDH = 1;
SELECT nd.Email, vt.TenVaiTro FROM NGUOI_DUNG nd
JOIN NGUOI_DUNG_VAI_TRO x ON x.MaND = nd.MaND JOIN VAI_TRO vt ON vt.MaVaiTro = x.MaVaiTro;
```

> **Mẹo khi bị hỏi câu không biết:** đừng im lặng. Nói "Phần này em dùng [tên thư viện] hỗ trợ, cụ thể là…" rồi mở đúng file code ra chỉ. Cô thường đánh giá cao việc em **biết code của mình nằm ở đâu và chạy theo luồng nào**.

Chúc bạn bảo vệ tốt! 🍀

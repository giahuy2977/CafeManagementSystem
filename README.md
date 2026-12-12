# CafeManagementSystem (WPF Desktop)

Ứng dụng desktop Windows quản lý quán cà phê gồm **2 phân hệ tách biệt (Nhân viên – `Staff` & Chủ quán – `Owner`)**, hỗ trợ bán hàng tại quầy (POS), quản lý thực đơn & giá vốn, tra cứu hóa đơn, chấm công, quản lý nhân sự, phân ca làm việc và báo cáo tổng quan kinh doanh. Hệ thống được xây dựng bằng C#, WPF (`.NET 10.0`) theo kiến trúc MVVM và truy xuất cơ sở dữ liệu qua ADO.NET thuần với Microsoft SQL Server.

Repository này dành cho các thành viên trong nhóm clone mã nguồn, mở bằng Visual Studio, cấu hình cơ sở dữ liệu và chạy ứng dụng.

---

## 1. Công nghệ sử dụng

- **Ngôn ngữ:** C# (.NET 10.0 — `net10.0-windows`)
- **Nền tảng giao diện:** Windows Presentation Foundation (WPF), XAML
- **Mô hình kiến trúc:** MVVM (Model – View – ViewModel) kết hợp tầng Service và DAO (tách riêng luồng vận hành `StaffMainWindow` và `OwnerMainWindow`)
- **Truy xuất dữ liệu:** ADO.NET thuần qua `Microsoft.Data.SqlClient` (`SqlConnection`, `SqlCommand`, `SqlParameter`, `SqlDataReader`, `SqlTransaction`) — *Không sử dụng Entity Framework, Dapper hoặc ORM khác*
- **Hệ quản trị CSDL:** Microsoft SQL Server (2016+)
- **Công cụ quản lý CSDL:** SQL Server Management Studio (SSMS)

> **Lưu ý:** Đây là ứng dụng desktop chạy trực tiếp trên Windows và kết nối trực tiếp với SQL Server qua ADO.NET. Để các chức năng bán hàng, gọi món, thực đơn, hóa đơn, chấm công, nhân sự, phân ca và báo cáo tổng quan hoạt động, dịch vụ SQL Server trên máy phải đang chạy và cơ sở dữ liệu `CafeManagementDB` phải được khởi tạo trước.

---

## 2. Yêu cầu trước khi chạy

Cài đặt trên máy tính (hệ điều hành Windows 10/11):

1. **Git for Windows** để clone và quản lý mã nguồn.
2. **Visual Studio** (phiên bản hỗ trợ .NET 10, có workload **.NET Desktop Development** bao gồm WPF và C#) hoặc sử dụng trực tiếp **.NET CLI**.
3. **.NET 10.0 SDK** (`net10.0-windows`) khớp với cấu hình trong `CafeManagementSystem.csproj`.
4. **Microsoft SQL Server** (bản Developer hoặc Express, ví dụ `MSSQLSERVER` hoặc `SQLEXPRESS`) đang chạy dịch vụ (`SQL Server Services` ở trạng thái Running).
5. **SQL Server Management Studio (SSMS)** để chạy script tạo bảng và kiểm tra dữ liệu.

---

## 3. Clone repository

Mở Terminal hoặc PowerShell tại thư mục bạn muốn lưu dự án trên máy tính, sau đó chạy:

```powershell
git clone https://github.com/giahuy2977/CafeManagementSystem.git
cd CafeManagementSystem
git checkout develop
```

Nếu repository đã có sẵn trên máy, luôn cập nhật code mới nhất trước khi làm việc bằng lệnh:

```powershell
git pull origin develop
```

---

## 4. Khởi tạo Cơ sở dữ liệu (Database Setup)

Trước khi chạy ứng dụng, cơ sở dữ liệu bắt buộc phải được tạo sẵn:

1. Mở **SQL Server Management Studio (SSMS)**.
2. Kết nối tới SQL Server trên máy cục bộ của bạn (ví dụ Server name: `localhost`, `.\SQLEXPRESS` hoặc `(local)` bằng chế độ **Windows Authentication**).
3. Trong SSMS, vào **File → Open → File...** và chọn file script nằm trong thư mục project:
   ```text
   CafeManagementSystem/Data/CafeManagementDb.sql
   ```
4. Nhấn **Execute (F5)** để thực thi script.
5. Kiểm tra kết quả: Database `CafeManagementDB` được tạo thành công cùng **8 bảng chuẩn hóa** (`Account`, `Category`, `Product`, `CoffeeTable`, `Orders`, `OrderDetail`, `WorkShift`, `Attendance`), **4 Index tối ưu truy vấn** (`UX_Attendance_OpenPerAccount`, `IX_Orders_PaidAt`, `IX_Attendance_Account_CheckIn`, `IX_WorkShift_Account_Date`) và đầy đủ dữ liệu mẫu (**Seed Data** gồm 4 tài khoản, 4 danh mục, 11 món có giá bán & giá vốn, 12 bàn, hóa đơn mẫu, lịch phân ca và chấm công mẫu).

*(Script viết theo chuẩn an toàn có kiểm tra tồn tại `IF NOT EXISTS` và bật sẵn `SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON;`, có thể chạy trực tiếp bằng SSMS hoặc `sqlcmd -I`).*

---

## 5. Mở project bằng Visual Studio

1. Mở Visual Studio.
2. Chọn **Open a project or solution**.
3. Điều hướng tới thư mục gốc vừa clone và chọn file solution:
   ```text
   CafeManagementSystem.slnx
   ```
4. Chờ Visual Studio tải solution, khôi phục gói `Microsoft.Data.SqlClient` và nạp các thành phần trong **Solution Explorer**.
5. Kiểm tra thanh trạng thái góc dưới bên phải để đảm bảo đang đứng đúng nhánh Git làm việc.

> **Lưu ý:** Không mở lẻ từng file `.cs` hay `.xaml`. Hãy mở toàn bộ file Solution (`CafeManagementSystem.slnx`) để Visual Studio quản lý đầy đủ cấu trúc dự án và tài nguyên XAML.

---

## 6. Cấu hình chuỗi kết nối Database (Connection String)

Ứng dụng quản lý kết nối tập trung tại một lớp Singleton duy nhất theo đúng kiến trúc.

Mở file:
```text
CafeManagementSystem/Data/DatabaseConnection.cs
```

Kiểm tra thuộc tính `ConnectionString` và đảm bảo tên Server khớp với máy tính cá nhân của bạn:

```csharp
public string ConnectionString { get; set; } =
    "Server=localhost;Database=CafeManagementDB;Trusted_Connection=True;TrustServerCertificate=True;";
```

### Bảng cấu hình tên Server thường gặp:

| Môi trường máy cá nhân | Cấu hình Server tham khảo |
|---|---|
| Dùng bản SQL Server Developer / Local mặc định | `Server=localhost;Database=CafeManagementDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| Dùng bản SQL Server Express mặc định | `Server=.\SQLEXPRESS;Database=CafeManagementDB;Trusted_Connection=True;TrustServerCertificate=True;` |
| Máy dùng tên máy tính cụ thể | `Server=TEN_MAY_TINH\SQLEXPRESS;Database=CafeManagementDB;Trusted_Connection=True;TrustServerCertificate=True;` |

*(Nếu SQL Server của bạn yêu cầu tài khoản `sa` thay vì Windows Authentication, bạn có thể điều chỉnh chuỗi kết nối cục bộ thành `User Id=sa;Password=your_password;`, nhưng **tuyệt đối không commit mật khẩu cá nhân lên GitHub**).*

---

## 7. Build và chạy ứng dụng

### Cách 1: Chạy trực tiếp từ Visual Studio (Khuyên dùng)
1. Trên thanh công cụ phía trên, đảm bảo cấu hình chạy là **Debug** và **Any CPU** (hoặc `x64`).
2. Nhấn nút **Start ▶ (F5)** hoặc **Start Without Debugging (Ctrl + F5)**.
3. Ứng dụng sẽ biên dịch và mở cửa sổ đăng nhập (`LoginWindow`).

### Cách 2: Build và chạy bằng Terminal (Developer PowerShell / Command Prompt)
Mở PowerShell tại thư mục gốc chứa file `CafeManagementSystem.slnx`:

```powershell
dotnet build CafeManagementSystem/CafeManagementSystem.csproj
```

Nếu build thành công, kết quả sẽ hiển thị:
```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Chạy nhanh từ Terminal:
```powershell
dotnet run --project CafeManagementSystem/CafeManagementSystem.csproj
```

File thực thi `.exe` của ứng dụng sẽ nằm tại:
```text
CafeManagementSystem/bin/Debug/net10.0-windows/CafeManagementSystem.exe
```

---

## 8. Tài khoản đăng nhập kiểm thử

Dữ liệu mẫu (`Seed Data`) trong `CafeManagementDb.sql` đã tạo sẵn **4 tài khoản** thuộc 2 vai trò (`Owner` và `Staff`), tất cả dùng chung mật khẩu mặc định **`123456`** (lưu dạng băm SHA-256). Trên màn hình `LoginWindow`, người dùng có thể đăng nhập bằng **Username hoặc Email**, đồng thời cần **chọn đúng tab phân hệ** (**Quản lý** cho `Owner`, **Nhân viên** cho `Staff`):

| Tài khoản (Username) | Email đăng nhập | Mật khẩu | Vai trò (Role) | Tab đăng nhập | Quyền hạn trong hệ thống |
|---|---|---|---|---|---|
| `owner` | `owner@cafepos.vn` | `123456` | **Owner** (Chủ quán) | **Quản lý** | Mở `OwnerMainWindow`: Tổng quan Dashboard (Doanh thu thuần, Lợi nhuận ước tính, Top món, Nhân sự trực ca), Quản lý Thực đơn (CRUD + Giá vốn + Xóa mềm), Tra cứu Hóa đơn, Quản lý Nhân sự (Hồ sơ, Lương/giờ, Khóa/Mở), Phân ca & Đối soát Chấm công/Tiền lương, Cài đặt hệ thống |
| `staff` | `staff@cafepos.vn` | `123456` | **Staff** (Thu ngân) | **Nhân viên** | Mở `StaffMainWindow`: Bán hàng tại quầy (POS, gọi món, giảm giá, thanh toán `SqlTransaction`), Xem Thực đơn (chỉ đọc, ẩn Giá vốn), Tra cứu Hóa đơn, Chấm công Check-in/Check-out cá nhân, Cài đặt |
| `phache` | `phache@cafepos.vn` | `123456` | **Staff** (Pha chế) | **Nhân viên** | Toàn bộ chức năng của phân hệ Nhân viên (`StaffMainWindow`), lương mẫu `30.000đ/h` |
| `phucvu` | `phucvu@cafepos.vn` | `123456` | **Staff** (Phục vụ) | **Nhân viên** | Toàn bộ chức năng của phân hệ Nhân viên (`StaffMainWindow`), lương mẫu `25.000đ/h` |

---

## 9. Những file và thư mục không cần commit thủ công (.gitignore)

Repository đã cấu hình file `.gitignore` chuẩn cho Visual Studio / .NET. Các thư mục và file sau sẽ được Git tự động bỏ qua và tự sinh lại khi build trên từng máy:

- `bin/`, `obj/`: Thư mục chứa file nhị phân, `.dll`, `.exe` sinh ra khi biên dịch.
- `.vs/`: Cấu hình môi trường cá nhân của Visual Studio.
- `*.user`, `*.suo`: Thiết lập cửa sổ, breakpoint cá nhân.
- Các file log, file tạm của Windows.

> **Hành vi bình thường:** Không copy thư mục `bin/` hay `obj/` sang máy của thành viên khác. Khi clone code mới về, Visual Studio / `dotnet build` sẽ tự động sinh lại khi biên dịch.

---

## 10. Một số lỗi thường gặp và cách xử lý

### Lỗi 1: Build thất bại ngay khi vừa clone về
- Kiểm tra phiên bản .NET SDK trên máy bằng lệnh `dotnet --version`. Đảm bảo đã cài đặt **.NET 10.0 SDK** khớp với `<TargetFramework>net10.0-windows</TargetFramework>`.
- Kiểm tra xem Visual Studio đã cài workload **.NET Desktop Development** chưa (mở *Visual Studio Installer → Modify* để kiểm tra).
- Đọc lỗi đầu tiên trong cửa sổ **Error List** (`Ctrl + \ , E`).

### Lỗi 2: Không kết nối được Database (SqlException / Network-related error)
- **Dịch vụ chưa chạy:** Mở `Services` (bấm phím Windows, gõ `services.msc`), tìm dịch vụ **SQL Server (MSSQLSERVER)** hoặc **SQL Server (SQLEXPRESS)** và bấm **Start**.
- **Sai tên Server:** Kiểm tra lại thuộc tính `Server=...` trong file `CafeManagementSystem/Data/DatabaseConnection.cs`. Mở SSMS xem tên Server bạn dùng để đăng nhập hàng ngày là gì thì sao chép y hệt vào file C#.
- **Chưa tạo Database:** Đảm bảo đã chạy file `CafeManagementSystem/Data/CafeManagementDb.sql` trên SSMS để tạo database `CafeManagementDB` (nếu chạy bằng dòng lệnh `sqlcmd`, truyền thêm cờ `-I` để bật `QUOTED_IDENTIFIER` cho filtered index).
- **Lỗi chứng chỉ (Certificate):** Đảm bảo chuỗi kết nối có `TrustServerCertificate=True;`.

### Lỗi 3: Không đăng nhập được dù nhập đúng tài khoản mẫu
- Kiểm tra xem bạn đã chọn đúng nút phân hệ trên `LoginWindow` chưa: tài khoản `owner` phải chọn tab **Quản lý**, còn `staff` / `phache` / `phucvu` phải chọn tab **Nhân viên**.
- Kiểm tra lại tài khoản có đang bị khóa (`IsActive = 0`) trong bảng `dbo.Account` hay không.

### Lỗi 4: Ứng dụng mở lên bị lỗi hiển thị Style / Báo thiếu Resource
- Mở file `CafeManagementSystem/App.xaml` và kiểm tra 2 dòng nhúng từ điển tài nguyên màu sắc và style:
  ```xml
  <ResourceDictionary Source="Resources/Colors.xaml" />
  <ResourceDictionary Source="Resources/MainStyles.xaml" />
  ```
- Đảm bảo 2 file này tồn tại đúng vị trí trong thư mục `CafeManagementSystem/Resources/`.

---

## 11. Quy trình làm việc nhóm qua Git

Nhánh tích hợp chính của nhóm là **`develop`**. Trước khi bắt đầu code tính năng mới:
```powershell
git checkout develop
git pull origin develop
```

Tạo hoặc chuyển sang nhánh cá nhân / nhánh tính năng (không code trực tiếp bừa bãi trên nhánh chính):
```powershell
git checkout -b feature/ten-tinh-nang
```
*(Hoặc làm việc trên các nhánh cá nhân của nhóm như `dev_huy`, `dev_khanh`, `dev_syhuy` rồi tạo PR gộp về `develop`).*

Sau khi sửa và kiểm tra chạy thử (`Build 0 Error, 0 Warning`):
```powershell
git status
git add .
git commit -m "Mô tả ngắn gọn công việc đã hoàn thành"
git push -u origin <ten-nhanh>
```

Tạo **Pull Request (PR)** trên GitHub để review và gộp vào nhánh `develop`. Tuyệt đối không commit file cấu hình máy cá nhân hoặc thông tin mật khẩu nhạy cảm.

---

## Trạng thái hiện tại

Toàn bộ mã nguồn của cả **2 phân hệ (`Staff` và `Owner`)** với đầy đủ **13 màn hình** (3 `Window`, 8 `UserControl`, 2 `Dialog`), 10 `Service`, 10 `DAO`, 14 `ViewModel` và cơ sở dữ liệu **8 bảng SQL Server** đã được hoàn thiện, tích hợp đồng bộ và tinh chỉnh giao diện Flat Design (đồng bộ `ComboBox` bo tròn, thanh cuộn mảnh phẳng chống che nội dung khi thu nhỏ cửa sổ về `1024×560`, tùy biến màu nhấn & cỡ chữ động).

Dự án đạt kết quả **Build succeeded (0 Error, 0 Warning)** và kiểm thử runtime **0 lỗi DataBinding** trên toàn bộ các màn hình. Các thành viên clone nhánh `develop` về chỉ cần chạy script `CafeManagementSystem/Data/CafeManagementDb.sql` trên SSMS và kiểm tra tên Server trong `CafeManagementSystem/Data/DatabaseConnection.cs` là có thể chạy đầy đủ hệ thống ngay.

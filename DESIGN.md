# 🎨 DESIGN.md — Quy Chuẩn Thiết Kế Giao Diện & Quy Tắc Đặt Tên (WPF / MVVM / C#)

Tài liệu này là quy chuẩn dùng chung bắt buộc cho cả 3 thành viên trong nhóm thực hiện đồ án **Cafe Management System** (gồm 2 phân hệ **Nhân viên – `Staff`** và **Chủ quán – `Owner`**). Mọi màn hình (`Window`, `UserControl`, `Dialog`) và mã nguồn C# / XAML / SQL phải tuân thủ đồng nhất các quy định dưới đây.

## 1. Quy Tắc Thiết Kế Chung (Bắt Buộc)

| # | Quy tắc thiết kế |
| :--- | :--- |
| **1** | **Flat Design (Thiết kế phẳng)**: Không dùng gradient, không đổ bóng (`DropShadowEffect`), không hiệu ứng nổi 3D. Phân tách các khu vực bằng màu nền và đường viền mảnh `1px`. |
| **2** | **Tông màu đất trầm**: Tuyệt đối không dùng màu neon hoặc màu bão hòa cao. Chỉ sử dụng các mã màu đã khai báo trong `Resources/Colors.xaml`. |
| **3** | **Độ tương phản chữ**: Chữ nội dung phải đạt độ tương phản $\ge 4.5:1$ so với màu nền. Các màu trang trí không được dùng cho chữ nhỏ. |
| **4** | **Đồng bộ kích thước & responsive**: Sử dụng cùng một bộ font chữ, độ bo góc (`CornerRadius`), khoảng cách (`Margin`/`Padding`), thanh cuộn mảnh phẳng (`ScrollBar`) và bộ icon ở tất cả **13 màn hình** (3 `Window`, 8 `UserControl`, 2 `Dialog`), hiển thị gọn gàng không che khuất nội dung kể cả khi thu nhỏ cửa sổ về kích thước tối thiểu `1024×560`. |
| **5** | **Nhãn trạng thái rõ ràng**: Màu sắc không là cách duy nhất để phân biệt trạng thái — luôn hiển thị kèm nhãn chữ (ví dụ: `Bàn trống (Available)`, `Đang phục vụ (Occupied)`, `Đã thanh toán`, `Đang trong ca`, `Đang hoạt động` / `Đã khóa`). |
| **6** | **Định dạng hiển thị chuẩn**: Tiền tệ định dạng `87.000đ` (`StringFormat={}{0:N0}đ`); Thời gian định dạng `14:32 - 07/11/2026` (`HH:mm - dd/MM/yyyy`); Giờ công định dạng `8.00 giờ` (`{0:N2} giờ`). |

## 2. Bảng Màu Chuẩn Quán Cafe (`Resources/Colors.xaml`)

### 2.1. Bảng màu giao diện chính (Tông Espresso & Linen)

| Vai trò hiển thị | Tên Resource (`x:Key`) | Mã Hex | Ghi chú sử dụng |
| :--- | :--- | :--- | :--- |
| **Sidebar / Nút chính** | `PrimaryBrush` *(DynamicResource)* | `#4A2E1F` | Nâu Espresso đậm — Dùng cho thanh Sidebar trái, Header Dialog, Nút chính (chữ trắng `#FFFFFF`). Hỗ trợ đổi màu nhấn trực tiếp từ `SettingsView` (`#4A2E1F`, `#7A4B2F`, `#8B5E3C`). |
| **Hover / Nhấn đậm** | `PrimaryDarkBrush` *(DynamicResource)* | `#33201A` | Dark Roast — Màu khi di chuột (`IsMouseOver`) lên nút chính hoặc mục Sidebar, tự động đồng bộ theo màu nhấn đã chọn. |
| **Nút phụ / Đang chọn** | `SecondaryBrush` | `#7A4B2F` | Nâu Walnut — Dùng cho mục Sidebar đang chọn, viền focus mở danh sách `ComboBox`, trạng thái kéo `ScrollBar`. |
| **Điểm nhấn / Hành động** | `AccentBrush` | `#8B5E3C` | Light Brown — Dùng cho nút đăng nhập/thanh toán (`LoginActionButtonStyle`), viền focus ô nhập liệu và hover `ScrollBar`. |
| **Nền tối phụ (Dialog)** | `SecondaryDarkBackground` | `#4E342E` | Dark Brown — Dùng cho thanh tiêu đề tối của `InvoiceDetailDialog`. |
| **Nền tổng thể vùng phải** | `AppBackgroundBrush` | `#F1EAE3` | Nền Linen sáng — Màu nền của vùng nội dung chính bên phải Sidebar. |
| **Nền Card / Panel** | `SurfaceCardBrush` | `#FFFFFF` | Trắng tinh — Nền của `TablePanel`, `MenuPanel`, `OrderPanel`, `DataGrid`, `ComboBox` và Inline Form. |
| **Nền phụ / Dòng xen kẽ** | `SurfaceAltBrush` | `#F6F3EF` | Nền Paper — Dùng cho dòng xen kẽ trong bảng, ô nhập đang bị khóa (`IsEnabled=False`), hover mục `ComboBoxItem` và chân hộp thoại. |
| **Đường viền / Kẻ bảng** | `BorderBrushDefault` | `#D8C9BB` | Mocha Line — Viền `1px` bao quanh Card, `TextBox`, `ComboBox`, `DatePicker`, `DataGrid` và màu mặc định của thumb `ScrollBar`. |
| **Nền Badge / Hàng chọn** | `TintBrush` | `#E6D6C6` | Cocoa Tint — Nền khi chọn dòng `DataGrid`, mục đang chọn của `ComboBoxItem`, hover nút phụ hoặc nhãn phân loại. |
| **Chữ nội dung chính** | `TextPrimaryBrush` | `#2B1B14` | Bean Ink — Màu chữ tiêu đề, tên món, số tiền, giá trị nhập liệu. |
| **Chữ chú thích phụ** | `TextSecondaryBrush` | `#6F5A4C` | Muted Brown — Màu chữ nhãn phụ, thời gian, biểu tượng lịch/mũi tên và gợi ý. |
| **Chữ trên nền tối** | `TextOnDarkBrush` | `#FFFFFF` | Trắng — Dùng cho chữ trên nền Sidebar, thẻ bàn và nút chính. |

### 2.2. Bảng màu trạng thái nghiệp vụ & biểu tượng (Chữ đậm trên nền nhạt)

| Trạng thái nghiệp vụ | Resource Chữ (`Foreground`) | Resource Nền (`Background`) | Áp dụng cho |
| :--- | :--- | :--- | :--- |
| **Thành công / Khả dụng** | `StatusOkBrush` (`#2F5D3A`) | `StatusOkBgBrush` (`#DDEBDD`) | Hóa đơn `Completed`, Sản phẩm `Available`, Ca `Completed`, Tài khoản `IsActive`, Check-in thành công. |
| **Chờ xử lý / Cảnh báo** | `StatusWarnBrush` (`#7A4A0C`) | `StatusWarnBgBrush` (`#F5E3C8`) | Đơn hàng `Pending`, Nhân viên chưa check-in / đang trong ca, thông báo chỉ đọc (Staff). |
| **Thông tin / Đã phân công** | `StatusInfoBrush` (`#33506B`) | `StatusInfoBgBrush` (`#DCE6EE`) | Ca làm việc `Scheduled`, trạng thái đã tan ca hoặc nhãn thông tin bổ sung. |
| **Lỗi / Đã hủy / Xóa** | `StatusErrBrush` (`#8F2C22`) | `StatusErrBgBrush` (`#F3DAD5`) / hover `StatusErrHoverBgBrush` (`#E7C2BA`) | Đơn `Cancelled`, Món `Tạm hết`, Ca `Absent`, Tài khoản bị khóa, Nút Xóa/Hủy/Đăng xuất, thông báo lỗi & viền validation. |
| **Thẻ Bàn Trống (`Available`)** | `TextOnDarkBrush` (`#FFFFFF`) | `TableAvailableBrush` (`#2F5D3A`) | Thẻ bàn trống trên `TablePanel` của `SalesView` (kèm chữ `Bàn trống`). |
| **Thẻ Bàn Có Khách (`Occupied`)** | `TextOnDarkBrush` (`#FFFFFF`) | `TableOccupiedBrush` (`#1A1A1A`) | Thẻ bàn đang phục vụ trên `TablePanel` của `SalesView` (kèm chữ `Có khách`). |
| **Badge chi tiết hóa đơn** | `TextCompleteBrush` (`#FFFFFF`) / `TextPendingBrush` (`#92400E`) / `TextCancelledBrush` (`#991B1B`) | `BgCompleteBrush` (`#2F5D3A`) / `BgPendingBrush` (`#FEF3C7`) / `BgCancelledBrush` (`#FEE2E2`) | Bộ style `OrderStatusBadgeBorderStyle` & `OrderStatusBadgeTextStyle` trên `InvoiceDetailDialog`. |
| **Điểm nhấn biểu tượng / Viền chọn** | `IconPrimaryBrush` (`#33201A`) | `IconSecondaryBrush` (`#FFDAA520`) | Viền vàng nhấn thẻ bàn đang chọn trên `SalesView` và bộ icon KPI trên `OwnerDashboardView`. |

## 3. Quy Chuẩn Font Chữ, Bo Góc, Khoảng Cách, Thanh Cuộn & Icon

* **Font chữ (`FontFamily`)**: Sử dụng `"Be Vietnam Pro, Segoe UI"` (ưu tiên `Be Vietnam Pro`, tự động dùng `Segoe UI` có sẵn trên mọi máy Windows nếu máy chưa cài font).
  * Cỡ chữ cơ bản động (`AppBaseFontSize` — `{DynamicResource AppBaseFontSize}`): mặc định `14`, cho phép người dùng đổi trực tiếp giữa `12pt` (Nhỏ), `14pt` (Mặc định) và `16pt` (Lớn) tại `SettingsView`.
  * Tiêu đề màn hình (View Header): `FontSize="20"` – `22`, `FontWeight="Bold"`.
  * Tiêu đề khu vực / Card Header / Tổng tiền: `FontSize="16"`, `FontWeight="SemiBold"` hoặc `Bold`.
  * Nội dung chính / Tên món / Dòng bảng / Nút bấm: `FontSize="{DynamicResource AppBaseFontSize}"` (mặc định `14`), nút bấm dùng `SemiBold`.
  * Chữ phụ / Nhãn chú thích / Thời gian: `FontSize="12"`, `Foreground="{StaticResource TextSecondaryBrush}"`.
* **Độ bo góc (`CornerRadius`)**:
  * Khung Card / Panel lớn (`FlatCardBorderStyle`) & Thẻ bàn / Thẻ món: `CornerRadius="10"`.
  * Nút bấm (`PrimaryButtonStyle`, `SecondaryButtonStyle`, `DangerButtonStyle`, `LoginActionButtonStyle`, `SidebarNavButtonStyle`), Ô nhập (`FlatTextBoxStyle`, `SharedFlatComboBoxStyle` & khung dropdown `PART_Popup`, `ModernDatePicker`, khung `PasswordBox`) và khung bảng lồng trong Card/Dialog: `CornerRadius="8"`.
  * Nhãn trạng thái (`Badge`), dòng chọn `ComboBoxItem` (`SharedFlatComboBoxItemStyle`) và nút tăng/giảm số lượng (`QtyStepperButtonStyle`): `CornerRadius="6"`.
  * Thanh trượt cuộn (`ScrollBar` thumb): `CornerRadius="3"`.
* **Khoảng cách (`Margin` & `Padding` theo hệ lưới 4px) & Khả năng thu nhỏ**:
  * Ưu tiên dùng các giá trị là bội số của `4`: `4`, `8`, `12`, `16`, `20`, `24`.
  * Kích thước cửa sổ chính (`StaffMainWindow`, `OwnerMainWindow`): mặc định `1280×740`, tối thiểu `MinWidth="1024"`, `MinHeight="560"`; chiều rộng Sidebar cố định `220px`.
  * Lề ngoài của mỗi View (`UserControl`): `Margin="16"`; khoảng cách giữa các Panel cạnh nhau: `16px`; padding bên trong Card/Panel: `Padding="16"`.
  * Chiều cao chuẩn của `Button`: `Height="38"` hoặc `Height="40"`; chiều cao chuẩn của `TextBox`, `ComboBox`, `DatePicker`: `Height="36"` hoặc `Height="38"`.
* **Thanh cuộn phẳng mảnh (`ScrollBar` & `ScrollViewer`)**:
  * Áp dụng implicit `<Style TargetType="ScrollBar">` trong `Resources/MainStyles.xaml` cho toàn ứng dụng (`ScrollViewer`, `DataGrid`, danh sách thả xuống của `ComboBox`): kích thước `10px` (thumb bo tròn rộng `6px` kèm rãnh hở `3px`, bỏ hoàn toàn 2 nút mũi tên mặc định của Windows, đổi màu `BorderBrushDefault` → `AccentBrush` khi hover → `SecondaryBrush` khi kéo).
  * Mọi `ScrollViewer` hiển thị nội dung dạng form hoặc lưới thẻ đều đặt `HorizontalScrollBarVisibility="Disabled"` và có khoảng đệm phải (`Padding="0,0,8,0"` hoặc `0,0,10,0`, riêng Sidebar `0,0,4,0`) để thanh cuộn luôn tách thoáng và không che mất nút/ô nhập khi thu nhỏ cửa sổ.
* **Biểu tượng (`Icon`)**:
  * Sử dụng đồng nhất font icon có sẵn của Windows **`Segoe MDL2 Assets`** (và bộ `StreamGeometry` nét phẳng trong `MainStyles.xaml` cho các thẻ KPI của `OwnerDashboardView`):
    * Bán hàng / Bàn (`POS`): `&#xE80A;` / Giỏ hàng: `&#xE7BF;` | Thực đơn (`Menu`): `&#xEC32;` / `&#xE8FD;` | Hóa đơn (`Invoices`): `&#xE8A1;`
    * Tổng quan (`Dashboard`): `&#xE9D2;` | Nhân sự (`Staff`): `&#xE77B;` | Phân ca (`Shifts`): `&#xE823;` | Chấm công (`Attendance`): `&#xE8F7;`
    * Cài đặt (`Settings`): `&#xE713;` | Đăng xuất (`Logout`): `&#xF3B1;` | Tìm kiếm (`Search`): `&#xE721;` | Làm mới (`Refresh`): `&#xE72C;`
    * Thêm (`+`): `&#xE710;` | Lưu (`Save`): `&#xE74E;` | Xóa (`Delete`): `&#xE74D;` | Lịch (`DatePicker`): `&#xE787;` | Mũi tên `ComboBox`: `&#xE70D;` / `&#xE70E;`

## 4. Quy Tắc Đặt Tên Thống Nhất (Naming Conventions)

Để code của cả 3 thành viên ghép lại đồng bộ như một hệ thống hoàn chỉnh, toàn bộ dự án tuân thủ quy ước đặt tên C# / WPF / SQL Server dưới đây:

### 4.1. Đặt tên File và Class theo từng tầng

| Tầng (Thư mục) | Quy tắc đặt tên | Các file thực tế trong dự án | Ví dụ SAI (Không dùng) |
| :--- | :--- | :--- | :--- |
| **`Views/Windows/`** | `PascalCase` + hậu tố `Window` | `LoginWindow.xaml`, `StaffMainWindow.xaml`, `OwnerMainWindow.xaml` | `frmLogin.xaml`, `Main.xaml` |
| **`Views/UserControls/`** | `PascalCase` + hậu tố `View` | `SalesView.xaml`, `MenuView.xaml`, `InvoiceView.xaml`, `AttendanceView.xaml`, `SettingsView.xaml`, `OwnerDashboardView.xaml`, `StaffManagementView.xaml`, `ShiftManagementView.xaml` | `ucSales.xaml`, `MenuPage.xaml`, `SalesScreen.xaml` |
| **`Views/Dialogs/`** | `PascalCase` + hậu tố `Dialog` | `PaymentDialog.xaml`, `InvoiceDetailDialog.xaml` | `PopupPayment.xaml`, `DetailWindow.xaml` |
| **`ViewModels/`** | Tên View/Chức năng + hậu tố `ViewModel` | `BaseViewModel.cs`, `LoginViewModel.cs`, `StaffMainViewModel.cs`, `OwnerMainViewModel.cs`, `SalesViewModel.cs`, `MenuViewModel.cs`, `InvoiceViewModel.cs`, `InvoiceDetailViewModel.cs`, `PaymentViewModel.cs`, `AttendanceViewModel.cs`, `SettingsViewModel.cs`, `OwnerDashboardViewModel.cs`, `StaffManagementViewModel.cs`, `ShiftManagementViewModel.cs` | `SalesVM.cs`, `VM_Menu.cs` |
| **`Services/`** | Tên thực thể/nghiệp vụ + hậu tố `Service` | `AuthenticationService.cs`, `NavigationService.cs`, `OrderService.cs`, `ProductService.cs`, `CategoryService.cs`, `CoffeeTableService.cs`, `AttendanceService.cs`, `ShiftService.cs`, `StaffService.cs`, `OwnerDashboardService.cs` | `OrderBUS.cs`, `BllProduct.cs` |
| **`Data/` (DAO)** | Tên thực thể + hậu tố `Dao` | `DatabaseConnection.cs`, `AccountDao.cs`, `CategoryDao.cs`, `ProductDao.cs`, `CoffeeTableDao.cs`, `OrderDao.cs`, `OrderDetailDao.cs`, `WorkShiftDao.cs`, `AttendanceDao.cs`, `OwnerDashboardDao.cs` | `ProductDAL.cs`, `OrderRepository.cs`, `SQL_Order.cs` |
| **`Models/`** | `PascalCase` danh từ số ít | `Account.cs`, `Category.cs`, `Product.cs`, `CoffeeTable.cs`, `Order.cs`, `OrderDetail.cs`, `WorkShift.cs`, `Attendance.cs`, `OwnerDashboardSummary.cs`, `TopProductReportItem.cs` | `tb_Product.cs`, `Products.cs`, `clsOrder.cs` |
| **`Helpers/`** | `PascalCase` theo chức năng hỗ trợ | `UserSession.cs`, `PasswordHelper.cs`, `RelayCommand.cs`, `MoneyHelper.cs`, `EqualityConverter.cs` | `utils.cs`, `common_fn.cs` |

### 4.2. Đặt tên trong Code C# (ViewModel, Service, DAO, Model)

| Thành phần C# | Quy chuẩn | Ví dụ ĐÚNG | Ví dụ SAI |
| :--- | :--- | :--- | :--- |
| **Property & Public Method** | `PascalCase` | `SelectedTable`, `TotalAmount`, `LoadData()`, `CompletePayment()` | `selected_table`, `total_amount`, `load_products()` |
| **Lệnh nút bấm (`ICommand`)** | `PascalCase` + Động từ + `Command` | `LoginCommand`, `SelectTableCommand`, `AddProductCommand`, `ConfirmPaymentCommand`, `CheckInCommand` | `btnLogin_Click`, `CmdAdd`, `PayCmd` |
| **Biến Private trong Class** | `_camelCase` (có dấu `_` ở đầu) | `_selectedTable`, `_searchKeyword`, `_orderService`, `_productDao` | `m_table`, `selectedTable_`, `Order_Service` |
| **Tham số hàm & Biến cục bộ** | `camelCase` | `int orderId`, `decimal discountAmount`, `string searchKeyword` | `int OrderID`, `decimal Discount_Amount` |
| **Cờ trạng thái Boolean** | Tiền tố `Is` / `Has` / `Can` + `PascalCase` | `IsAvailable`, `IsDeleted`, `IsActive`, `IsOwner`, `IsStaff`, `IsCheckedIn`, `HasStatusMessage`, `CanCheckOut` | `Available_Flag`, `Deleted`, `CheckOwner` |

### 4.3. Đặt tên trong XAML (`Views/` và `Resources/`)

* **Tên Resource màu sắc (`Colors.xaml`)**: `PascalCase` + hậu tố `Brush` (ví dụ: `PrimaryBrush`, `SurfaceCardBrush`, `StatusOkBrush`).
* **Tên Style dùng chung (`MainStyles.xaml`)**: `PascalCase` + Loại Control + hậu tố `Style` (ví dụ: `FlatCardBorderStyle`, `PrimaryButtonStyle`, `SecondaryButtonStyle`, `DangerButtonStyle`, `LoginActionButtonStyle`, `SidebarNavButtonStyle`, `FlatTextBoxStyle`, `SharedFlatComboBoxStyle`, `SharedFlatComboBoxItemStyle`, `ModernDatePicker`, `FlatDataGridStyle`, `FlatDataGridColumnHeaderStyle`, `FlatDataGridCellStyle`, `OrderStatusBadgeBorderStyle`, `OrderStatusBadgeTextStyle`, cùng implicit `ScrollBar` style).
* **Đặt tên `x:Name` trên Control XAML**:
  * **Nguyên tắc MVVM**: Hạn chế tối đa đặt `x:Name` khi dữ liệu đã gắn qua `{Binding ...}` và `{Binding ...Command}`.
  * Trường hợp cần tham chiếu UI (như `PasswordBox`, cột ẩn theo phân quyền `ColCostPrice`, hoặc vùng điều khiển đặc thù), đặt theo `PascalCase` mô tả rõ vai trò (`CurrentPasswordInputBox`, `NewPasswordInputBox`, `ConfirmPasswordInputBox`, `NavDashboardBtn`). Tuyệt đối không để tên mặc định `textBox1`, `button1`, `grid2`.

### 4.4. Đặt tên trong Cơ sở dữ liệu SQL Server (`CafeManagementDb.sql`)

* **Tên Database**: `CafeManagementDB`.
* **Tên 8 Bảng**: `PascalCase` (`Account`, `Category`, `Product`, `CoffeeTable`, `Orders`, `OrderDetail`, `WorkShift`, `Attendance`).
* **Tên Khóa chính (`Primary Key`)**: `TênBảng + Id` (`AccountId`, `CategoryId`, `ProductId`, `CoffeeTableId`, `OrderId`, `OrderDetailId`, `WorkShiftId`, `AttendanceId`).
* **Tên Khóa ngoại (`Foreign Key`)**: Giữ nguyên tên khóa chính của bảng được tham chiếu (`CategoryId`, `CoffeeTableId`, `AccountId`, `OrderId`, `ProductId`, `WorkShiftId`).
* **Tên Constraint & Index**: Chuẩn tiền tố `PK_`, `FK_`, `UQ_`, `DF_`, `CK_`, `UX_`, `IX_` (ví dụ: `UX_Attendance_OpenPerAccount`, `IX_Orders_PaidAt`, `IX_Attendance_Account_CheckIn`, `IX_WorkShift_Account_Date`).
* **Cấm dùng**: Không dùng gạch dưới hay viết hoa toàn bộ cho tên bảng/cột như `ID_Product`, `Product_Name`, `CATEGORY_ID`, `Ma_Ban`.
* **Tên Tham số SQL (`SqlParameter`)**: `@PascalCase` khớp với tên cột (ví dụ: `@ProductId`, `@CategoryId`, `@UnitPrice`, `@UnitCost`, `@DiscountAmount`).

### 4.5. Đặt tên Nhánh Git (`Branch`) cho 3 thành viên

* Nhánh tích hợp chính: `develop`.
* Nhánh phát triển theo thành viên: `dev_huy`, `dev_khanh`, `dev_syhuy`.
* Nhánh giao diện / tính năng / sửa lỗi (khi tách nhánh nhỏ): `ui/ten-man-hinh`, `feature/ten-chuc-nang`, `fix/ten-loi` (ví dụ: `ui/sales-view`, `feature/order-payment`, `fix/discount-validation`).

## 5. Checklist Kiểm Tra Trước Khi Đẩy Code (Push / Pull Request)

Trước khi commit và đẩy mã nguồn lên nhánh `develop`, mỗi thành viên tự kiểm tra 6 mục sau:

- [ ] **1. Màu sắc & Flat Design**: Không dùng mã màu lạ ngoài `Resources/Colors.xaml`; không có `DropShadowEffect` hay Gradient; `ComboBox`, `DatePicker`, `TextBox` đồng bộ bo góc `CornerRadius="8"`.
- [ ] **2. Nhãn trạng thái, Định dạng & Thu nhỏ cửa sổ**: Trạng thái bàn/hóa đơn/ca làm có chữ đi kèm màu; tiền tệ đúng định dạng `87.000đ`; kiểm tra ở kích thước tối thiểu `1024×560` không bị thanh cuộn che thành phần hay cắt mất nút.
- [ ] **3. Đúng quy tắc đặt tên**: Tên View, ViewModel, Property, Command, DAO, Service, Style và cột SQL đúng chuẩn ở Mục 4.
- [ ] **4. Không phá vỡ MVVM & Vòng đời sự kiện**: Không viết câu lệnh SQL (`SqlConnection`, `SqlCommand`) trong `.xaml.cs` hoặc `ViewModel`; mọi event static (`UserSession.SessionChanged`, `NavigationService`) đều được hủy đăng ký qua `Dispose()` khi đóng cửa sổ.
- [ ] **5. Đúng phạm vi giao diện**: Không tự tạo thêm cửa sổ `Window` mới ngoài **3 Window (`LoginWindow`, `StaffMainWindow`, `OwnerMainWindow`)** và **2 Dialog (`PaymentDialog`, `InvoiceDetailDialog`)**; toàn bộ form Thêm/Sửa món, Nhân sự, Phân ca và Đổi mật khẩu đều nằm ở **Inline Panel**.
- [ ] **6. Build sạch & 0 lỗi Binding**: Chạy `dotnet build` hoặc `Ctrl + Shift + B` trong Visual Studio đạt `Build succeeded (0 Error, 0 Warning)` và không có lỗi DataBinding khi chạy ứng dụng.

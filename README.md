# RoadTcvn: Thiết kế đường theo TCVN trên Civil 3D

Plugin C# hỗ trợ triển khai thiết kế đường nhanh trên Civil 3D 2020 trở đi, theo tiêu chuẩn Việt Nam.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `src/RoadTcvn.Core` | Lõi không phụ thuộc Civil 3D (netstandard2.0): mô hình cọc/trắc ngang, đọc số liệu, tra tiêu chuẩn. Test được độc lập. |
| `src/RoadTcvn.Civil` | Plugin nạp vào Civil 3D: các lệnh `TCVN_*`. |
| `tests/RoadTcvn.Core.Tests` | Unit test xUnit cho phần lõi. |
| `data/standards` | Số liệu tiêu chuẩn dạng JSON (nhúng vào DLL, sửa không cần sửa code). |
| `bundle/RoadTcvn.bundle` | Gói Autoloader cho Civil 3D. |
| `templates` | Template `.dwt` theo TCVN (đang làm). |
| `samples` | File số liệu mẫu. |

## Phiên bản Civil 3D

| Civil 3D | .NET | Ghi chú |
|---|---|---|
| 2020–2024 | .NET Framework 4.8 | |
| 2025 trở đi | .NET 8 | |

Mỗi phiên bản được build riêng với DLL Autodesk của chính nó: `dotnet build src/RoadTcvn.Civil -p:Civil3DVersion=2024`.

## Build và cài đặt (Windows)

Yêu cầu: .NET SDK 8 trở lên, Civil 3D đã cài (dùng DLL trong `C:\Program Files\Autodesk\AutoCAD 20xx\`).

```powershell
.\build.ps1                    # tự tìm các bản Civil 3D đã cài, chạy test, build, đóng gói
.\build.ps1 -Versions 2024     # chỉ build bản 2024
```

Sau đó chép `artifacts\RoadTcvn.bundle` vào `%APPDATA%\Autodesk\ApplicationPlugins\` và mở lại Civil 3D.
Khi chạy thử nhanh có thể dùng lệnh `NETLOAD` trỏ tới `artifacts\2024\RoadTcvn.Civil.dll`.

## Lệnh hiện có

| Lệnh | Chức năng |
|---|---|
| `TCVN_NHAPTD` | Nhập trắc dọc tự nhiên từ CSV/TXT (tên cọc, lý trình hoặc khoảng cách lẻ, cao độ) và tạo Profile trên tuyến. |
| `TCVN_KIEMTRATUYEN` | Kiểm tra bán kính cong nằm và độ dốc dọc theo TCVN 4054:2005 với tốc độ thiết kế nhập vào. |

## Định dạng số liệu

Tự nhận dấu phân cách tab, `;` hoặc `,`. Dấu thập phân `.` hoặc `,` (khi không dùng `,` làm phân cách). Lý trình nhập dạng `Km1+250.5` hoặc `1250.5`. Xem `samples/`.

* Trắc dọc: `TenCoc;LyTrinh;CaoDo`
* Trắc ngang: `TenCoc;LyTrinh;kc1;z1;kc2;z2;...` (khoảng cách lệch tim: trái âm, phải dương)

## Lưu ý về số liệu tiêu chuẩn

`data/standards/tcvn4054-2005.json` đang có `"verified": false`: các giá trị cần kỹ sư đối chiếu với bản tiêu chuẩn gốc trước khi dùng cho hồ sơ. Lệnh kiểm tra sẽ in nhắc nhở cho tới khi đổi thành `true`.

## Lộ trình

1. Khung dự án và template TCVN *(đang làm)*
2. Nhập dữ liệu đa nguồn (Excel, LandXML, định dạng phần mềm VN) → tuyến, trắc dọc, trắc ngang tự nhiên
3. Mặt cắt điển hình (assembly/subassembly) và corridor theo TCVN 4054:2005, TCVN 13592:2022
4. Dàn trang trắc dọc/trắc ngang và tính khối lượng, xuất Excel

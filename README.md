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

Yêu cầu: .NET SDK 8 trở lên. Nếu máy đã cài Civil 3D, build dùng DLL trong `C:\Program Files\Autodesk\AutoCAD 20xx\`. Nếu chưa cài, bản 2024, 2025, 2026 vẫn build được nhờ gói NuGet chính thức của Autodesk (`AutoCAD.NET`, `Civil3D.NET`); bản 2020–2023 cần máy có cài Civil 3D.

```powershell
.\build.ps1                    # tự tìm các bản Civil 3D đã cài, chạy test, build, đóng gói
.\build.ps1 -Versions 2024     # chỉ build bản 2024
```

Sau đó chép `artifacts\RoadTcvn.bundle` vào `%APPDATA%\Autodesk\ApplicationPlugins\` và mở lại Civil 3D.
Khi chạy thử nhanh có thể dùng lệnh `NETLOAD` trỏ tới `artifacts\2024\RoadTcvn.Civil.dll`.

## Lệnh hiện có

| Lệnh | Chức năng |
|---|---|
| `TCVN_THIETLAP` | Tạo/cập nhật layer và kiểu chữ (Arial, hiển thị tiếng Việt) theo `data/drawing/thiet-lap-ban-ve.json`. Chạy lại nhiều lần được. |
| `TCVN_NHAPTD` | Nhập trắc dọc tự nhiên từ Excel/CSV/TXT (tên cọc, lý trình hoặc khoảng cách lẻ, cao độ) và tạo Profile trên tuyến. |
| `TCVN_NHAPTN` | Nhập trắc ngang tự nhiên từ Excel/CSV/TXT: dựng mặt phủ TIN và nhóm sample line tại từng cọc. |
| `TCVN_MATCAT` | Tạo Assembly từ mặt cắt điển hình (làn, lề gia cố, lề đất, taluy) bằng subassembly có sẵn của Civil 3D. |
| `TCVN_CORRIDOR` | Tạo corridor từ tuyến + trắc dọc thiết kế + Assembly, gán mặt phủ tự nhiên làm đích taluy, tạo mặt phủ Top/Datum. |
| `TCVN_VETD` | Vẽ khung trắc dọc toàn tuyến. |
| `TCVN_VETN` | Vẽ hàng loạt trắc ngang: dàn theo khổ giấy nếu có template .dwt + layout, không thì xếp nháp trong Model. |
| `TCVN_DANTN` | Dàn trắc ngang để in, không cần template: tự xếp theo cột lên tờ A1/A2/A3 theo tỉ lệ (tránh khung tên), vẽ khung + khung tên (tên tuyến, lý trình từ–đến, tỉ lệ, số tờ), tạo layout + viewport khoá tỉ lệ cho từng tờ. |
| `TCVN_NUTGIAO` | Vẽ bình đồ nút giao cùng mức (ngã ba/ngã tư, giao chéo): mép đường, cong rẽ R, ký hiệu tiếp đầu/tiếp cuối, bảng thông số góc giao, θ, R, T, K, P, lý trình TĐ/TC, toạ độ tâm cong (X Bắc, Y Đông). |
| `TCVN_KHOILUONG` | Tính khối lượng đào/đắp nền: trắc ngang tự nhiên (file) + cao độ tim từ trắc dọc thiết kế + mặt cắt điển hình, xuất CSV mở bằng Excel. |
| `TCVN_KIEMTRATUYEN` | Kiểm tra bán kính cong nằm và độ dốc dọc theo TCVN 4054:2005 với tốc độ thiết kế nhập vào. |

## Định dạng số liệu

Đọc trực tiếp file Excel `.xlsx` (sheet đầu tiên, hoặc chọn sheet khi file có nhiều sheet), không cần cài Excel. File `.xls` cũ cần lưu lại thành `.xlsx`.

Với CSV/TXT: tự nhận dấu phân cách tab, `;` hoặc `,`. Dấu thập phân `.` hoặc `,` (khi không dùng `,` làm phân cách). Lý trình nhập dạng `Km1+250.5` hoặc `1250.5`. Xem `samples/`.

* Trắc dọc: `TenCoc;LyTrinh;CaoDo`
* Trắc ngang: `TenCoc;LyTrinh;kc1;z1;kc2;z2;...` (khoảng cách lệch tim: trái âm, phải dương)

## Mặt cắt điển hình

`data/standards/mat-cat-dien-hinh-tcvn4054.json` có sẵn 4 mặt cắt: cấp III và cấp IV, đồng bằng/đồi và miền núi (mã `III-DB`, `III-MN`, `IV-DB`, `IV-MN`). Đây là **giả định ban đầu**, chưa đối chiếu với TCVN 4054:2005. Muốn thêm cấp đường khác, chép một mục và sửa số; đặt file đã sửa cạnh DLL để plugin dùng thay bản nhúng.

Khối lượng hiện tính theo mặt hoàn thiện tới mặt đất tự nhiên (chưa trừ kết cấu áo đường, chưa có rãnh dọc, vét hữu cơ, siêu cao/mở rộng).

## Lưu ý về số liệu tiêu chuẩn

`data/standards/tcvn4054-2005.json` đang có `"verified": false`: các giá trị cần kỹ sư đối chiếu với bản tiêu chuẩn gốc trước khi dùng cho hồ sơ. Lệnh kiểm tra sẽ in nhắc nhở cho tới khi đổi thành `true`.

## Lộ trình

1. Khung dự án, thiết lập layer/kiểu chữ *(đã có `TCVN_THIETLAP`; style Civil 3D đang làm)*
2. Nhập dữ liệu đa nguồn → trắc dọc, trắc ngang tự nhiên *(đã có Excel/CSV/TXT; LandXML và định dạng phần mềm VN đang làm)*
3. Mặt cắt điển hình và corridor theo TCVN 4054:2005, TCVN 13592:2022 *(đã có `TCVN_MATCAT`, `TCVN_CORRIDOR`, cấp III/IV, rãnh trong cut dùng subassembly có sẵn; siêu cao chờ số liệu tiêu chuẩn)*
4. Dàn trang trắc dọc/trắc ngang và tính khối lượng, xuất Excel *(đã có `TCVN_VETD`, `TCVN_VETN`, `TCVN_KHOILUONG`; khung tên/template .dwt chờ mẫu của đơn vị; đã có lõi tính diện tích đào/đắp và khối lượng theo trung bình cộng diện tích, `src/RoadTcvn.Core/Quantities`)*

## Quy ước

* Trắc dọc tự nhiên do `TCVN_NHAPTD` tạo có tên bắt đầu bằng `TN_`. Các lệnh chọn trắc dọc thiết kế bỏ qua những trắc dọc này.
* Lệnh nào phải đoán tên tham số Civil 3D (subassembly) sẽ in dòng `[Cần kiểm tra]` kèm danh sách tham số thật nếu không khớp.

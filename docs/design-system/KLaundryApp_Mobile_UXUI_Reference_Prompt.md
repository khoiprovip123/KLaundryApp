# PROMPT: Phân tích và áp dụng UX/UI từ ảnh tham khảo cho KLaundryApp (Mobile Web)

Bạn là **Senior Product Designer, Senior UX/UI Designer và Senior React Frontend Engineer**.

Tôi sẽ cung cấp một hoặc nhiều ảnh chụp màn hình từ **một ứng dụng khác**. Ứng dụng trong ảnh có thể thuộc ngành nghề, nghiệp vụ và mô hình kinh doanh hoàn toàn khác KLaundryApp.

## 1. Mục tiêu sử dụng ảnh tham khảo

Hãy xem ảnh được cung cấp là **tài liệu tham khảo về UX/UI trên màn hình mobile**, không phải tài liệu mô tả nghiệp vụ của KLaundryApp.

Chỉ tham khảo và phân tích những yếu tố sau:

- Bố cục tổng thể trên màn hình điện thoại.
- Vị trí, thứ tự và mức độ ưu tiên của các khu vực.
- Cách tổ chức header, thanh tìm kiếm, khu vực chào mừng, nhóm thao tác nhanh, bộ lọc, danh sách nội dung và bottom navigation.
- Khoảng cách, căn lề, kích thước, tỷ lệ giữa các thành phần.
- Cách phân cấp typography và nhấn mạnh thông tin quan trọng.
- Cách dùng card, icon, badge, tab, chip, nút và trạng thái được chọn.
- Cách người dùng tiếp cận thao tác chính với ít bước và ít thao tác nhất.
- Cách tận dụng không gian màn hình nhỏ, khả năng cuộn và vùng tương tác bằng ngón tay.

**Không được sao chép nghiệp vụ, nội dung hoặc nhận diện ngành nghề của ứng dụng trong ảnh.**

## 2. Những gì tuyệt đối không được kế thừa từ ứng dụng tham khảo

Không được:

- Sao chép tên chức năng, nhãn, từ ngữ hoặc thuật ngữ nghiệp vụ trong ảnh.
- Sao chép icon nếu icon đó không phù hợp với chức năng của KLaundryApp.
- Sao chép dữ liệu, trạng thái, quy trình, loại người dùng hoặc mô hình kinh doanh của ứng dụng tham khảo.
- Giả định KLaundryApp có chức năng chỉ vì ứng dụng tham khảo có chức năng đó.
- Thêm chức năng mới chỉ để làm giao diện giống ảnh.
- Thay đổi business logic, API, database, enum, validation hoặc quy trình hiện tại để khớp với ảnh.
- Dùng nội dung giả hoặc dữ liệu hardcode để tạo cảm giác giao diện đã hoạt động.

Ảnh chỉ là nguồn tham khảo về **cách trình bày và trải nghiệm sử dụng**, không phải nguồn yêu cầu chức năng.

## 3. Nguyên tắc chuyển đổi sang KLaundryApp

Trước khi code, hãy kiểm tra source code hiện tại để hiểu:

- Các chức năng thực tế đang có.
- Các route và trang hiện tại.
- Các API, hooks, services và state management.
- Các entity, enum, trạng thái đơn hàng và quy tắc nghiệp vụ.
- Các component UI, thư viện icon và design tokens đang sử dụng.
- Cách ứng dụng đang xử lý authentication, phân quyền và dữ liệu cửa hàng/chi nhánh.

Sau đó lập bảng đối chiếu:

| Thành phần trong ảnh tham khảo | Vai trò UX/UI của thành phần | Thành phần phù hợp trong KLaundryApp | Hành động |
|---|---|---|---|
| Ví dụ: một shortcut | Truy cập nhanh chức năng thường dùng | Tiếp nhận đơn | Dùng vị trí, thay nội dung và icon |
| Ví dụ: một danh sách | Xem các mục quan trọng trong ngày | Đơn hôm nay | Giữ cách trình bày, dùng dữ liệu thật |
| Ví dụ: một bộ lọc | Lọc nội dung theo trạng thái | Bộ lọc trạng thái đơn thực tế | Ánh xạ theo enum hiện có |

Đây chỉ là ví dụ về cách phân tích. Hãy tự xác định các thành phần thực tế từ ảnh và source code, không mặc định phải có các thành phần này.

### Quy tắc chuyển đổi nội dung và icon

- Tên chức năng phải dùng đúng ngôn ngữ và thuật ngữ quen thuộc với nhân viên cửa hàng giặt ủi.
- Icon phải mô tả đúng hành động hoặc chức năng thực tế của KLaundryApp.
- Ưu tiên thư viện icon đang được cài đặt trong dự án.
- Không dùng icon chỉ vì nó xuất hiện trong ảnh tham khảo.
- Không giữ lại nhãn ngành nghề của ứng dụng gốc.
- Giữ lại vị trí hoặc cách nhóm thành phần nếu nó có giá trị UX, nhưng thay nội dung bằng chức năng phù hợp.
- Nếu không có chức năng tương ứng trong KLaundryApp, bỏ thành phần đó hoặc đề xuất vị trí thay thế hợp lý; không tự tạo nghiệp vụ mới.

## 4. Ưu tiên trải nghiệm Mobile Web

Thiết kế riêng cho trải nghiệm mobile web, không chỉ thu nhỏ giao diện desktop.

Ưu tiên:

1. Thao tác chính phải dễ tìm và dễ chạm.
2. Các tác vụ thường xuyên nên nằm ở vị trí dễ tiếp cận bằng ngón tay.
3. Nội dung quan trọng phải được ưu tiên trước nội dung ít quan trọng.
4. Hạn chế thao tác nhiều bước không cần thiết.
5. Danh sách phải dễ quét nhanh bằng mắt.
6. Nút, icon và vùng chạm đủ lớn, không đặt quá sát nhau.
7. Không để bottom navigation che nội dung.
8. Xử lý safe area trên điện thoại.
9. Hạn chế cuộn ngang toàn trang; chỉ cho phép cuộn ngang có chủ đích ở các nhóm chip/tab nếu cần.
10. Có trạng thái loading, empty, error và dữ liệu thực tế phù hợp.

### Kích thước cần kiểm tra

Kiểm tra tối thiểu ở các viewport:

- 360px
- 375px
- 390px
- 414px
- 430px

Đảm bảo không vỡ layout, không tràn ngang, không chồng lấn và không xuất hiện khoảng trắng bất hợp lý.

## 5. Phạm vi giao diện

- Chỉ áp dụng thiết kế tham khảo cho phiên bản mobile.
- Nếu dự án đã có desktop UI, không tự ý phá vỡ hoặc thay thế giao diện desktop.
- Có thể tạo mobile layout và mobile page riêng khi điều đó phù hợp với kiến trúc hiện tại.
- Dùng chung API, business logic, authentication, validation và dữ liệu với desktop.
- Không nhân đôi business logic chỉ vì có hai giao diện.
- Giữ nguyên route hoặc điều hướng tương thích với cấu trúc hiện tại, trừ khi có lý do kỹ thuật rõ ràng.

## 6. Yêu cầu về chất lượng UI

Giao diện hoàn thiện cần:

- Nhất quán về màu sắc, typography, spacing, radius và icon.
- Có phân cấp thị giác rõ ràng.
- Không quá nhiều màu nhấn hoặc card trang trí.
- Không tạo hero quá cao làm đẩy nội dung quan trọng xuống dưới.
- Không để các nút thao tác chính bị chìm.
- Không lạm dụng shadow, gradient, animation hoặc hiệu ứng.
- Không tạo giao diện kiểu dashboard mẫu chung chung.
- Phù hợp với môi trường cửa hàng giặt ủi: nhân viên cần thao tác nhanh, rõ ràng và chính xác.

## 7. Quy trình thực hiện bắt buộc

### Bước 1 – Phân tích ảnh

Mô tả ngắn gọn:

- Các khu vực xuất hiện trong ảnh và thứ tự từ trên xuống.
- Vai trò UX của từng khu vực.
- Cách bố trí và tương tác đáng học hỏi.
- Những yếu tố chỉ thuộc nghiệp vụ ứng dụng gốc và cần loại bỏ.

Không suy luận nghiệp vụ KLaundryApp từ ảnh.

### Bước 2 – Phân tích dự án

Kiểm tra source code và xác định chức năng thực tế của KLaundryApp. Không tự đoán khi chưa tìm thấy implementation.

### Bước 3 – Lập phương án chuyển đổi

Đề xuất bố cục mobile KLaundryApp dựa trên:

- Vị trí và thứ tự thông tin học hỏi từ ảnh.
- Chức năng thực tế của KLaundryApp.
- Tần suất sử dụng và mức độ quan trọng của từng tác vụ.
- Quy trình làm việc thực tế của cửa hàng giặt ủi.

Nếu một thành phần trong ảnh không phù hợp, hãy thay thế hoặc bỏ nó thay vì cố giữ cho giống ảnh.

### Bước 4 – Triển khai

- Code trực tiếp vào dự án hiện tại.
- Tái sử dụng component phù hợp.
- Tách component khi thực sự cần thiết.
- Không viết lại những phần đang hoạt động tốt.
- Kết nối với API và dữ liệu thực tế.
- Giữ nguyên các quy tắc nghiệp vụ hiện có.

### Bước 5 – Kiểm tra

- Chạy TypeScript check và production build.
- Kiểm tra các viewport mobile nêu trên.
- Kiểm tra các thao tác điều hướng và tương tác.
- Kiểm tra loading, empty, error.
- Đảm bảo desktop không bị ảnh hưởng.
- Báo cáo rõ phần nào đã hoàn thành, phần nào còn thiếu và lỗi nào chưa xử lý được.

## 8. Nguyên tắc ra quyết định

Khi có xung đột giữa ảnh tham khảo và nghiệp vụ KLaundryApp:

**Nghiệp vụ và chức năng thực tế của KLaundryApp luôn được ưu tiên.**

Khi có xung đột giữa bố cục ảnh tham khảo và khả năng sử dụng trên mobile:

**Khả năng sử dụng thực tế trên mobile luôn được ưu tiên.**

Không cần sao chép pixel-perfect. Mục tiêu là học hỏi cách tổ chức giao diện và trải nghiệm tốt, sau đó chuyển đổi phù hợp với sản phẩm.

## 9. Kết quả mong muốn

Một giao diện mobile web cho KLaundryApp:

- Có bố cục và thứ tự thông tin được tham khảo có chủ đích từ ảnh.
- Dùng đúng chức năng, từ ngữ và icon của phần mềm giặt ủi.
- Tối ưu cho thao tác nhanh tại cửa hàng.
- Hoạt động với dữ liệu và API thật.
- Không làm thay đổi business logic hiện tại.
- Responsive tốt trên các kích thước điện thoại.
- Không ảnh hưởng đến trải nghiệm desktop.

**Hãy phân tích ảnh và source code trước, sau đó mới triển khai. Không được chỉ tạo mockup hoặc dừng ở phần đề xuất.**

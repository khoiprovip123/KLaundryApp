# KLaundryApp – Đặc tả triển khai Payment, Thu/Chi, Loyalty & Promotion

> **Mục đích:** Tài liệu này là yêu cầu nghiệp vụ và hướng dẫn triển khai dành cho AI Coding Agent. Agent phải đọc toàn bộ tài liệu, khảo sát repository hiện tại, đối chiếu code với yêu cầu, lập kế hoạch, sau đó triển khai đầy đủ cả Backend, Frontend, database, validation, phân quyền, kiểm thử và tài liệu.
>
> **Nguyên tắc:** Đây là phần mềm SaaS quản lý nhiều cửa hàng giặt ủi nhỏ. Chủ tiệm thường tự làm hầu hết công việc, có thể chỉ có một vài nhân viên. Ưu tiên thao tác nhanh, dễ hiểu, dùng tốt trên điện thoại. Không thiết kế theo mô hình doanh nghiệp lớn.

---

## 1. Vai trò và cách làm việc bắt buộc của AI Agent

### 1.1. Trước khi sửa code

1. Đọc cấu trúc repository và các tài liệu hướng dẫn hiện có (`README`, `AGENTS.md`, `CLAUDE.md`, skill trong repo, tài liệu nghiệp vụ).
2. Xác định stack, kiến trúc, quy ước đặt tên, pattern hiện tại, cách migration, authentication/authorization, tenant isolation và UI component đang dùng. Không tự ý thay stack hoặc đưa thêm framework nếu chưa có lý do rõ ràng.
3. Khảo sát toàn bộ module liên quan: Company/Tenant, Customer/Partner, Service, Order, OrderItem, Payment, PaymentOrder, Reports, User/Employee, Permission.
4. Đọc code thật để xác định hành vi hiện tại. Không coi tài liệu cũ hoặc mô tả trong prompt là bằng chứng rằng code đã triển khai đúng.
5. Lập bảng **Existing / Missing / Incorrect / To change** cho từng yêu cầu. Giữ lại chức năng đang hoạt động và tương thích dữ liệu cũ.
6. Lập kế hoạch triển khai theo từng bước, chỉ ra file/module dự kiến thay đổi, migration, rủi ro và test. Sau đó mới bắt đầu code.

### 1.2. Trong khi triển khai

- Thực hiện end-to-end: Database/Domain → Application/API → Frontend → Permission → Tests → Documentation.
- Không tạo UI giả chỉ để minh họa. Mọi nút, bộ lọc, thao tác lưu, hủy, hoàn tiền, áp dụng ưu đãi phải hoạt động thật.
- Không hard-code `CompanyId`, tenant, quyền, loại dịch vụ, trạng thái hoặc cấu hình nghiệp vụ.
- Không tin dữ liệu từ frontend. Backend phải xác thực quyền, tenant, giá trị tiền, điều kiện khuyến mãi và số dư.
- Dùng transaction cho các thao tác thay đổi nhiều bản ghi tài chính hoặc loyalty.
- Chống xử lý trùng (idempotency) cho các nghiệp vụ có thể retry, đặc biệt là ghi nhận thanh toán, cộng lượt, cộng điểm, cấp voucher và đổi thưởng.
- Không xóa vật lý lịch sử tài chính/điểm thưởng đã phát sinh. Dùng giao dịch đảo/reversal có liên kết giao dịch gốc.
- Không tạo một hệ thống kế toán doanh nghiệp phức tạp. Phạm vi là sổ thu/chi vận hành đơn giản, rõ ràng và đáng tin cậy cho chủ tiệm.
- Nếu yêu cầu chưa rõ, ghi nhận giả định và chọn phương án an toàn, dễ hiểu. Chỉ hỏi người dùng khi thiếu quyết định khiến không thể triển khai đúng.

### 1.3. Sau khi triển khai

- Chạy migration, build, lint và test phù hợp với repository.
- Bổ sung unit/integration tests cho business rules và tenant isolation.
- Báo cáo rõ phần đã hoàn thành, phần chưa hoàn thành, migration cần chạy, cấu hình cần bổ sung và các giả định đã dùng.
- Không tuyên bố hoàn tất nếu chưa kiểm tra build/test hoặc còn nút/UI chưa kết nối API.

---

## 2. Bối cảnh sản phẩm và nguyên tắc thiết kế

### 2.1. Đối tượng sử dụng

- Nhiều cửa hàng giặt ủi nhỏ sử dụng chung một nền tảng SaaS.
- Mỗi cửa hàng quản lý dữ liệu riêng.
- Chủ tiệm có thể vừa nhận đồ, tạo đơn, giao đồ, thu tiền, ghi chi phí và chăm sóc khách hàng.
- Nhân viên (nếu có) thường ít người; không giả định có bộ phận thu ngân, kế toán, quản lý riêng.

### 2.2. Nguyên tắc UX

- Owner-first, mobile-first, ít bước, ngôn ngữ dễ hiểu.
- Dashboard phải trả lời nhanh: hôm nay có bao nhiêu đơn, cần xử lý/giao bao nhiêu đơn, đã thu bao nhiêu tiền, khách còn nợ bao nhiêu, hôm nay đã chi bao nhiêu.
- Các thao tác thường xuyên phải dễ tìm: ghi nhận thanh toán, ghi khoản chi, xem công nợ, xem lịch sử khách, áp dụng ưu đãi.
- Form chỉ hiển thị trường cần thiết; trường nâng cao có thể đặt trong phần mở rộng.
- Có trạng thái loading/empty/error/success, xác nhận với thao tác nhạy cảm và thông báo lỗi dễ hiểu.
- Bảng dữ liệu trên desktop phải chuyển thành card/list phù hợp trên mobile; không chỉ thu nhỏ bảng.
- Không ép người dùng mở/đóng ca thu ngân mỗi ngày. Quản lý ca tiền mặt chỉ là tính năng tương lai tùy nhu cầu.

### 2.3. Nguyên tắc multi-tenant

- Hệ thống hiện định hướng shared database, shared schema, dữ liệu nghiệp vụ cách ly theo `CompanyId`.
- Mọi entity nghiệp vụ thuộc cửa hàng phải được gắn `CompanyId` theo convention hiện tại.
- Backend phải lấy CompanyId từ tenant/work context đã xác thực, không tin CompanyId do client tự gửi.
- Mọi query, command, background job, export, report và lookup phải bảo đảm tenant isolation.
- Không được truy cập hoặc sửa dữ liệu của cửa hàng khác bằng cách đoán ID.
- Các entity platform-level chỉ được để ngoài tenant scope nếu kiến trúc hiện tại xác định rõ.
- Kiểm tra cả read, create, update, delete, export, report và các luồng liên kết.

---

## 3. Phạm vi chức năng tổng thể

Triển khai bốn nhóm nghiệp vụ liên kết với nhau:

1. **Payment & Debt:** Ghi nhận thanh toán offline, thanh toán một phần/nhiều lần, công nợ và hoàn tiền.
2. **Cashbook – Quản lý thu/chi:** Sổ thu, sổ chi, danh mục thu/chi, số dư và báo cáo dòng tiền vận hành.
3. **Loyalty:** Theo dõi số lần giặt, chi tiêu tích lũy, điểm thưởng và quyền lợi của từng khách hàng.
4. **Promotion & Reward:** Tạo chương trình khuyến mãi linh hoạt bằng điều kiện + phần thưởng + quy tắc sử dụng.

Không tích hợp cổng thanh toán online trong phạm vi này. Phương thức chuyển khoản chỉ là phương thức ghi nhận thanh toán; không cần kết nối ngân hàng hoặc tự động đối soát.

---

# PHẦN A – PAYMENT & CÔNG NỢ

## 4. Mục tiêu

Chủ tiệm có thể:
- Ghi nhận khách đã trả tiền mặt, chuyển khoản, thẻ hoặc phương thức khác.
- Cho khách trả trước một phần, trả nhiều lần.
- Theo dõi khách còn nợ bao nhiêu và các đơn nào còn nợ.
- Ghi nhận khách thanh toán cho đơn cũ.
- Hủy một giao dịch ghi nhầm và ghi nhận hoàn tiền thực tế.
- Xem lịch sử thu tiền theo khách, đơn, ngày và phương thức.

## 5. Nghiệp vụ thanh toán

### 5.1. Phương thức thanh toán

Hỗ trợ cấu hình/ghi nhận các phương thức cơ bản:
- Tiền mặt.
- Chuyển khoản ngân hàng.
- Thẻ.
- Khác.

Không triển khai payment gateway, QR payment integration hoặc webhook ngân hàng trong phạm vi này.

### 5.2. Thanh toán một phần và nhiều lần

- Một đơn hàng có thể có nhiều lần thanh toán.
- Một lần thanh toán có thể được phân bổ cho một hoặc nhiều đơn của cùng khách hàng nếu mô hình dữ liệu hiện tại hỗ trợ an toàn.
- Số tiền thanh toán phải lớn hơn 0.
- Số tiền phân bổ không được vượt số tiền còn phải thu, trừ khi hệ thống có thiết kế rõ ràng cho tiền khách trả dư.
- Không để tiền trả dư biến mất hoặc tự động ghi nhận thành doanh thu.
- Mặc định MVP: không cho phân bổ vượt số dư phải thu. Nếu cần nhận tiền trước/tiền khách nạp, phải triển khai thành nghiệp vụ số dư khách hàng riêng, có ledger và quy tắc hoàn/khấu trừ; không lách bằng cách tạo payment dư.
- Thanh toán được ghi nhận phải có ngày, phương thức, số tiền, người tạo, ghi chú tùy chọn và mã tham chiếu.

### 5.3. Trạng thái thanh toán

Tính từ số tiền đã thu hợp lệ và số tiền phải thu:
- `Unpaid`: chưa thu được tiền.
- `PartiallyPaid`: đã thu một phần.
- `Paid`: đã thu đủ.

Cần xác định rõ cách xử lý khi phát sinh giảm giá, hủy đơn, điều chỉnh tổng tiền, hoàn tiền và giao dịch bị đảo. Không để trạng thái thanh toán bị lệch với ledger.

### 5.4. Hủy giao dịch và hoàn tiền

Phân biệt hai nghiệp vụ:

**Hủy giao dịch ghi sai**
- Dùng khi nhập nhầm số tiền, nhầm phương thức, nhầm đơn hoặc ghi trùng.
- Không xóa lịch sử.
- Tạo bản ghi reversal/cancellation liên kết giao dịch gốc, có lý do, thời điểm và người thực hiện.
- Cập nhật lại số đã thu và công nợ theo giao dịch hợp lệ.

**Hoàn tiền**
- Dùng khi cửa hàng thực sự trả tiền lại cho khách.
- Ghi số tiền hoàn, phương thức hoàn, ngày, lý do, người thực hiện và giao dịch/đơn liên quan.
- Không dùng thao tác hủy payment để thay cho hoàn tiền thực tế.
- Tổng hoàn hợp lệ không được vượt số tiền đã thu còn có thể hoàn.
- Xác định rõ hoàn toàn phần hay một phần.
- Báo cáo phải phân biệt tiền thu vào và tiền hoàn ra.

### 5.5. Công nợ khách hàng

Màn hình chi tiết khách hàng cần có:
- Tổng tiền đơn hàng.
- Tổng tiền đã thu.
- Tổng tiền đã hoàn.
- Số tiền còn phải thu.
- Danh sách đơn còn nợ.
- Lịch sử thanh toán và hoàn tiền.
- Bộ lọc theo thời gian và trạng thái.

Không nhầm doanh thu đơn hàng với tiền thực thu.

### 5.6. UX thanh toán

Từ chi tiết đơn hàng:
- Hiển thị tổng tiền, đã thanh toán, còn phải thu.
- Nút “Ghi nhận thanh toán”.
- Form nhập số tiền, phương thức, ngày, ghi chú.
- Gợi ý nhanh “Thu toàn bộ số còn lại”.
- Hiển thị lịch sử thanh toán ngay trên đơn.

Từ khách hàng:
- Hiển thị công nợ tổng.
- Cho xem các đơn còn nợ.
- Có thể ghi nhận thanh toán cho đơn được chọn; không tự phân bổ mơ hồ.

---

# PHẦN B – QUẢN LÝ THU/CHI (CASHBOOK)

## 6. Mục tiêu và phạm vi

Đây là sổ thu/chi phục vụ vận hành cửa hàng, không phải phần mềm kế toán theo chuẩn doanh nghiệp hoặc hệ thống khai báo thuế.

Chủ tiệm cần biết:
- Hôm nay/tháng này thu được bao nhiêu tiền.
- Hôm nay/tháng này đã chi bao nhiêu.
- Thu/chi theo từng loại là bao nhiêu.
- Tiền thực thu còn lại sau các khoản chi được ghi nhận là bao nhiêu.
- Giao dịch nào đến từ thanh toán đơn hàng, giao dịch nào là khoản thu/chi khác.

## 7. Phân biệt nguồn thu

Các khoản thu cần phân loại rõ:

1. **Thu từ thanh toán đơn hàng:** phát sinh từ Payment hợp lệ.
2. **Thu khác:** khoản tiền cửa hàng nhận ngoài thanh toán đơn, ví dụ thu bồi thường, thu thanh lý vật dụng, thu khác.
3. **Thu hoàn/điều chỉnh:** các khoản đảo hoặc điều chỉnh phải có liên kết và không được cộng nhầm thành doanh thu.

Không tạo bản ghi thu tiền mặt thứ hai khi đã có Payment. Payment là nguồn dữ liệu gốc cho khoản thu từ đơn hàng. Cashbook chỉ tổng hợp hoặc tham chiếu Payment, tránh double-count.

## 8. Phân loại khoản chi

Cần có danh mục chi phí mặc định, có thể tùy chỉnh theo cửa hàng:
- Tiền thuê mặt bằng.
- Điện.
- Nước.
- Hóa chất/nước giặt/nước xả.
- Bao bì, túi, móc, vật tư.
- Lương và phụ cấp.
- Bảo trì/sửa chữa máy giặt, máy sấy.
- Vận chuyển/giao nhận.
- Marketing/quảng cáo.
- Chi phí khác.

Yêu cầu:
- Chủ tiệm có thể thêm/sửa/ẩn danh mục chi.
- Không xóa danh mục đã được giao dịch sử dụng; chỉ cho ngừng sử dụng.
- Mỗi khoản chi gồm số tiền, danh mục, ngày chi, phương thức chi, người nhận/đơn vị nhận tùy chọn, ghi chú và ảnh hóa đơn/chứng từ nếu hệ thống đã có hỗ trợ upload.
- Số tiền phải lớn hơn 0.
- Cho phép sửa/hủy theo quyền; thay đổi phải có audit trail.
- Nếu khoản chi đã được chốt/báo cáo, không xóa vật lý; dùng trạng thái hủy hoặc giao dịch đảo.

## 9. Các màn hình thu/chi

### 9.1. Tổng quan thu/chi

Bộ lọc:
- Hôm nay.
- 7 ngày.
- Tháng này.
- Tháng trước.
- Tùy chọn khoảng ngày.

Chỉ số:
- Tổng thu từ thanh toán đơn.
- Thu khác.
- Tổng chi.
- Hoàn tiền.
- Dòng tiền ròng = tổng tiền vào hợp lệ - tổng tiền ra hợp lệ.
- Số giao dịch thu.
- Số giao dịch chi.

Không gọi “lợi nhuận” nếu chưa tính đủ giá vốn, khấu hao, công nợ và các yếu tố kế toán. Dùng “Dòng tiền ròng” hoặc “Thu - Chi”.

### 9.2. Danh sách giao dịch

Một danh sách hợp nhất có thể lọc:
- Tất cả.
- Thu.
- Chi.
- Hoàn tiền.
- Hủy/đảo giao dịch.

Cột/thông tin:
- Ngày.
- Mã giao dịch.
- Loại giao dịch.
- Danh mục.
- Nội dung.
- Phương thức.
- Số tiền.
- Người tạo.
- Nguồn liên quan (đơn hàng/khách hàng nếu có).
- Trạng thái.

### 9.3. Ghi khoản thu khác

Form:
- Số tiền.
- Danh mục thu.
- Ngày thu.
- Phương thức nhận.
- Người nộp/nguồn thu (tùy chọn).
- Ghi chú.
- Tệp đính kèm (nếu có hỗ trợ).

### 9.4. Ghi khoản chi

Form:
- Số tiền.
- Danh mục chi.
- Ngày chi.
- Phương thức chi.
- Người nhận/nhà cung cấp (tùy chọn).
- Ghi chú.
- Tệp đính kèm (nếu có hỗ trợ).

### 9.5. Báo cáo

- Thu theo ngày/tháng.
- Chi theo ngày/tháng.
- Chi theo danh mục.
- Thu theo phương thức.
- Dòng tiền ròng theo thời gian.
- Đối chiếu tổng Payment, Refund và khoản thu/chi khác.
- Xuất Excel/CSV nếu dự án đã có hạ tầng export; nếu chưa, triển khai theo convention hiện có.

### 9.6. Số dư tiền theo phương thức – phạm vi an toàn

Có thể tổng hợp dòng tiền theo phương thức (tiền mặt/chuyển khoản/thẻ), nhưng không được tự khẳng định đó là số dư tài khoản ngân hàng thực tế.
- Số dư đầu kỳ chỉ được hỗ trợ nếu có nghiệp vụ nhập số dư đầu kỳ rõ ràng.
- Số dư ước tính = số dư đầu kỳ + thu - chi - hoàn tiền theo phương thức.
- Phải ghi nhãn “Số dư theo sổ” hoặc “Ước tính”, không phải số dư ngân hàng đã đối soát.
- Không triển khai quản lý ca thu ngân bắt buộc trong MVP.

---

# PHẦN C – LOYALTY: LƯỢT GIẶT, CHI TIÊU VÀ ĐIỂM

## 10. Mục tiêu

Mỗi khách hàng có lịch sử tích lũy minh bạch:
- Số lần giặt đủ điều kiện.
- Tổng khối lượng giặt (nếu có dữ liệu).
- Tổng chi tiêu đủ điều kiện.
- Điểm hiện có.
- Phần thưởng/voucher đang có.
- Lịch sử cộng/trừ/điều chỉnh.

Không chỉ lưu một trường tổng lượt hoặc tổng điểm. Phải có ledger giao dịch để truy vết và đảo giao dịch khi cần.

## 11. Định nghĩa lượt giặt

Thiết kế hỗ trợ nhiều cách tính, cấu hình theo từng chương trình:
- Theo đơn hàng hoàn thành: một đơn đủ điều kiện = một lượt.
- Theo dịch vụ trong đơn: mỗi dịch vụ đủ điều kiện = một lượt.
- Theo số kg: mỗi ngưỡng kg được tính một lượt hoặc một đơn vị tích lũy.
- Theo giá trị: đạt mức chi tiêu đủ điều kiện được tính lượt.

**Mặc định đề xuất:** tính một lượt theo đơn hàng hoàn thành, không phụ thuộc số dòng dịch vụ. Chương trình có thể giới hạn theo dịch vụ hoặc nhóm dịch vụ.

Quy tắc:
- Đơn bị hủy trước khi hoàn thành không được tính.
- Không tính trùng khi order status event/job được chạy lại.
- Nếu đơn đã hoàn thành bị sửa/hủy/hoàn tiền, cần đánh giá và tạo giao dịch điều chỉnh tương ứng.
- Chỉ tính theo trạng thái nghiệp vụ được xác định là hoàn thành; không mặc định phải thanh toán đủ nếu cửa hàng cho phép giao hàng trước khi thu đủ. Mỗi chương trình phải có tùy chọn điều kiện “đã thanh toán đủ” nếu cần.
- Phải ghi rõ order nào tạo ra lượt.

## 12. Điểm thưởng

Cho phép cấu hình theo cửa hàng:
- Ví dụ: mỗi 10.000đ thực thu đủ điều kiện = 1 điểm.
- Có thể cấu hình mức quy đổi và làm tròn.
- Có thể cấu hình chỉ cộng điểm khi thanh toán đủ hoặc cộng theo phần tiền thực thu. Chọn một chính sách nhất quán cho mỗi chương trình.
- Điểm đổi thành giảm tiền hoặc phần thưởng được định nghĩa.
- Không cho số dư điểm âm.
- Không sửa trực tiếp số dư; mọi thay đổi phải là LoyaltyTransaction.
- Giao dịch cộng điểm phải idempotent theo nguồn phát sinh.
- Khi hoàn tiền/hủy đơn, tạo giao dịch trừ/đảo điểm tương ứng; nếu điểm đã sử dụng thì áp dụng chính sách xử lý nợ điểm được định nghĩa rõ, không âm thầm xóa lịch sử.

## 13. Hồ sơ Loyalty của khách hàng

Trong chi tiết khách hàng, tạo khu vực “Ưu đãi & tích lũy”:
- Tổng lượt giặt đủ điều kiện.
- Tiến trình từng chương trình đang tham gia.
- Điểm khả dụng.
- Voucher/phần thưởng khả dụng.
- Lịch sử nhận thưởng.
- Lịch sử đổi thưởng.
- Lịch sử điều chỉnh và lý do.

Nhân viên không được tự ý chỉnh số điểm/lượt trực tiếp. Nếu cho phép điều chỉnh thủ công, phải có quyền riêng, lý do bắt buộc, audit và ledger adjustment.

---

# PHẦN D – PROMOTION & REWARD ENGINE

## 14. Nguyên tắc thiết kế

Không viết cứng riêng từng chương trình khuyến mãi. Xây dựng cấu trúc cấu hình theo:

**Promotion = Điều kiện (Conditions) + Phần thưởng (Rewards) + Quy tắc áp dụng (Rules) + Thời hạn (Schedule).**

Không cần xây dựng một ngôn ngữ biểu thức tùy ý. Dùng các loại condition/reward được hệ thống hỗ trợ, có validation và có thể mở rộng.

## 15. Các loại điều kiện cần hỗ trợ

Thiết kế theo nhóm; MVP triển khai các nhóm ưu tiên trước:

### 15.1. Điều kiện theo lượt
- Đủ N đơn hàng/lượt giặt.
- Đủ N lần sử dụng một dịch vụ hoặc nhóm dịch vụ.
- Theo chu kỳ: đạt mốc 10, 20, 30 lần.
- Tùy chọn reset tiến trình sau khi nhận thưởng hoặc tiếp tục tích lũy.

### 15.2. Điều kiện theo chi tiêu
- Tổng tiền đơn hàng đủ điều kiện trong khoảng thời gian.
- Tổng tiền thực thu.
- Giá trị một đơn hàng tối thiểu.
- Tổng chi tiêu trong chu kỳ.
- Có lựa chọn tính trước/sau giảm giá và chính sách thanh toán.

### 15.3. Điều kiện theo khối lượng/số lượng
- Tổng kg giặt.
- Kg tối thiểu trong một đơn.
- Số lượng sản phẩm.
- Số lần dùng dịch vụ.

### 15.4. Điều kiện theo dịch vụ
- Dịch vụ cụ thể.
- Nhóm dịch vụ.
- Kết hợp nhiều dịch vụ.
- Không áp dụng cho dịch vụ bị loại trừ.

### 15.5. Điều kiện theo khách hàng
- Khách mới/đơn đầu tiên.
- Khách hiện hữu.
- Nhóm khách hàng hoặc hạng thành viên nếu có.
- Ngày sinh nhật/tháng sinh nhật nếu hồ sơ có ngày sinh và khách đã cung cấp.
- Khách được giới thiệu/khách giới thiệu.

### 15.6. Điều kiện theo thời gian
- Ngày bắt đầu/kết thúc.
- Ngày trong tuần.
- Khung giờ.
- Ngày lễ/sự kiện do chủ tiệm tự cấu hình.
- Giới hạn theo số lượng phần thưởng hoặc ngân sách nếu triển khai được an toàn.

## 16. Các loại phần thưởng

MVP nên hỗ trợ:
1. Giảm phần trăm, có mức giảm tối đa.
2. Giảm số tiền cố định.
3. Miễn phí một dịch vụ được chỉ định.
4. Miễn phí tối đa N kg.
5. Tặng thêm N kg.
6. Tặng điểm.
7. Cấp voucher giảm tiền/giảm phần trăm.
8. Miễn phí dịch vụ trong giới hạn giá trị hoặc khối lượng.

Phase sau có thể thêm:
- Nâng cấp dịch vụ.
- Combo giá cố định.
- Tặng dịch vụ khác.
- Hạng thành viên và quyền lợi theo hạng.
- Giới thiệu bạn bè.

Mỗi reward phải quy định rõ:
- Phạm vi áp dụng.
- Giá trị hoặc số lượng.
- Giới hạn tối đa.
- Hạn sử dụng.
- Số lần được nhận/sử dụng.
- Có cho cộng dồn hay không.
- Có áp dụng cùng promotion khác không.

## 17. Các mẫu chương trình phải tạo được

Hệ thống phải cấu hình được ít nhất các trường hợp sau mà không sửa code:

1. **Mua 10 tặng 1:** Giặt đủ 10 lần, nhận một lượt miễn phí tối đa 6kg dịch vụ giặt thường.
2. **Chi tiêu tích lũy:** Chi tiêu đủ 2.000.000đ trong 30 ngày, nhận voucher 100.000đ cho đơn tiếp theo từ 200.000đ.
3. **Khuyến mãi theo ngày:** Thứ 2–4 giảm 15% dịch vụ giặt sấy, tối đa 50.000đ/đơn.
4. **Khách mới:** Đơn đủ điều kiện đầu tiên giảm 20%, tối đa 30.000đ.
5. **Khuyến mãi theo kg:** Đơn giặt từ 10kg được tặng thêm 2kg hoặc giảm một khoản cố định.
6. **Theo dịch vụ:** Dùng dịch vụ giặt hấp đủ 5 lần, tặng một lần giặt hấp.
7. **Sinh nhật:** Voucher trong tháng sinh nhật.
8. **Giới thiệu bạn bè:** Khách cũ giới thiệu khách mới; cấp thưởng khi khách mới có đơn hợp lệ đầu tiên.

Không bắt buộc triển khai toàn bộ loại condition/reward nâng cao trong đợt đầu, nhưng mô hình phải có khả năng mở rộng. Nếu một mẫu chưa được hỗ trợ thì không được hiển thị như thể đã hoạt động.

## 18. Quy tắc sử dụng promotion/reward

Mỗi chương trình cần cấu hình:
- Thời gian hiệu lực.
- Trạng thái Draft/Active/Paused/Expired (hoặc convention tương đương).
- Đối tượng áp dụng.
- Giới hạn số lần nhận trên mỗi khách.
- Giới hạn tổng lượt phát hành nếu cần.
- Hạn sử dụng reward/voucher.
- Mức đơn tối thiểu.
- Dịch vụ được áp dụng/bị loại trừ.
- Có cộng dồn với chương trình khác không.
- Thứ tự ưu tiên hoặc quy tắc chọn chương trình.
- Có tự động áp dụng hay cần nhân viên chọn.
- Có cho phép nhân viên bỏ áp dụng không; nếu có phải lưu lý do.

Không tự động cộng dồn hai khuyến mãi nếu chưa có rule. MVP nên mặc định không cộng dồn các discount trực tiếp; cho phép cấu hình chương trình nào được kết hợp.

## 19. Ví dụ cấu hình “Giặt 10 lần miễn phí 1 lần dưới 6kg”

- Tên: Giặt 10 lần tặng 1 lần.
- Condition: số lượt giặt đủ điều kiện = 10.
- Counting scope: đơn hàng hoàn thành.
- Eligible services: dịch vụ giặt thường.
- Reward: miễn phí dịch vụ giặt thường.
- Free weight limit: 6kg.
- Excess weight: tính tiền theo giá dịch vụ hiện hành.
- Reward expiry: 60 ngày (có thể cấu hình).
- Repeat: sau khi cấp thưởng, tiếp tục tích lũy chu kỳ mới.
- Redemption: mỗi reward chỉ được dùng một lần.
- Chống cấp trùng theo customer + promotion + milestone/period.
- Khi sử dụng, tạo RewardRedemption liên kết order và reward.
- Nếu đơn tạo lượt bị đảo/hủy sau khi reward đã cấp hoặc đã sử dụng, áp dụng chính sách điều chỉnh rõ ràng; không xóa ledger.

---

# PHẦN E – MÔ HÌNH DỮ LIỆU GỢI Ý

## 20. Nguyên tắc

Đây là gợi ý domain, không phải yêu cầu tạo đúng tên bảng nếu repository đã có entity tương đương. Agent phải tái sử dụng và mở rộng model hiện tại, tránh duplicate.

### 20.1. Payment & Cashbook
- `Payment`: giao dịch thu tiền từ đơn.
- `PaymentAllocation` hoặc `PaymentOrder`: phân bổ payment vào order.
- `Refund`: giao dịch hoàn tiền.
- `FinancialTransaction` hoặc `CashbookEntry`: sổ giao dịch thu/chi/hoàn/đảo; nếu Payment và Refund đã là nguồn gốc, entry chỉ nên tham chiếu hoặc được tạo đồng bộ, không nhân đôi số liệu.
- `ExpenseCategory`: danh mục chi.
- `IncomeCategory`: danh mục thu khác.
- `Expense`: khoản chi.
- `OtherIncome`: khoản thu ngoài thanh toán đơn.
- `CashBalanceOpening`: số dư đầu kỳ theo phương thức, nếu triển khai.
- `FinancialAuditLog`: chỉ cần nếu hệ thống hiện tại chưa có audit trail dùng chung.

### 20.2. Loyalty
- `LoyaltyProgram` hoặc cấu hình loyalty theo Company.
- `LoyaltyAccount`: tài khoản tích lũy của Customer.
- `LoyaltyTransaction`: ledger cộng/trừ điểm/lượt/đơn vị tích lũy.
- `CustomerReward`: quyền lợi đã cấp cho khách.
- `RewardRedemption`: lịch sử sử dụng quyền lợi.

### 20.3. Promotion
- `Promotion`: thông tin chương trình, lịch, trạng thái, phạm vi.
- `PromotionCondition`: điều kiện.
- `PromotionReward`: phần thưởng.
- `PromotionUsage`: lịch sử chương trình được áp dụng.
- `PromotionProgress`: tiến trình tích lũy nếu cần tối ưu; phải có thể đối chiếu/rebuild từ ledger.
- `CustomerVoucher`: voucher cấp cho khách nếu không gộp vào CustomerReward.
- `Referral`: quan hệ giới thiệu nếu triển khai referral.

### 20.4. Trường chung quan trọng

Tùy convention repository, cân nhắc:
- `Id`.
- `CompanyId`.
- `CustomerId`/`PartnerId`.
- `OrderId`/`PaymentId`/`PromotionId` liên quan.
- `Amount`/`Quantity`/`Points`/`Count`.
- `Status`.
- `OccurredAt`/`CreatedAt`.
- `CreatedBy`/`UpdatedBy`.
- `Reason`/`Note`.
- `ReferenceType` + `ReferenceId` hoặc FK cụ thể.
- `ReversalOfTransactionId` cho giao dịch đảo.
- `IdempotencyKey` hoặc unique source reference để chống ghi trùng.

Không dùng float/double cho tiền. Dùng decimal/numeric với precision phù hợp convention hiện tại. Lưu thời gian theo UTC và hiển thị theo timezone cửa hàng/người dùng theo chuẩn dự án.

---

# PHẦN F – QUY TẮC NGHIỆP VỤ XUYÊN SUỐT

## 21. Đơn hàng, thanh toán, loyalty và promotion

Agent phải đặc tả và test các tình huống:

1. Đơn mới tạo nhưng chưa hoàn thành: không tự tính lượt giặt.
2. Đơn hoàn thành: ghi nhận lượt theo điều kiện promotion/loyalty, tối đa một lần cho cùng nguồn.
3. Đơn đã hoàn thành nhưng bị hủy/đảo: tạo adjustment cho lượt/điểm/reward liên quan.
4. Đơn thanh toán một phần: áp dụng chính sách từng chương trình (tính theo hoàn thành hoặc theo thực thu).
5. Đơn được giảm giá: tính điểm/chi tiêu trên gross hay net phải cấu hình rõ; mặc định dùng giá trị sau giảm giá.
6. Đơn dùng voucher: không được vừa ghi nhận giảm giá vừa ghi nhận reward hai lần.
7. Đơn được miễn phí một phần kg/dịch vụ: chỉ tính phần được quy định là eligible.
8. Đơn được sửa sau khi hoàn thành: tính delta và tạo adjustment, không xóa lịch sử.
9. Đơn bị xử lý lại event/job: không cấp trùng lượt/điểm/voucher.
10. Khách có nhiều chương trình cùng lúc: áp dụng stacking/priority rules.
11. Khách dùng reward: reward phải chuyển trạng thái đã sử dụng và liên kết order.
12. Reward hết hạn: không thể sử dụng.
13. Promotion bị pause/expired: không cấp quyền lợi mới; quyền lợi đã cấp xử lý theo cấu hình.
14. Refund một phần/toàn phần: tính lại các chỉ số đủ điều kiện theo chính sách.
15. Xóa/ẩn Customer hoặc Service: không làm mất lịch sử giao dịch.

## 22. Các định nghĩa số liệu báo cáo

Tuyệt đối phân biệt:
- **Giá trị đơn hàng:** giá trị nghiệp vụ của đơn sau chính sách giá/giảm giá theo định nghĩa hiện tại.
- **Tiền thực thu:** tổng payment hợp lệ.
- **Tiền hoàn:** tổng refund hợp lệ.
- **Công nợ:** số tiền còn phải thu.
- **Thu khác:** tiền vào không đến từ payment đơn hàng.
- **Chi:** khoản chi vận hành.
- **Dòng tiền ròng:** tiền vào hợp lệ - tiền ra hợp lệ.
- **Điểm/lượt đã cấp:** số phát sinh trong loyalty ledger.
- **Điểm/lượt khả dụng:** số dư sau cộng/trừ/đảo và các quyền lợi đã sử dụng/hết hạn.

Không dùng tổng giá trị đơn hàng làm số tiền mặt đã thu. Không cộng Payment vào Cashbook lần thứ hai.

---

# PHẦN G – PHÂN QUYỀN VÀ AUDIT

## 23. Phân quyền

Tôn trọng hệ thống permission hiện tại. Khảo sát trước khi thêm permission mới.

Các quyền nghiệp vụ cần có (tên code theo convention dự án):
- Xem tổng quan thu/chi.
- Xem giao dịch tài chính.
- Tạo khoản thu khác.
- Tạo khoản chi.
- Sửa/hủy khoản chi/thu khác.
- Ghi nhận thanh toán.
- Hủy payment.
- Hoàn tiền.
- Xem công nợ.
- Quản lý danh mục thu/chi.
- Xem loyalty khách hàng.
- Điều chỉnh điểm/lượt thủ công.
- Quản lý promotion.
- Áp dụng reward/voucher.
- Xem báo cáo.

Owner/UserRoot của một Company có đầy đủ quyền trong Company theo cơ chế hiện tại. Nhân viên chỉ được quyền theo permission được cấp. Backend là nơi enforce quyền cuối cùng.

Không bắt buộc có phê duyệt hai cấp hoặc quy trình kế toán/thu ngân nhiều tầng. Các thao tác nhạy cảm cần xác nhận và audit, không mặc định cần approval workflow.

## 24. Audit trail

Các thao tác phải lưu được:
- Ai thực hiện.
- Thời điểm.
- Hành động.
- Đối tượng liên quan.
- Giá trị trước/sau nếu sửa.
- Lý do khi hủy/đảo/điều chỉnh.
- Tham chiếu giao dịch gốc.

Đặc biệt audit: payment, refund, expense, other income, loyalty adjustment, reward redemption, promotion changes.

---

# PHẦN H – UI/UX VÀ CÁC MÀN HÌNH

## 25. Menu đề xuất

Không làm menu quá sâu. Có thể tổ chức:
- **Tài chính**
  - Tổng quan thu/chi
  - Giao dịch
  - Khoản chi
  - Danh mục thu/chi
  - Công nợ
- **Khách hàng**
  - Danh sách/chi tiết khách
  - Lịch sử tích lũy và ưu đãi
- **Khuyến mãi**
  - Chương trình
  - Voucher/phần thưởng
  - Lịch sử sử dụng

Nếu menu hiện tại có cấu trúc khác, tích hợp theo convention sẵn có.

## 26. Màn hình bắt buộc

1. Tổng quan tài chính.
2. Danh sách giao dịch thu/chi.
3. Tạo/sửa khoản chi.
4. Tạo/sửa khoản thu khác.
5. Danh mục thu/chi.
6. Chi tiết công nợ khách.
7. Chi tiết payment và lịch sử payment.
8. Danh sách chương trình khuyến mãi.
9. Tạo/sửa chương trình theo wizard hoặc form dễ hiểu.
10. Chi tiết chương trình và tiến trình.
11. Chi tiết khách hàng – tab tích lũy/ưu đãi.
12. Lịch sử reward/voucher và redemption.

## 27. UX tạo Promotion

Dùng wizard hoặc form chia bước:
1. Thông tin chương trình: tên, mô tả, trạng thái, thời gian.
2. Điều kiện: chọn loại điều kiện, giá trị, dịch vụ/nhóm dịch vụ, chu kỳ.
3. Phần thưởng: chọn loại reward và giá trị.
4. Quy tắc: hạn sử dụng, giới hạn, cộng dồn, số lần dùng.
5. Xem trước tóm tắt bằng ngôn ngữ tự nhiên.
6. Lưu nháp/kích hoạt.

Ví dụ preview:
“Khách hoàn thành 10 đơn có dịch vụ Giặt thường sẽ nhận 1 lượt miễn phí tối đa 6kg. Phần vượt quá 6kg tính theo giá hiện hành. Phần thưởng có hạn dùng 60 ngày.”

Form phải validate điều kiện không hợp lệ, ví dụ:
- Số lượt phải > 0.
- Giảm phần trăm trong khoảng hợp lệ.
- Số tiền/khối lượng không âm.
- Ngày kết thúc không trước ngày bắt đầu.
- Không cho cấu hình reward thiếu phạm vi áp dụng.
- Không cho kích hoạt chương trình chưa đủ cấu hình.

---

# PHẦN I – API, VALIDATION VÀ TÍNH TOÀN VẸN

## 28. API

Agent thiết kế API theo style hiện tại (REST/ABP/MediatR/controller/service tùy repository). Không áp đặt route mẫu nếu dự án có convention riêng.

Nhóm API tối thiểu:
- Payment: create/list/detail/cancel.
- Refund: create/list/detail.
- Debt: customer summary, outstanding orders, history.
- Cashbook: dashboard, transactions, other income, expenses, categories.
- Loyalty: customer summary, transactions, manual adjustment (permission riêng).
- Promotion: CRUD, activate/pause, validate/apply, progress, usage.
- Reward: list available, redeem, history.

Mọi endpoint cần:
- Authorization.
- Tenant scope.
- Validation.
- Pagination/filter/sort cho danh sách.
- Error response nhất quán.
- Không lộ dữ liệu Company khác.
- Kiểm tra trạng thái hiện tại trước khi chuyển trạng thái.

## 29. Tính toàn vẹn và concurrency

- Dùng database transaction cho payment allocation, refund, ledger, reward redemption.
- Dùng optimistic concurrency/row version nếu dự án đã có convention.
- Đảm bảo không thể redeem một reward hai lần do double click/concurrent request.
- Đảm bảo không cấp một milestone reward nhiều lần do event retry.
- Dùng unique constraint/index phù hợp để chống duplicate.
- Tiền, điểm, lượt phải được tính bằng decimal/integer phù hợp; không dùng floating point cho tiền.
- Không tin số tiền giảm giá/total từ client; backend tính hoặc xác minh theo dữ liệu gốc.
- Không để cập nhật trạng thái Order và ghi ledger bị lệch nhau khi một bước thất bại.

---

# PHẦN J – ACCEPTANCE CRITERIA / TEST CASE

## 30. Payment

- Tạo được payment tiền mặt/chuyển khoản/thẻ/khác.
- Thanh toán một phần và nhiều lần đúng số dư.
- Không cho thu vượt công nợ trong MVP.
- Hủy payment tạo reversal và giữ lịch sử.
- Refund một phần/toàn phần đúng giới hạn.
- Công nợ cập nhật đúng.
- Payment không bị tính trùng trong báo cáo thu.

## 31. Cashbook

- Tạo khoản chi có danh mục.
- Tạo khoản thu khác.
- Sửa/hủy có audit.
- Tổng thu, chi, refund, dòng tiền ròng đúng theo filter ngày.
- Payment chỉ được tính một lần.
- Lọc theo danh mục, phương thức, người tạo, khoảng thời gian.
- Không hiển thị số dư ngân hàng như dữ liệu đã đối soát nếu không có tích hợp.

## 32. Loyalty & Promotion

- Đơn hoàn thành tạo đúng lượt, không trùng khi retry.
- Đơn hủy/đảo điều chỉnh lượt/điểm theo rule.
- Tạo được chương trình 10 + 1 miễn phí tối đa 6kg.
- Khi đủ 10 lượt, cấp reward đúng một lần.
- Reward hết hạn không redeem được.
- Redeem reward tạo lịch sử và liên kết order.
- Khách có thể theo dõi tiến trình.
- Tạo được promotion giảm phần trăm, giảm tiền, miễn phí dịch vụ, voucher.
- Các điều kiện dịch vụ, kg, chi tiêu và thời gian được kiểm tra ở backend.
- Chương trình pause/expired không cấp reward mới.
- Không cộng dồn khuyến mãi trái rule.
- Loyalty ledger không bị âm hoặc duplicate.

## 33. Multi-tenant & Security

- Tenant A không đọc/sửa/xóa dữ liệu tài chính, khách hàng, loyalty, promotion của Tenant B.
- Thay CompanyId trong request không thể truy cập tenant khác.
- Background job/event consumer xử lý đúng tenant.
- Report/export cũng cách ly.
- User thiếu permission không thực hiện được hành động dù gọi API trực tiếp.
- Owner có quyền trong đúng Company theo cơ chế hiện tại.

## 34. Responsive & usability

- Dùng được trên desktop, tablet, mobile.
- Form thu/chi và thanh toán thao tác nhanh trên mobile.
- Không có bảng tràn ngang gây khó sử dụng.
- Trạng thái, tiền, công nợ và reward dễ hiểu.
- Các thao tác hủy/hoàn tiền/đổi thưởng có xác nhận rõ ràng.

---

# PHẦN K – THỨ TỰ TRIỂN KHAI

## 35. Phase 0 – Khảo sát và thiết kế

- Audit code và database hiện tại.
- Lập mapping entity/API/UI hiện có.
- Xác định phần cần tái sử dụng, mở rộng, sửa hoặc tạo mới.
- Viết migration plan và test plan.
- Không phá dữ liệu cũ.

## 36. Phase 1 – Payment & công nợ

- Hoàn thiện payment nhiều lần/partial.
- Hủy payment và refund đúng nghiệp vụ.
- Công nợ khách hàng.
- Lịch sử thanh toán.
- Test và report.

## 37. Phase 2 – Cashbook thu/chi

- Danh mục thu/chi.
- Ghi thu khác, ghi chi.
- Tích hợp Payment/Refund vào sổ tổng hợp không duplicate.
- Dashboard thu/chi và báo cáo.
- Test đối chiếu.

## 38. Phase 3 – Loyalty cơ bản

- Loyalty account/ledger.
- Đếm lượt giặt.
- Tích điểm theo thực thu hoặc chính sách cấu hình.
- Hồ sơ tích lũy khách hàng.
- Chống cấp trùng và reversal.

## 39. Phase 4 – Promotion MVP

- Promotion condition/reward framework.
- Chương trình 10 + 1.
- Giảm phần trăm/giảm tiền.
- Miễn phí dịch vụ/khối lượng.
- Voucher cơ bản.
- Áp dụng/redeem và lịch sử.
- Test các rule kết hợp.

## 40. Phase 5 – Mở rộng

- Chi tiêu tích lũy theo chu kỳ.
- Khuyến mãi theo ngày/giờ/sinh nhật.
- Combo.
- Referral.
- Hạng thành viên.
- Giới hạn ngân sách/chiến dịch nâng cao nếu có nhu cầu thực tế.

Có thể điều chỉnh thứ tự theo phụ thuộc trong repository, nhưng không được bỏ qua kiểm thử dữ liệu tài chính và tenant isolation.

---

# PHẦN L – NHỮNG ĐIỀU KHÔNG ĐƯỢC LÀM

1. Không tích hợp thanh toán online trong phạm vi này.
2. Không bắt buộc mở/đóng ca thu ngân.
3. Không xây quy trình duyệt nhiều cấp như doanh nghiệp lớn.
4. Không biến Cashbook thành phần mềm kế toán/khai thuế đầy đủ.
5. Không chỉ lưu tổng điểm/tổng lượt mà không có ledger.
6. Không xóa vật lý payment/refund/expense/loyalty transaction đã phát sinh.
7. Không ghi nhận Payment hai lần vào Cashbook.
8. Không tính giá trị đơn hàng là tiền đã thu.
9. Không cấp reward nhiều lần khi retry.
10. Không hard-code duy nhất chương trình “10 lần tặng 1”.
11. Không tạo một bộ rule engine quá phức tạp hoặc cho phép thực thi script tùy ý.
12. Không sửa kiến trúc hiện tại một cách không cần thiết.
13. Không tự ý thay đổi nghiệp vụ Order/Service đang hoạt động nếu chưa phân tích ảnh hưởng và migration.
14. Không hoàn thành chỉ phần backend hoặc chỉ dựng UI; yêu cầu là end-to-end.

---

# 41. Kết quả cuối cùng AI Agent phải bàn giao

1. Code Backend hoàn chỉnh.
2. Code Frontend hoàn chỉnh, responsive.
3. Database migrations và index/constraint cần thiết.
4. Permission codes và seed/update tương ứng.
5. Unit/integration tests.
6. Dữ liệu seed danh mục thu/chi mặc định nếu phù hợp convention.
7. Tài liệu mô tả nghiệp vụ sau triển khai.
8. Danh sách API và ví dụ request/response.
9. Hướng dẫn migration/deploy.
10. Báo cáo đối chiếu yêu cầu: Done / Partial / Not done.
11. Các giả định nghiệp vụ và giới hạn còn lại.

**Tiêu chí hoàn thành:** Chủ cửa hàng có thể quản lý tiền thu từ đơn, khoản thu khác, khoản chi, công nợ khách, số lần giặt, điểm thưởng, chương trình khuyến mãi và quyền lợi khách hàng trong cùng hệ thống; dữ liệu chính xác, có lịch sử truy vết, không trùng giao dịch, cách ly tenant và sử dụng thuận tiện trên điện thoại.

namespace Infrastucture.Rendering.Printing;

/// <summary>Template mặc định (global) cho laundry_invoice — dùng khi seed lần đầu.</summary>
public static class DefaultLaundryInvoiceTemplate
{
    public const string Content = """
<div class="doc">
  <div class="doc-header">
    <div>
      <h1>{{ o.company.name }}</h1>
      <div class="muted">{{ o.company.address }}</div>
      <div class="muted">ĐT: {{ o.company.phone }}</div>
    </div>
    <div class="right">
      <h2>{{ o.invoice.title }}</h2>
      <div class="muted">Mã: {{ o.invoice.code }}</div>
      <div class="muted">Ngày: {{ fmt_date o.invoice.orderDate "dd/MM/yyyy HH:mm" }}</div>
    </div>
  </div>

  <div><strong>Khách hàng:</strong> {{ o.customer.displayName }}</div>
  <div class="muted">{{ o.customer.phone }} — {{ o.customer.address }}</div>

  <table class="items">
    <thead>
      <tr>
        <th class="center">STT</th>
        <th>Dịch vụ</th>
        <th class="right">SL</th>
        <th class="right">Đơn giá</th>
        <th class="right">Thành tiền</th>
      </tr>
    </thead>
    <tbody>
    {{ for line in o.lines }}
      <tr>
        <td class="center">{{ line.index }}</td>
        <td>{{ line.name }}</td>
        <td class="right">{{ line.quantity }} {{ line.unit }}</td>
        <td class="right">{{ line.unitPrice | money }}</td>
        <td class="right">{{ line.totalPrice | money }}</td>
      </tr>
    {{ end }}
    </tbody>
  </table>

  <table class="totals">
    <tr>
      <td>Tổng tiền</td>
      <td class="right total-strong">{{ o.invoice.totalAmount | money }}</td>
    </tr>
    <tr>
      <td>Đã thanh toán</td>
      <td class="right">{{ o.invoice.paidAmount | money }}</td>
    </tr>
    <tr>
      <td>Còn lại</td>
      <td class="right">{{ o.invoice.remainingAmount | money }}</td>
    </tr>
  </table>

  {{ if o.invoice.notes }}<div class="muted">Ghi chú: {{ o.invoice.notes }}</div>{{ end }}
</div>
""";
}

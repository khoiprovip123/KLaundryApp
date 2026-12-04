using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Orders.Abstractions;
using Application.Orders.Queries;
using Application.Payments.Commands;
using LHK.Share.Exceptions;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Rule chọn khách của phiếu thu (CreatePaymentCommand.ResolvePartnerId):
/// không gửi → lấy từ đơn; gửi khác khách của đơn → chặn (PARTNER_MISMATCH).
/// </summary>
public class PaymentPartnerRuleTests
{
    [Fact]
    public void Resolve_Derives_From_Order_When_Request_Empty()
    {
        var orderPartner = Guid.NewGuid();

        Assert.Equal(orderPartner, CreatePaymentCommand.ResolvePartnerId(null, orderPartner));
    }

    [Fact]
    public void Resolve_Keeps_Client_Value_When_Matches_Order()
    {
        var orderPartner = Guid.NewGuid();

        Assert.Equal(orderPartner, CreatePaymentCommand.ResolvePartnerId(orderPartner, orderPartner));
    }

    [Fact]
    public void Resolve_Throws_On_Mismatch()
    {
        var ex = Assert.Throws<UserFriendlyException>(
            () => CreatePaymentCommand.ResolvePartnerId(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal("PARTNER_MISMATCH", ex.Code);
    }

    [Fact]
    public void Resolve_Allows_WalkIn_Order_Without_Partner()
    {
        // Đơn vãng lai không có khách, client cũng không gửi → phiếu thu không gắn khách.
        Assert.Null(CreatePaymentCommand.ResolvePartnerId(null, null));
    }

    [Fact]
    public void Resolve_Allows_Client_Partner_For_WalkIn_Order()
    {
        var clientPartner = Guid.NewGuid();

        Assert.Equal(clientPartner, CreatePaymentCommand.ResolvePartnerId(clientPartner, null));
    }
}

/// <summary>GetOrderById trả null (không throw) khi không tìm thấy — controller map 404.</summary>
public class GetOrderByIdQueryTests
{
    private class StubOrderReadService : IOrderReadService
    {
        public OrderDto? Found { get; init; }

        public Task<PagedResult<OrderDto>> GetOrdersAsync(int limit, int offset, Guid? partnerId,
            string? search, string? status, DateTime? dateFrom, DateTime? dateTo,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<OrderDto?> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken)
            => Task.FromResult(Found);

        public Task<OrderPrintDto?> GetOrderPrintDataAsync(Guid orderId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    [Fact]
    public async Task Handler_Returns_Null_When_Not_Found()
    {
        var handler = new GetOrderByIdQueryHandler(new StubOrderReadService { Found = null });

        var result = await handler.Handle(new GetOrderByIdQuery { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handler_Passes_Through_Found_Order()
    {
        var dto = new OrderDto { Id = Guid.NewGuid() };
        var handler = new GetOrderByIdQueryHandler(new StubOrderReadService { Found = dto });

        var result = await handler.Handle(new GetOrderByIdQuery { Id = dto.Id }, CancellationToken.None);

        Assert.Same(dto, result);
    }
}

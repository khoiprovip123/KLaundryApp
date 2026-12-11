using Application.DTOs;
using Application.Finance.Abstractions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Finance.Queries
{
    public class GetCashbookDashboardQuery : IRequest<CashbookDashboardDto>
    {
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
    }

    public class GetCashbookDashboardQueryHandler : IRequestHandler<GetCashbookDashboardQuery, CashbookDashboardDto>
    {
        private readonly IFinanceReadService _readService;

        public GetCashbookDashboardQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<CashbookDashboardDto> Handle(GetCashbookDashboardQuery request, CancellationToken cancellationToken)
            => _readService.GetDashboardAsync(request.DateFrom, request.DateTo, cancellationToken);
    }

    public class GetCashbookTransactionsQuery : IRequest<PagedResult<CashbookTransactionDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        /// <summary>"in" | "out" | "all".</summary>
        public string? Direction { get; set; }
        /// <summary>"payment" | "refund" | "expense" | "other_income" | "all".</summary>
        public string? SourceType { get; set; }
        public Guid? CategoryId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Search { get; set; }
    }

    public class GetCashbookTransactionsQueryHandler : IRequestHandler<GetCashbookTransactionsQuery, PagedResult<CashbookTransactionDto>>
    {
        private readonly IFinanceReadService _readService;

        public GetCashbookTransactionsQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<PagedResult<CashbookTransactionDto>> Handle(GetCashbookTransactionsQuery request, CancellationToken cancellationToken)
            => _readService.GetTransactionsAsync(request.Limit, request.Offset, request.Direction, request.SourceType,
                request.CategoryId, request.DateFrom, request.DateTo, request.Search, cancellationToken);
    }

    public class GetFinanceCategoriesQuery : IRequest<PagedResult<FinanceCategoryDto>>
    {
        /// <summary>"expense" | "income" | null (tất cả).</summary>
        public string? Kind { get; set; }
    }

    public class GetFinanceCategoriesQueryHandler : IRequestHandler<GetFinanceCategoriesQuery, PagedResult<FinanceCategoryDto>>
    {
        private readonly IFinanceReadService _readService;

        public GetFinanceCategoriesQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<PagedResult<FinanceCategoryDto>> Handle(GetFinanceCategoriesQuery request, CancellationToken cancellationToken)
            => _readService.GetCategoriesAsync(request.Kind, cancellationToken);
    }

    public class GetExpensesQuery : IRequest<PagedResult<ExpenseDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        public Guid? CategoryId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Search { get; set; }
    }

    public class GetExpensesQueryHandler : IRequestHandler<GetExpensesQuery, PagedResult<ExpenseDto>>
    {
        private readonly IFinanceReadService _readService;

        public GetExpensesQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<PagedResult<ExpenseDto>> Handle(GetExpensesQuery request, CancellationToken cancellationToken)
            => _readService.GetExpensesAsync(request.Limit, request.Offset, request.CategoryId, request.DateFrom, request.DateTo, request.Search, cancellationToken);
    }

    public class GetOtherIncomesQuery : IRequest<PagedResult<OtherIncomeDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        public Guid? CategoryId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Search { get; set; }
    }

    public class GetOtherIncomesQueryHandler : IRequestHandler<GetOtherIncomesQuery, PagedResult<OtherIncomeDto>>
    {
        private readonly IFinanceReadService _readService;

        public GetOtherIncomesQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<PagedResult<OtherIncomeDto>> Handle(GetOtherIncomesQuery request, CancellationToken cancellationToken)
            => _readService.GetOtherIncomesAsync(request.Limit, request.Offset, request.CategoryId, request.DateFrom, request.DateTo, request.Search, cancellationToken);
    }

    public class GetDebtorsQuery : IRequest<(List<CustomerDebtDto> Debtors, int Total)>
    {
        public int Limit { get; set; } = 50;
        public int Offset { get; set; }
        public string? Search { get; set; }
    }

    public class GetDebtorsQueryHandler : IRequestHandler<GetDebtorsQuery, (List<CustomerDebtDto>, int)>
    {
        private readonly IFinanceReadService _readService;

        public GetDebtorsQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<(List<CustomerDebtDto>, int)> Handle(GetDebtorsQuery request, CancellationToken cancellationToken)
            => _readService.GetDebtorsAsync(request.Limit, request.Offset, request.Search, cancellationToken);
    }

    public class GetCustomerDebtQuery : IRequest<CustomerDebtDto?>
    {
        public Guid PartnerId { get; set; }
    }

    public class GetCustomerDebtQueryHandler : IRequestHandler<GetCustomerDebtQuery, CustomerDebtDto?>
    {
        private readonly IFinanceReadService _readService;

        public GetCustomerDebtQueryHandler(IFinanceReadService readService) => _readService = readService;

        public Task<CustomerDebtDto?> Handle(GetCustomerDebtQuery request, CancellationToken cancellationToken)
            => _readService.GetCustomerDebtAsync(request.PartnerId, cancellationToken);
    }
}

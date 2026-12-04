using Application.DTOs;
using Application.Loyalty.Abstractions;
using Application.Promotions.Abstractions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Promotions.Queries
{
    public class GetPromotionsQuery : IRequest<PagedResult<PromotionDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        public string? Status { get; set; }
        public string? Search { get; set; }
    }

    public class GetPromotionsQueryHandler : IRequestHandler<GetPromotionsQuery, PagedResult<PromotionDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetPromotionsQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<PagedResult<PromotionDto>> Handle(GetPromotionsQuery request, CancellationToken cancellationToken)
            => _readService.GetPromotionsAsync(request.Limit, request.Offset, request.Status, request.Search, cancellationToken);
    }

    public class GetPromotionByIdQuery : IRequest<PromotionDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetPromotionByIdQueryHandler : IRequestHandler<GetPromotionByIdQuery, PromotionDto?>
    {
        private readonly IPromotionReadService _readService;

        public GetPromotionByIdQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<PromotionDto?> Handle(GetPromotionByIdQuery request, CancellationToken cancellationToken)
            => _readService.GetPromotionByIdAsync(request.Id, cancellationToken);
    }

    public class GetAvailableRewardsQuery : IRequest<List<CustomerRewardDto>>
    {
        public Guid PartnerId { get; set; }
    }

    public class GetAvailableRewardsQueryHandler : IRequestHandler<GetAvailableRewardsQuery, List<CustomerRewardDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetAvailableRewardsQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<List<CustomerRewardDto>> Handle(GetAvailableRewardsQuery request, CancellationToken cancellationToken)
            => _readService.GetAvailableRewardsAsync(request.PartnerId, cancellationToken);
    }

    public class GetCustomerRewardsQuery : IRequest<List<CustomerRewardDto>>
    {
        public Guid PartnerId { get; set; }
    }

    public class GetCustomerRewardsQueryHandler : IRequestHandler<GetCustomerRewardsQuery, List<CustomerRewardDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetCustomerRewardsQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<List<CustomerRewardDto>> Handle(GetCustomerRewardsQuery request, CancellationToken cancellationToken)
            => _readService.GetCustomerRewardsAsync(request.PartnerId, cancellationToken);
    }

    public class GetRedemptionsQuery : IRequest<PagedResult<RewardRedemptionDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        public Guid? PartnerId { get; set; }
        public Guid? OrderId { get; set; }
    }

    public class GetRedemptionsQueryHandler : IRequestHandler<GetRedemptionsQuery, PagedResult<RewardRedemptionDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetRedemptionsQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<PagedResult<RewardRedemptionDto>> Handle(GetRedemptionsQuery request, CancellationToken cancellationToken)
            => _readService.GetRedemptionsAsync(request.Limit, request.Offset, request.PartnerId, request.OrderId, cancellationToken);
    }

    public class GetCustomerProgressQuery : IRequest<List<PromotionProgressDto>>
    {
        public Guid PartnerId { get; set; }
    }

    public class GetCustomerProgressQueryHandler : IRequestHandler<GetCustomerProgressQuery, List<PromotionProgressDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetCustomerProgressQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<List<PromotionProgressDto>> Handle(GetCustomerProgressQuery request, CancellationToken cancellationToken)
            => _readService.GetCustomerProgressAsync(request.PartnerId, cancellationToken);
    }

    public class GetApplicableOffersQuery : IRequest<List<ApplicableOfferDto>>
    {
        public Guid OrderId { get; set; }
    }

    public class GetApplicableOffersQueryHandler : IRequestHandler<GetApplicableOffersQuery, List<ApplicableOfferDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetApplicableOffersQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<List<ApplicableOfferDto>> Handle(GetApplicableOffersQuery request, CancellationToken cancellationToken)
            => _readService.GetApplicableOffersAsync(request.OrderId, cancellationToken);
    }

    public class GetPromotionCustomerProgressQuery : IRequest<List<PromotionCustomerProgressDto>>
    {
        public Guid PromotionId { get; set; }
    }

    public class GetPromotionCustomerProgressQueryHandler : IRequestHandler<GetPromotionCustomerProgressQuery, List<PromotionCustomerProgressDto>>
    {
        private readonly IPromotionReadService _readService;

        public GetPromotionCustomerProgressQueryHandler(IPromotionReadService readService) => _readService = readService;

        public Task<List<PromotionCustomerProgressDto>> Handle(GetPromotionCustomerProgressQuery request, CancellationToken cancellationToken)
            => _readService.GetPromotionCustomerProgressAsync(request.PromotionId, cancellationToken);
    }

    // ─── Loyalty queries ───

    public class GetCustomerLoyaltyQuery : IRequest<CustomerLoyaltyDto?>
    {
        public Guid PartnerId { get; set; }
    }

    public class GetCustomerLoyaltyQueryHandler : IRequestHandler<GetCustomerLoyaltyQuery, CustomerLoyaltyDto?>
    {
        private readonly ILoyaltyReadService _readService;

        public GetCustomerLoyaltyQueryHandler(ILoyaltyReadService readService) => _readService = readService;

        public Task<CustomerLoyaltyDto?> Handle(GetCustomerLoyaltyQuery request, CancellationToken cancellationToken)
            => _readService.GetCustomerLoyaltyAsync(request.PartnerId, cancellationToken);
    }

    public class GetLoyaltyProgramQuery : IRequest<LoyaltyProgramDto?>
    {
    }

    public class GetLoyaltyProgramQueryHandler : IRequestHandler<GetLoyaltyProgramQuery, LoyaltyProgramDto?>
    {
        private readonly ILoyaltyReadService _readService;

        public GetLoyaltyProgramQueryHandler(ILoyaltyReadService readService) => _readService = readService;

        public Task<LoyaltyProgramDto?> Handle(GetLoyaltyProgramQuery request, CancellationToken cancellationToken)
            => _readService.GetProgramAsync(cancellationToken);
    }

    public class GetLoyaltyTransactionsQuery : IRequest<PagedResult<LoyaltyTransactionDto>>
    {
        public Guid PartnerId { get; set; }
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
    }

    public class GetLoyaltyTransactionsQueryHandler : IRequestHandler<GetLoyaltyTransactionsQuery, PagedResult<LoyaltyTransactionDto>>
    {
        private readonly ILoyaltyReadService _readService;

        public GetLoyaltyTransactionsQueryHandler(ILoyaltyReadService readService) => _readService = readService;

        public Task<PagedResult<LoyaltyTransactionDto>> Handle(GetLoyaltyTransactionsQuery request, CancellationToken cancellationToken)
            => _readService.GetTransactionsAsync(request.PartnerId, request.Limit, request.Offset, cancellationToken);
    }
}

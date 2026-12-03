using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class LoyaltyProgramDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; }
        public decimal PointsPerUnit { get; set; }
        public decimal PointValue { get; set; }
        public string AwardOn { get; set; } = string.Empty;
    }

    public class CustomerLoyaltyDto
    {
        public Guid PartnerId { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public int PointsBalance { get; set; }
        public int WashCount { get; set; }
        public LoyaltyProgramDto? Program { get; set; }
        public List<CustomerRewardDto> AvailableRewards { get; set; } = new();
    }

    public class LoyaltyTransactionDto
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public int PointsDelta { get; set; }
        public int WashDelta { get; set; }
        public decimal? AmountEligible { get; set; }
        public string? SourceType { get; set; }
        public Guid? SourceId { get; set; }
        public string? Reason { get; set; }
        public DateTime DateCreated { get; set; }
        public string? CreatedByName { get; set; }
    }
}

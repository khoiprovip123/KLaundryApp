using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Partners.Abstractions;
using Application.Partners.Queries;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class PartnerReadService : IPartnerReadService
    {
        private readonly LaundryDbContext _dbContext;

        public PartnerReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        private static string BuildDisplayName(string? refCode, string? name, string? phoneLastThreeDigits, string? phone)
        {
            // Format: [mã]tên-3 số cuối
            var result = string.Empty;

            // Thêm mã (Ref) trong ngoặc vuông nếu có
            if (!string.IsNullOrEmpty(refCode))
            {
                result = "[" + refCode + "]";
            }

            // Thêm tên (không có khoảng trắng sau ngoặc vuông)
            if (!string.IsNullOrEmpty(name))
            {
                result += name;
            }

            // Thêm 3 số cuối số điện thoại
            string? phoneLastThree = phoneLastThreeDigits;
            if (string.IsNullOrEmpty(phoneLastThree) && !string.IsNullOrEmpty(phone))
            {
                // Lấy 3 số cuối từ Phone
                var digitsOnly = Regex.Matches(phone, @"\d+");
                if (digitsOnly.Count > 0)
                {
                    var lastMatch = digitsOnly[digitsOnly.Count - 1];
                    if (lastMatch.Value.Length >= 3)
                        phoneLastThree = lastMatch.Value.Substring(lastMatch.Value.Length - 3);
                    else if (lastMatch.Value.Length > 0)
                        phoneLastThree = lastMatch.Value;
                }
            }

            if (!string.IsNullOrEmpty(phoneLastThree))
            {
                result += "-" + phoneLastThree;
            }

            return result;
        }

        public async Task<PagedResult<PartnerDto>> GetPartnersAsync(
            int limit,
            int offset,
            string? search,
            CancellationToken cancellationToken)
        {
            // Company scoping do global query filter của DbContext áp dụng.
            var partners = _dbContext.Partners
                .AsNoTracking()
                .Where(p => p.IsCustomer);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().ToLower();

                // Tách token 3 chữ số đứng riêng: "nguyễn 678" → tên "nguyễn" + 3 số cuối "678";
                // chỉ "678" → chỉ lọc 3 số cuối; không có token số → chỉ lọc tên/SĐT/mã.
                var digitsMatch = Regex.Match(kw, @"(?:^|\s)(\d{3})(?=\s|$)");
                var lastThree = digitsMatch.Success ? digitsMatch.Groups[1].Value : null;
                var nameKw = digitsMatch.Success
                    ? Regex.Replace(kw, @"\s*(?:^|\s)\d{3}(?=\s|$)", " ").Trim()
                    : kw;

                if (lastThree != null)
                    partners = partners.Where(p => p.PhoneLastThreeDigits == lastThree);

                if (!string.IsNullOrEmpty(nameKw))
                    partners = partners.Where(p =>
                        (p.Name != null && p.Name.ToLower().Contains(nameKw)) ||
                        (p.Ref != null && p.Ref.ToLower().Contains(nameKw)) ||
                        (p.NameNoSign != null && p.NameNoSign.ToLower().Contains(nameKw)) ||
                        (p.Phone != null && p.Phone.Contains(nameKw)));
            }

            var totalItems = await partners.CountAsync(cancellationToken);

            // DisplayName dùng Regex nên không dịch được sang SQL: project raw fields rồi map trong bộ nhớ
            // cho riêng trang hiện tại (không N+1).
            var items = await partners
                .OrderByDescending(x => x.DateCreated)
                .Skip(offset)
                .Take(limit)
                .Select(p => new PartnerDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Ref = p.Ref,
                    Phone = p.Phone,
                    PhoneLastThreeDigits = p.PhoneLastThreeDigits,
                    Active = p.Active,
                    DateOfBirth = p.DateOfBirth,
                    Address = p.Address,
                    CityCode = p.CityCode,
                    CityName = p.CityName,
                    DistrictCode = p.DistrictCode,
                    DistrictName = p.DistrictName,
                    WardCode = p.WardCode,
                    WardName = p.WardName,
                    IsCustomer = p.IsCustomer,
                    IsCompany = p.IsCompany,
                })
                .ToListAsync(cancellationToken);

            foreach (var item in items)
            {
                item.DisplayName = BuildDisplayName(item.Ref, item.Name, item.PhoneLastThreeDigits, item.Phone);
            }

            return new PagedResult<PartnerDto>(totalItems, offset, limit)
            {
                Items = items,
            };
        }

        public async Task<PartnerDto?> GetPartnerByIdAsync(
            Guid partnerId,
            CancellationToken cancellationToken)
        {
            // Trả null cho cả "không tồn tại" và "khác company" (global query filter) để không lộ tồn tại cross-tenant.
            var partner = await _dbContext.Partners
                .AsNoTracking()
                .Where(p => p.Id == partnerId)
                .Select(p => new PartnerDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Ref = p.Ref,
                    Phone = p.Phone,
                    PhoneLastThreeDigits = p.PhoneLastThreeDigits,
                    NameNoSign = p.NameNoSign,
                    Notes = p.Notes,
                    Active = p.Active,
                    DateOfBirth = p.DateOfBirth,
                    Address = p.Address,
                    CityCode = p.CityCode,
                    CityName = p.CityName,
                    DistrictCode = p.DistrictCode,
                    DistrictName = p.DistrictName,
                    WardCode = p.WardCode,
                    WardName = p.WardName,
                    IsCustomer = p.IsCustomer,
                    IsCompany = p.IsCompany,
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (partner != null)
            {
                partner.DisplayName = BuildDisplayName(partner.Ref, partner.Name, partner.PhoneLastThreeDigits, partner.Phone);
            }

            return partner;
        }
    }
}

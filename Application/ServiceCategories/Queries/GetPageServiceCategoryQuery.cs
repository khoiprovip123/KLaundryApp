using Application.DTOs;
using Application.ServiceCategories.Abstractions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.ServiceCategories.Queries
{
    public class GetPageServiceCategoryQuery : IRequest<PagedResult<ServiceCategoryDto>>
    {
        public int Limit { get; set; } = 100;
        public int Offset { get; set; }
        public string? Search { get; set; }
    }

    class GetPageServiceCategoryQueryHandler : IRequestHandler<GetPageServiceCategoryQuery, PagedResult<ServiceCategoryDto>>
    {
        private readonly IServiceCategoryReadService _categoryReadService;

        public GetPageServiceCategoryQueryHandler(IServiceCategoryReadService categoryReadService)
        {
            _categoryReadService = categoryReadService;
        }

        public async Task<PagedResult<ServiceCategoryDto>> Handle(GetPageServiceCategoryQuery request, CancellationToken cancellationToken)
        {
            return await _categoryReadService.GetCategoriesAsync(
                request.Limit,
                request.Offset,
                request.Search,
                cancellationToken);
        }
    }

    public class ServiceCategoryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; }
        public int ServiceCount { get; set; } // Số dịch vụ đang dùng (hiển thị ở tab Loại)
    }
}

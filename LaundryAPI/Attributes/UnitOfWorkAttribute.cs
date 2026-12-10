using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LaundryAPI.Attributes
{
    /// <summary>
    /// Mở transaction đầu request. Controller không tự trả lỗi bằng result —
    /// lỗi đều throw để GlobalExceptionFilter xử lý — nên UoW chỉ cần:
    /// action chạy xong không exception → commit; exception → rollback + rethrow.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class UowAttribute : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var uow = context.HttpContext.RequestServices.GetRequiredService<IUnitOfWork>();

            await uow.BeginTransactionAsync();

            ActionExecutedContext executedContext;
            try
            {
                executedContext = await next();
            }
            catch
            {
                // Exception từ action xuyên qua next() chứ không nằm trong executedContext.Exception
                await uow.RollbackAsync();
                throw;
            }

            if (executedContext.Exception == null)
                await uow.CommitAsync();
            else
                await uow.RollbackAsync();
        }
    }
}

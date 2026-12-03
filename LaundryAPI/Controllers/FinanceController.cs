using Application.Finance.Commands;
using Application.Finance.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    /// <summary>
    /// Sổ thu/chi: tổng quan, giao dịch hợp nhất, danh mục, khoản chi, khoản thu khác, công nợ.
    /// Payment/Refund là nguồn gốc — không có endpoint ghi kép.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class FinanceController : BaseApiController
    {
        // ─── Tổng quan + giao dịch ───
        [HttpGet("dashboard")]
        [CheckAccess(Actions = Permissions.Finance_View)]
        public async Task<IActionResult> GetDashboard([FromQuery] GetCashbookDashboardQuery query)
            => Ok(await Mediator.Send(query));

        [HttpGet("transactions")]
        [CheckAccess(Actions = Permissions.Finance_View)]
        public async Task<IActionResult> GetTransactions([FromQuery] GetCashbookTransactionsQuery query)
            => Ok(await Mediator.Send(query));

        // ─── Danh mục ───
        [HttpGet("categories")]
        [CheckAccess(Actions = Permissions.Finance_View)]
        public async Task<IActionResult> GetCategories([FromQuery] GetFinanceCategoriesQuery query)
            => Ok(await Mediator.Send(query));

        [Uow]
        [HttpPost("categories")]
        [CheckAccess(Actions = Permissions.Finance_Categories)]
        public async Task<IActionResult> CreateCategory([FromBody] CreateFinanceCategoryCommand command)
            => Ok(new { id = await Mediator.Send(command) });

        [Uow]
        [HttpPut("categories/{id}")]
        [CheckAccess(Actions = Permissions.Finance_Categories)]
        public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateFinanceCategoryCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật danh mục thành công." });
        }

        [Uow]
        [HttpPost("categories/{id}/set-active")]
        [CheckAccess(Actions = Permissions.Finance_Categories)]
        public async Task<IActionResult> SetCategoryActive(Guid id, [FromBody] SetFinanceCategoryActiveCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật danh mục thành công." });
        }

        // ─── Khoản chi ───
        [HttpGet("expenses")]
        [CheckAccess(Actions = Permissions.Finance_View)]
        public async Task<IActionResult> GetExpenses([FromQuery] GetExpensesQuery query)
            => Ok(await Mediator.Send(query));

        [Uow]
        [HttpPost("expenses")]
        [CheckAccess(Actions = Permissions.Finance_Expense_Create)]
        public async Task<IActionResult> CreateExpense([FromBody] CreateExpenseCommand command)
            => Ok(new { id = await Mediator.Send(command) });

        [Uow]
        [HttpPut("expenses/{id}")]
        [CheckAccess(Actions = Permissions.Finance_Expense_Update)]
        public async Task<IActionResult> UpdateExpense(Guid id, [FromBody] UpdateExpenseCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật khoản chi thành công." });
        }

        [Uow]
        [HttpPost("expenses/{id}/cancel")]
        [CheckAccess(Actions = Permissions.Finance_Expense_Cancel)]
        public async Task<IActionResult> CancelExpense(Guid id, [FromBody] CancelExpenseCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Hủy khoản chi thành công." });
        }

        // ─── Khoản thu khác ───
        [HttpGet("incomes")]
        [CheckAccess(Actions = Permissions.Finance_View)]
        public async Task<IActionResult> GetIncomes([FromQuery] GetOtherIncomesQuery query)
            => Ok(await Mediator.Send(query));

        [Uow]
        [HttpPost("incomes")]
        [CheckAccess(Actions = Permissions.Finance_Income_Create)]
        public async Task<IActionResult> CreateIncome([FromBody] CreateOtherIncomeCommand command)
            => Ok(new { id = await Mediator.Send(command) });

        [Uow]
        [HttpPut("incomes/{id}")]
        [CheckAccess(Actions = Permissions.Finance_Income_Update)]
        public async Task<IActionResult> UpdateIncome(Guid id, [FromBody] UpdateOtherIncomeCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Cập nhật khoản thu thành công." });
        }

        [Uow]
        [HttpPost("incomes/{id}/cancel")]
        [CheckAccess(Actions = Permissions.Finance_Income_Cancel)]
        public async Task<IActionResult> CancelIncome(Guid id, [FromBody] CancelOtherIncomeCommand command)
        {
            command.Id = id;
            await Mediator.Send(command);
            return Ok(new { message = "Hủy khoản thu thành công." });
        }

        // ─── Công nợ ───
        [HttpGet("debts")]
        [CheckAccess(Actions = Permissions.Finance_Debts)]
        public async Task<IActionResult> GetDebtors([FromQuery] GetDebtorsQuery query)
            => Ok(await Mediator.Send(query));

        [HttpGet("debts/{partnerId}")]
        [CheckAccess(Actions = Permissions.Finance_Debts)]
        public async Task<IActionResult> GetCustomerDebt(Guid partnerId)
            => Ok(await Mediator.Send(new GetCustomerDebtQuery { PartnerId = partnerId }));
    }
}

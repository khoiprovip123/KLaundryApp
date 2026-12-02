using Application.IRSequences.Commands;
using Application.IRSequences.Queries;
using LaundryAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = "AppScheme")]
    public class IRSequencesController : BaseApiController
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int offset = 0, [FromQuery] int limit = 50)
        {
            var res = await Mediator.Send(new GetIRSequencesQuery { Limit = limit, Offset = offset });
            return Ok(new { total = res.TotalItems, offset = res.Offset, limit = res.Limit, items = res.Items });
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            return Ok(await Mediator.Send(new GetIRSequenceByIdQuery { Id = id }));
        }

        [Uow]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateIRSequenceCommand dto)
        {
            return Ok(await Mediator.Send(dto));
        }

        [Uow]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateIRSequenceCommand dto)
        {
            dto.Id = id;
            return Ok(await Mediator.Send(dto));
        }

        [Uow]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await Mediator.Send(new DeleteIRSequenceCommand { Id = id });
            return NoContent();
        }
    }
}

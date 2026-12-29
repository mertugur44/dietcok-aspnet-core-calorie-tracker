using CalorieTracker.Models;
using CalorieTracker.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalorieTracker.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class FoodApiController : ControllerBase
    {
        private readonly IFoodService _foodService;

        public FoodApiController(IFoodService foodService)
        {
            _foodService = foodService;
        }

        // GET: api/FoodApi
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(IEnumerable<FoodResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<FoodResponse>>> GetFoods(CancellationToken cancellationToken)
        {
            return Ok(await _foodService.GetAllAsync(cancellationToken));
        }

        // GET: api/FoodApi/5
        [HttpGet("{id:long}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(FoodResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<FoodResponse>> GetFood(long id, CancellationToken cancellationToken)
        {
            var food = await _foodService.GetByIdAsync(id, cancellationToken);
            if (food == null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Not Found",
                    detail: "Besin bulunamadı.");
            }

            return Ok(food);
        }

        // POST: api/FoodApi
        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = UserRoles.Admin)]
        [ProducesResponseType(typeof(FoodResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<FoodResponse>> PostFood(
            [FromBody] CreateFoodRequest request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                ModelState.AddModelError(nameof(request.Name), "Besin adı boşluklardan oluşamaz.");
                return ValidationProblem(ModelState);
            }

            var created = await _foodService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetFood), new { id = created.Id }, created);
        }

        // DELETE: api/FoodApi/5
        [HttpDelete("{id:long}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = UserRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteFood(long id, CancellationToken cancellationToken)
        {
            var status = await _foodService.DeleteAsync(id, cancellationToken);
            return status switch
            {
                FoodDeleteStatus.NotFound => Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Not Found",
                    detail: "Besin bulunamadı."),
                FoodDeleteStatus.InUse => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflict",
                    detail: "Bu besin tüketim kayıtlarında kullanıldığı için silinemez."),
                _ => NoContent()
            };
        }
    }
}

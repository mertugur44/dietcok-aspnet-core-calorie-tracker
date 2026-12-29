using CalorieTracker.Models;
using CalorieTracker.Services;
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
        public async Task<ActionResult<IEnumerable<Food>>> GetFoods(CancellationToken cancellationToken)
        {
            return await _foodService.GetAllAsync(cancellationToken);
        }

        // GET: api/FoodApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Food>> GetFood(long id, CancellationToken cancellationToken)
        {
            var food = await _foodService.GetByIdAsync(id, cancellationToken);
            if (food == null)
            {
                return NotFound("Besin bulunamadı.");
            }

            return food;
        }

        // POST: api/FoodApi
        [HttpPost]
        public async Task<ActionResult<Food>> PostFood(Food food, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var created = await _foodService.CreateAsync(food, cancellationToken);
            return CreatedAtAction(nameof(GetFood), new { id = created.Id }, created);
        }

        // DELETE: api/FoodApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFood(long id, CancellationToken cancellationToken)
        {
            var deleted = await _foodService.DeleteAsync(id, cancellationToken);
            if (!deleted)
            {
                return NotFound("Besin bulunamadı.");
            }

            return NoContent();
        }
    }
}

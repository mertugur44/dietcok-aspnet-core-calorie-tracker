using CalorieTracker.Models;
using CalorieTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalorieTracker.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class DashboardController : Controller
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly IDashboardService _dashboardService;

        public DashboardController(
            ICurrentUserService currentUserService,
            IDashboardService dashboardService)
        {
            _currentUserService = currentUserService;
            _dashboardService = dashboardService;
        }

        [HttpGet]
        [Route("dashboard")]
        public async Task<IActionResult> Index(int? year, int? month, CancellationToken cancellationToken)
        {
            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            var data = await _dashboardService.GetMonthlyDashboardAsync(user, year, month, cancellationToken);
            if (data == null)
            {
                return BadRequest("Geçersiz yıl veya ay.");
            }

            ViewBag.Username = user.Username;
            ViewBag.CurrentMonthName = data.MonthNameTr;
            ViewBag.CurrentYear = data.Year;
            ViewBag.Weeks = data.Weeks;
            ViewBag.User = user;
            ViewBag.PrevMonth = data.PrevMonth;
            ViewBag.PrevYear = data.PrevYear;
            ViewBag.NextMonth = data.NextMonth;
            ViewBag.NextYear = data.NextYear;

            return View();
        }

        [HttpGet]
        [Route("day/{date}")]
        public async Task<IActionResult> DailyView(string date, CancellationToken cancellationToken)
        {
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var localDate))
            {
                return BadRequest("Geçersiz tarih formatı.");
            }

            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            var data = await _dashboardService.GetDailyViewAsync(user, localDate, cancellationToken);

            ViewBag.Date = data.Date;
            ViewBag.GroupedConsumptions = data.GroupedConsumptions;
            ViewBag.MealTotals = data.MealTotals;
            ViewBag.TotalCalories = data.TotalCalories;
            ViewBag.TotalProtein = data.TotalProtein;
            ViewBag.TotalCarbs = data.TotalCarbs;
            ViewBag.TotalFat = data.TotalFat;
            ViewBag.IsOverLimit = data.IsOverLimit;
            ViewBag.Foods = data.Foods;
            ViewBag.UserGoal = data.UserGoal;

            return View();
        }

        [HttpPost]
        [Route("consumption/add")]
        public async Task<IActionResult> AddConsumption(
            string date,
            long foodId,
            MealType mealType,
            string? amount,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Geçersiz tüketim bilgisi.");
            }

            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            var status = await _dashboardService.AddConsumptionAsync(
                user.Id,
                date,
                foodId,
                mealType,
                amount,
                cancellationToken);

            return status switch
            {
                AddConsumptionStatus.InvalidDate => BadRequest("Geçersiz tarih."),
                AddConsumptionStatus.InvalidMealType => BadRequest("Geçersiz öğün tipi."),
                AddConsumptionStatus.FoodNotFound => NotFound("Besin bulunamadı."),
                AddConsumptionStatus.InvalidAmount => BadRequest("Geçersiz miktar."),
                _ => RedirectToAction("DailyView", new { date })
            };
        }

        [HttpPost]
        [Route("consumption/delete")]
        public async Task<IActionResult> DeleteConsumption(long id, string date, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || !DateOnly.TryParseExact(date, "yyyy-MM-dd", out _))
            {
                return BadRequest("Geçersiz tarih.");
            }

            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            await _dashboardService.DeleteConsumptionAsync(user.Id, id, cancellationToken);

            return RedirectToAction("DailyView", new { date });
        }
    }
}

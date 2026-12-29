using CalorieTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalorieTracker.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ProfileController : Controller
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly IProfileService _profileService;

        public ProfileController(
            ICurrentUserService currentUserService,
            IProfileService profileService)
        {
            _currentUserService = currentUserService;
            _profileService = profileService;
        }

        [HttpGet]
        [Route("profile")]
        public async Task<IActionResult> Index(string? success, CancellationToken cancellationToken)
        {
            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            if (success != null)
            {
                ViewBag.SuccessMessage = "Hedefleriniz başarıyla güncellendi.";
            }

            return View(user);
        }

        [HttpPost]
        [Route("profile/update-goal")]
        public async Task<IActionResult> UpdateGoal(
            int dailyCalorieGoal,
            int? dailyProteinGoal,
            int? dailyCarbGoal,
            int? dailyFatGoal,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Geçersiz hedef değerleri.");
            }

            var user = await _currentUserService.GetCurrentUserAsync(User, trackChanges: false, cancellationToken);
            if (user == null) return RedirectToAction("Login", "Account");

            var result = await _profileService.UpdateGoalsAsync(
                user.Id,
                dailyCalorieGoal,
                dailyProteinGoal,
                dailyCarbGoal,
                dailyFatGoal,
                cancellationToken);

            if (result.UserNotFound)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!result.Succeeded)
            {
                return BadRequest(result.ErrorMessage ?? "Geçersiz hedef değerleri.");
            }

            return RedirectToAction("Index", new { success = "true" });
        }
    }
}

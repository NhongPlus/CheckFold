using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeWebsite.Models;

namespace RecipeWebsite.Controllers.Admin
{
    public class DashboardController : Controller
    {
        private readonly RecipeDbContext _context;

        public DashboardController(RecipeDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        public IActionResult Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            // Thống kê
            ViewBag.TotalRecipes = _context.Recipes.Count();
            ViewBag.PendingRecipes = _context.Recipes.Count(r => r.IsApproved == false);
            ViewBag.TotalUsers = _context.Users.Count(u => u.Role == "User");
            ViewBag.TotalCategories = _context.Categories.Count();

            // Công thức mới nhất
            var latestRecipes = _context.Recipes
                .Include(r => r.User)
                .Include(r => r.Category)
                .OrderByDescending(r => r.CreatedAt)
                .Take(5)
                .ToList();

            return View(latestRecipes);
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using RecipeWebsite.Models;

namespace RecipeWebsite.Controllers.Admin
{
    public class AdminCategoryController : Controller
    {
        private readonly RecipeDbContext _context;

        public AdminCategoryController(RecipeDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        // Danh sách danh mục
        public IActionResult Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var categories = _context.Categories.ToList();
            return View(categories);
        }

        // Thêm danh mục - GET
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // Thêm danh mục - POST
        [HttpPost]
        public IActionResult Create(Category category)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                category.CreatedAt = DateTime.Now;
                _context.Categories.Add(category);
                _context.SaveChanges();

                TempData["Success"] = "Danh mục đã được thêm!";
                return RedirectToAction("Index");
            }

            return View(category);
        }

        // Sửa danh mục - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var category = _context.Categories.Find(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // Sửa danh mục - POST
        [HttpPost]
        public IActionResult Edit(Category category)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                _context.Categories.Update(category);
                _context.SaveChanges();

                TempData["Success"] = "Danh mục đã được cập nhật!";
                return RedirectToAction("Index");
            }

            return View(category);
        }

        // Xóa danh mục
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var category = _context.Categories.Find(id);
            if (category == null)
            {
                return NotFound();
            }

            // Kiểm tra xem có công thức nào đang dùng danh mục này không
            var hasRecipes = _context.Recipes.Any(r => r.CategoryId == id);
            if (hasRecipes)
            {
                TempData["Error"] = "Không thể xóa danh mục đang có công thức!";
                return RedirectToAction("Index");
            }

            _context.Categories.Remove(category);
            _context.SaveChanges();

            TempData["Success"] = "Danh mục đã được xóa!";
            return RedirectToAction("Index");
        }
    }
}
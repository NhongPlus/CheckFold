using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeWebsite.Models;

namespace RecipeWebsite.Controllers.Admin
{
    public class AdminUserController : Controller
    {
        private readonly RecipeDbContext _context;

        public AdminUserController(RecipeDbContext context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        // Danh sách người dùng
        public IActionResult Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var users = _context.Users.OrderByDescending(u => u.CreatedAt).ToList();
            return View(users);
        }

        // Xem chi tiết người dùng
        public IActionResult Details(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users
                .Include(u => u.Recipes)
                .Include(u => u.Comments)
                .FirstOrDefault(u => u.UserId == id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // Thêm người dùng - GET
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // Thêm người dùng - POST
        [HttpPost]
        public IActionResult Create(User user)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra username đã tồn tại
                if (_context.Users.Any(u => u.Username == user.Username))
                {
                    ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại");
                    return View(user);
                }

                // Kiểm tra email đã tồn tại
                if (_context.Users.Any(u => u.Email == user.Email))
                {
                    ModelState.AddModelError("Email", "Email đã tồn tại");
                    return View(user);
                }

                user.CreatedAt = DateTime.Now;
                user.IsActive = true;
                _context.Users.Add(user);
                _context.SaveChanges();

                TempData["Success"] = "Người dùng đã được thêm!";
                return RedirectToAction("Index");
            }

            return View(user);
        }

        // Sửa người dùng - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // Sửa người dùng - POST
        [HttpPost]
        public IActionResult Edit(User user)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra username đã tồn tại (trừ chính nó)
                if (_context.Users.Any(u => u.Username == user.Username && u.UserId != user.UserId))
                {
                    ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại");
                    return View(user);
                }

                // Kiểm tra email đã tồn tại (trừ chính nó)
                if (_context.Users.Any(u => u.Email == user.Email && u.UserId != user.UserId))
                {
                    ModelState.AddModelError("Email", "Email đã tồn tại");
                    return View(user);
                }

                _context.Users.Update(user);
                _context.SaveChanges();

                TempData["Success"] = "Người dùng đã được cập nhật!";
                return RedirectToAction("Index");
            }

            return View(user);
        }

        // Kích hoạt/Vô hiệu hóa người dùng
        [HttpPost]
        public IActionResult ToggleActive(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;
            _context.SaveChanges();

            TempData["Success"] = user.IsActive ? "Đã kích hoạt người dùng!" : "Đã vô hiệu hóa người dùng!";
            return RedirectToAction("Index");
        }

        // Xóa người dùng
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }

            // Không cho xóa admin cuối cùng
            if (user.Role == "Admin")
            {
                var adminCount = _context.Users.Count(u => u.Role == "Admin");
                if (adminCount <= 1)
                {
                    TempData["Error"] = "Không thể xóa admin cuối cùng!";
                    return RedirectToAction("Index");
                }
            }

            _context.Users.Remove(user);
            _context.SaveChanges();

            TempData["Success"] = "Người dùng đã được xóa!";
            return RedirectToAction("Index");
        }
    }
}
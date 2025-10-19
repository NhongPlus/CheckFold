using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeWebsite.Models;
using RecipeWebsite.Models.ViewModels;

namespace RecipeWebsite.Controllers.Admin
{
    public class AdminRecipeController : Controller
    {
        private readonly RecipeDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminRecipeController(RecipeDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Kiểm tra quyền Admin
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        // Danh sách tất cả công thức
        public IActionResult Index(string status = "all")
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipes = _context.Recipes
                .Include(r => r.Category)
                .Include(r => r.User)
                .AsQueryable();

            if (status == "pending")
            {
                recipes = recipes.Where(r => r.IsApproved == false);
            }
            else if (status == "approved")
            {
                recipes = recipes.Where(r => r.IsApproved == true);
            }

            ViewBag.Status = status;
            return View(recipes.OrderByDescending(r => r.CreatedAt).ToList());
        }

        // Xem chi tiết công thức
        public IActionResult Details(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Category)
                .Include(r => r.User)
                .Include(r => r.Ingredients)
                .Include(r => r.Instructions)
                .Include(r => r.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefault(r => r.RecipeId == id);

            if (recipe == null)
            {
                return NotFound();
            }

            return View(recipe);
        }

        // Duyệt công thức
        [HttpPost]
        public IActionResult Approve(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes.Find(id);
            if (recipe != null)
            {
                recipe.IsApproved = true;
                _context.SaveChanges();
                TempData["Success"] = "Đã duyệt công thức thành công!";
            }

            return RedirectToAction("Index");
        }

        // Từ chối công thức
        [HttpPost]
        public IActionResult Reject(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes.Find(id);
            if (recipe != null)
            {
                recipe.IsApproved = false;
                _context.SaveChanges();
                TempData["Success"] = "Đã từ chối công thức!";
            }

            return RedirectToAction("Index");
        }

        // Thêm công thức mới - GET
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Users = _context.Users.Where(u => u.IsActive == true).ToList();
            return View();
        }

        // Thêm công thức mới - POST
        [HttpPost]
        public async Task<IActionResult> Create(RecipeViewModel model, int userId)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                var recipe = new Recipe
                {
                    Title = model.Title,
                    Description = model.Description,
                    CategoryId = model.CategoryId,
                    UserId = userId,
                    PrepTime = model.PrepTime,
                    CookTime = model.CookTime,
                    Servings = model.Servings,
                    Difficulty = model.Difficulty,
                    CreatedAt = DateTime.Now,
                    IsApproved = true // Admin tạo thì tự động duyệt
                };

                // Upload ảnh chính
                if (model.ImageFile != null)
                {
                    recipe.ImageUrl = await SaveImage(model.ImageFile);
                }

                _context.Recipes.Add(recipe);
                await _context.SaveChangesAsync();

                // Thêm nguyên liệu
                foreach (var ing in model.Ingredients)
                {
                    if (!string.IsNullOrEmpty(ing.IngredientName))
                    {
                        _context.Ingredients.Add(new Ingredient
                        {
                            RecipeId = recipe.RecipeId,
                            IngredientName = ing.IngredientName,
                            Quantity = ing.Quantity,
                            Unit = ing.Unit
                        });
                    }
                }

                // Thêm các bước thực hiện
                foreach (var inst in model.Instructions)
                {
                    if (!string.IsNullOrEmpty(inst.Description))
                    {
                        var instruction = new Instruction
                        {
                            RecipeId = recipe.RecipeId,
                            StepNumber = inst.StepNumber,
                            Description = inst.Description
                        };

                        if (inst.ImageFile != null)
                        {
                            instruction.ImageUrl = await SaveImage(inst.ImageFile);
                        }

                        _context.Instructions.Add(instruction);
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "Công thức đã được tạo thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Users = _context.Users.Where(u => u.IsActive == true).ToList();
            return View(model);
        }

        // Sửa công thức - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == id);

            if (recipe == null)
            {
                return NotFound();
            }

            var model = new RecipeViewModel
            {
                RecipeId = recipe.RecipeId,
                Title = recipe.Title,
                Description = recipe.Description,
                CategoryId = recipe.CategoryId ?? 0,
                PrepTime = recipe.PrepTime,
                CookTime = recipe.CookTime,
                Servings = recipe.Servings,
                Difficulty = recipe.Difficulty,
                ImageUrl = recipe.ImageUrl,
                Ingredients = recipe.Ingredients.Select(i => new IngredientViewModel
                {
                    IngredientName = i.IngredientName,
                    Quantity = i.Quantity,
                    Unit = i.Unit
                }).ToList(),
                Instructions = recipe.Instructions.OrderBy(i => i.StepNumber)
                    .Select(i => new InstructionViewModel
                    {
                        StepNumber = i.StepNumber,
                        Description = i.Description,
                        ImageUrl = i.ImageUrl
                    }).ToList()
            };

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Recipe = recipe;
            return View(model);
        }

        // Sửa công thức - POST
        [HttpPost]
        public async Task<IActionResult> Edit(RecipeViewModel model)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == model.RecipeId);

            if (recipe == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                recipe.Title = model.Title;
                recipe.Description = model.Description;
                recipe.CategoryId = model.CategoryId;
                recipe.PrepTime = model.PrepTime;
                recipe.CookTime = model.CookTime;
                recipe.Servings = model.Servings;
                recipe.Difficulty = model.Difficulty;
                recipe.UpdatedAt = DateTime.Now;

                // Upload ảnh mới nếu có
                if (model.ImageFile != null)
                {
                    if (!string.IsNullOrEmpty(recipe.ImageUrl))
                    {
                        DeleteImage(recipe.ImageUrl);
                    }
                    recipe.ImageUrl = await SaveImage(model.ImageFile);
                }

                // Cập nhật nguyên liệu
                _context.Ingredients.RemoveRange(recipe.Ingredients);
                foreach (var ing in model.Ingredients)
                {
                    if (!string.IsNullOrEmpty(ing.IngredientName))
                    {
                        _context.Ingredients.Add(new Ingredient
                        {
                            RecipeId = recipe.RecipeId,
                            IngredientName = ing.IngredientName,
                            Quantity = ing.Quantity,
                            Unit = ing.Unit
                        });
                    }
                }

                // Cập nhật các bước
                _context.Instructions.RemoveRange(recipe.Instructions);
                foreach (var inst in model.Instructions)
                {
                    if (!string.IsNullOrEmpty(inst.Description))
                    {
                        var instruction = new Instruction
                        {
                            RecipeId = recipe.RecipeId,
                            StepNumber = inst.StepNumber,
                            Description = inst.Description
                        };

                        if (inst.ImageFile != null)
                        {
                            instruction.ImageUrl = await SaveImage(inst.ImageFile);
                        }
                        else
                        {
                            instruction.ImageUrl = inst.ImageUrl;
                        }

                        _context.Instructions.Add(instruction);
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "Công thức đã được cập nhật!";
                return RedirectToAction("Details", new { id = recipe.RecipeId });
            }

            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Recipe = recipe;
            return View(model);
        }

        // Xóa công thức
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == id);

            if (recipe == null)
            {
                return NotFound();
            }

            // Xóa ảnh
            if (!string.IsNullOrEmpty(recipe.ImageUrl))
            {
                DeleteImage(recipe.ImageUrl);
            }

            foreach (var inst in recipe.Instructions)
            {
                if (!string.IsNullOrEmpty(inst.ImageUrl))
                {
                    DeleteImage(inst.ImageUrl);
                }
            }

            _context.Recipes.Remove(recipe);
            _context.SaveChanges();

            TempData["Success"] = "Công thức đã được xóa!";
            return RedirectToAction("Index");
        }

        // Helper methods
        private async Task<string> SaveImage(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "recipes");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/images/recipes/" + uniqueFileName;
        }

        private void DeleteImage(string imageUrl)
        {
            var imagePath = Path.Combine(_environment.WebRootPath, imageUrl.TrimStart('/'));
            if (System.IO.File.Exists(imagePath))
            {
                System.IO.File.Delete(imagePath);
            }
        }
    }
}
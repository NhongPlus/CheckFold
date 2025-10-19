using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeWebsite.Models;
using RecipeWebsite.Models.ViewModels;

namespace RecipeWebsite.Controllers
{
    public class RecipeController : Controller
    {
        private readonly RecipeDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public RecipeController(RecipeDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Danh sách công thức
        public IActionResult Index(int? categoryId, string search)
        {
            var recipes = _context.Recipes
                .Include(r => r.Category)
                .Include(r => r.User)
                .Where(r => r.IsApproved == true)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                recipes = recipes.Where(r => r.CategoryId == categoryId);
            }

            if (!string.IsNullOrEmpty(search))
            {
                recipes = recipes.Where(r => r.Title.Contains(search) ||
                                            r.Description.Contains(search));
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(recipes.ToList());
        }

        // Xem chi tiết
        public IActionResult Details(int id)
        {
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

            // Tăng lượt xem
            recipe.ViewCount++;
            _context.SaveChanges();

            return View(recipe);
        }

        // Thêm công thức mới - GET
        [HttpGet]
        public IActionResult Create()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        // Thêm công thức mới - POST
        [HttpPost]
        public async Task<IActionResult> Create(RecipeViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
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
                    UserId = userId.Value,
                    PrepTime = model.PrepTime,
                    CookTime = model.CookTime,
                    Servings = model.Servings,
                    Difficulty = model.Difficulty,
                    CreatedAt = DateTime.Now,
                    IsApproved = false // Chờ admin duyệt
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
                TempData["Success"] = "Công thức đã được tạo và đang chờ duyệt!";
                return RedirectToAction("Index");
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(model);
        }

        // Sửa công thức - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == id && r.UserId == userId);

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
            return View(model);
        }

        // Sửa công thức - POST
        [HttpPost]
        public async Task<IActionResult> Edit(RecipeViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Ingredients)
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == model.RecipeId && r.UserId == userId);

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
                    // Xóa ảnh cũ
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
            return View(model);
        }

        // Xóa công thức
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var recipe = _context.Recipes
                .Include(r => r.Instructions)
                .FirstOrDefault(r => r.RecipeId == id && r.UserId == userId);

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
        // Thêm method này vào RecipeController
        [HttpPost]
        public IActionResult AddComment(int recipeId, string content, int rating)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var comment = new Comment
            {
                RecipeId = recipeId,
                UserId = userId.Value,
                Content = content,
                Rating = rating,
                CreatedAt = DateTime.Now
            };

            _context.Comments.Add(comment);
            _context.SaveChanges();

            TempData["Success"] = "Đã thêm bình luận!";
            return RedirectToAction("Details", new { id = recipeId });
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

using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RecipeWebsite.Models.ViewModels
{
    public class RecipeViewModel
    {
        public int RecipeId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên món ăn")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mô tả")]
        public string Description { get; set; }

        public IFormFile ImageFile { get; set; }
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }

        public int? PrepTime { get; set; }
        public int? CookTime { get; set; }
        public int? Servings { get; set; }
        public string? Difficulty { get; set; }

        public List<IngredientViewModel> Ingredients { get; set; } = new();
        public List<InstructionViewModel> Instructions { get; set; } = new();
    }

    public class IngredientViewModel
    {
        public string IngredientName { get; set; }
        public string Quantity { get; set; }
        public string Unit { get; set; }
    }

    public class InstructionViewModel
    {
        public int StepNumber { get; set; }
        public string Description { get; set; }
        public IFormFile? ImageFile { get; set; }
        public string? ImageUrl { get; set; }
    }
}
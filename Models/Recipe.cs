using System;
using System.Collections.Generic;

namespace RecipeWebsite.Models;

public partial class Recipe
{
    public int RecipeId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public int? PrepTime { get; set; }

    public int? CookTime { get; set; }

    public int? Servings { get; set; }

    public string? Difficulty { get; set; }

    public int? CategoryId { get; set; }

    public int? UserId { get; set; }

    public int? ViewCount { get; set; }

    public bool? IsApproved { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Category? Category { get; set; }

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual ICollection<Ingredient> Ingredients { get; set; } = new List<Ingredient>();

    public virtual ICollection<Instruction> Instructions { get; set; } = new List<Instruction>();

    public virtual User? User { get; set; }
}

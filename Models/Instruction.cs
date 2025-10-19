using System;
using System.Collections.Generic;

namespace RecipeWebsite.Models;

public partial class Instruction
{
    public int InstructionId { get; set; }

    public int? RecipeId { get; set; }

    public int StepNumber { get; set; }

    public string Description { get; set; } = null!;

    public string? ImageUrl { get; set; }

    public virtual Recipe? Recipe { get; set; }
}

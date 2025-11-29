using System.ComponentModel.DataAnnotations;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Model;

public class Blog
{
    public int BlogId { get; set; }

    [StringLength(200, ErrorMessage = "Blog name cannot exceed 200 characters")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Blog text is required")]
    [StringLength(10000, ErrorMessage = "Blog text cannot exceed 10000 characters")]
    public string Text { get; set; } = string.Empty;
}

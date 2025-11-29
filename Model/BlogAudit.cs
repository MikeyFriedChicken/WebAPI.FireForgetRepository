using System.ComponentModel.DataAnnotations;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Model;

public class BlogAudit
{
    public BlogAudit()
    {
    }

    public BlogAudit(Blog blog)
    {
        BlogName = blog.Name;
        BlogText = blog.Text;
    }

    public int BlogAuditId { get; set; }

    [StringLength(200)]
    public string? BlogName { get; set; }

    [StringLength(10000)]
    public string? BlogText { get; set; }
}

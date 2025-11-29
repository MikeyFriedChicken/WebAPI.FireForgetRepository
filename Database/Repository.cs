using MikeyFriedChicken.WebAPI.FireForgetRepository.Model;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Database;

public class Repository : IRepository
{
    private readonly BloggingContext _context;

    public Repository(BloggingContext bloggingContext)
    {
        _context = bloggingContext;
    }

    public async Task UpdateBlog(Blog blog, CancellationToken cancellationToken = default)
    {
        _context.Blogs.Add(blog);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AuditBlogUpdate(BlogAudit audit, CancellationToken cancellationToken = default)
    {
        _context.BlogAudits.Add(audit);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

using MikeyFriedChicken.WebAPI.FireForgetRepository.Model;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Database;

public interface IRepository
{
    Task UpdateBlog(Blog blog, CancellationToken cancellationToken = default);

    Task AuditBlogUpdate(BlogAudit audit, CancellationToken cancellationToken = default);
}

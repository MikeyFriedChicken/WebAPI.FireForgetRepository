using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using MikeyFriedChicken.WebAPI.FireForgetRepository.Database;
using MikeyFriedChicken.WebAPI.FireForgetRepository.Model;

namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Controllers;

[ApiController]
[Route("[controller]")]
public class BlogController : ControllerBase
{
    private readonly IRepository _repository;
    private readonly IFireForgetRepositoryHandler _fireForgetRepositoryHandler;
    private readonly ILogger<BlogController> _logger;

    public BlogController(
        IRepository repository,
        IFireForgetRepositoryHandler fireForgetRepositoryHandler,
        ILogger<BlogController> logger)
    {
        _repository = repository;
        _fireForgetRepositoryHandler = fireForgetRepositoryHandler;
        _logger = logger;
    }

    /// <summary>
    /// Updates a blog and waits for both the update and audit to complete.
    /// This is the slowest but safest approach.
    /// </summary>
    /// <param name="blogText">The blog text content</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Ok if successful</returns>
    [HttpPost("UpdateBlog")]
    public async Task<ActionResult> UpdateBlog(
        [FromBody][Required][StringLength(10000, MinimumLength = 1)] string blogText,
        CancellationToken cancellationToken)
    {
        var blog = new Blog { Text = blogText };

        await _repository.UpdateBlog(blog, cancellationToken);
        await _repository.AuditBlogUpdate(new BlogAudit(blog), cancellationToken);

        _logger.LogInformation("Blog updated and audited synchronously");
        return Ok();
    }

    /// <summary>
    /// INCORRECT APPROACH: Demonstrates what NOT to do.
    /// The background task uses a scoped DbContext that may be disposed
    /// before the task completes.
    /// </summary>
    /// <param name="blogText">The blog text content</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Ok immediately (audit may fail silently)</returns>
    [HttpPost("UpdateBlogFastIncorrectly")]
    public async Task<ActionResult> UpdateBlogFastIncorrectly(
        [FromBody][Required][StringLength(10000, MinimumLength = 1)] string blogText,
        CancellationToken cancellationToken)
    {
        var blog = new Blog { Text = blogText };

        await _repository.UpdateBlog(blog, cancellationToken);

        // INCORRECT: As the task is not awaited it will probably
        // run after the request has returned and the repository
        // containing the scoped database context is no longer available
        _ = Task.Run(async () =>
        {
            try
            {
                await _repository.AuditBlogUpdate(new BlogAudit(blog));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Audit failed in incorrect fire-and-forget pattern");
            }
        }, cancellationToken);

        return Ok();
    }

    /// <summary>
    /// MESSY APPROACH: Works but exposes DI container in controller.
    /// Creates a new scope manually which is verbose and error-prone.
    /// </summary>
    /// <param name="blogText">The blog text content</param>
    /// <param name="serviceScopeFactory">Injected scope factory (service locator pattern)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Ok immediately</returns>
    [HttpPost("UpdateBlogFastMessy")]
    public async Task<ActionResult> UpdateBlogFastMessy(
        [FromBody][Required][StringLength(10000, MinimumLength = 1)] string blogText,
        [FromServices] IServiceScopeFactory serviceScopeFactory,
        CancellationToken cancellationToken)
    {
        var blog = new Blog { Text = blogText };

        await _repository.UpdateBlog(blog, cancellationToken);

        // CORRECT BUT MESSY: Would be nicer to hide the scope/IoC container references
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<IRepository>();
                await repository.AuditBlogUpdate(new BlogAudit(blog), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Audit failed in messy fire-and-forget pattern");
            }
        }, cancellationToken);

        return Ok();
    }

    /// <summary>
    /// CORRECT APPROACH: Uses the fire-and-forget handler which encapsulates
    /// scope creation and proper error handling.
    /// </summary>
    /// <param name="blogText">The blog text content</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Ok immediately</returns>
    [HttpPost("UpdateBlogFast")]
    public async Task<ActionResult> UpdateBlogFast(
        [FromBody][Required][StringLength(10000, MinimumLength = 1)] string blogText,
        CancellationToken cancellationToken)
    {
        var blog = new Blog { Text = blogText };

        await _repository.UpdateBlog(blog, cancellationToken);

        // Delegate the blog auditing to another task on the threadpool
        _fireForgetRepositoryHandler.Execute(async (repository, ct) =>
        {
            // Will receive its own scoped repository on the executing task
            await repository.AuditBlogUpdate(new BlogAudit(blog), ct);
        });

        _logger.LogInformation("Blog updated, audit delegated to background task");
        return Ok();
    }
}

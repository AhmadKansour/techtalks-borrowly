
using Borrowly.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.Controllers;

[ApiController]
[Route("api/database-health")]
public class DatabaseHealthController : ControllerBase
{
    private readonly BorrowlyDbContext _dbContext;
    private readonly ILogger<DatabaseHealthController> _logger;

    public DatabaseHealthController(
        BorrowlyDbContext dbContext,
        ILogger<DatabaseHealthController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> CheckDatabase()
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync();

            if (canConnect)
            {
                return Ok(new
                {
                    status = "Connected",
                    database = "BorrowlyDb"
                });
            }

            return StatusCode(503, new
            {
                status = "Database unavailable"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database connection check failed.");

            return StatusCode(503, new
            {
                status = "Database connection failed"
            });
        }
    }
}

using CARD_system.Services;
using Microsoft.AspNetCore.Mvc;

namespace CARD_system.Controllers;

public class LogsController : Controller
{
    private const int PageSize = 20;
    private readonly BackendApiClient _api;

    public LogsController(BackendApiClient api) => _api = api;

    public async Task<IActionResult> Index(int page = 0)
        => View(await _api.GetAccessLogsAsync(Math.Max(page, 0), PageSize));
}

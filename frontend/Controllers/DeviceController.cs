using CARD_system.Services;
using Microsoft.AspNetCore.Mvc;

namespace CARD_system.Controllers;

public class DeviceController : Controller
{
    private readonly BackendApiClient _api;

    public DeviceController(BackendApiClient api) => _api = api;

    // Polled by the dashboard JS so the lock state/battery stay fresh without a page reload.
    [HttpGet]
    public async Task<IActionResult> Status() => Json(await _api.GetDeviceStatusAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock()
    {
        var r = await _api.LockAsync();
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? "Lock command sent." : r.Error;
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock()
    {
        var r = await _api.UnlockAsync();
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? "Unlock command sent." : r.Error;
        return RedirectToAction("Index", "Home");
    }
}

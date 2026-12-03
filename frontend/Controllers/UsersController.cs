using CARD_system.Models;
using CARD_system.Services;
using Microsoft.AspNetCore.Mvc;

namespace CARD_system.Controllers;

public class UsersController : Controller
{
    private readonly BackendApiClient _api;

    public UsersController(BackendApiClient api) => _api = api;

    public async Task<IActionResult> Index() => View(await _api.GetUsersAsync());

    public async Task<IActionResult> Details(int id)
    {
        var user = await _api.GetUserAsync(id);
        if (user is null) return NotFound();

        return View(new UserDetailsViewModel
        {
            User = user,
            Credentials = await _api.GetCredentialsAsync(id),
            NewCredential = new CredentialFormModel { UserId = id }
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new UserFormModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _api.CreateUserAsync(model);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not create user.");
            return View(model);
        }

        TempData["Success"] = $"{model.FirstName} {model.LastName} was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _api.GetUserAsync(id);
        if (user is null) return NotFound();

        return View(new UserFormModel { Id = user.Id, FirstName = user.FirstName, LastName = user.LastName, Role = user.Role });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _api.UpdateUserAsync(id, model);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not update user.");
            return View(model);
        }

        TempData["Success"] = "User updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        var result = await _api.DeactivateUserAsync(id);
        TempData[result.Ok ? "Success" : "Error"] = result.Ok ? "User deactivated. Their audit trail is kept." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}

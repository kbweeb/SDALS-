using CARD_system.Models;
using CARD_system.Services;
using Microsoft.AspNetCore.Mvc;

namespace CARD_system.Controllers;

public class CredentialsController : Controller
{
    private readonly BackendApiClient _api;

    public CredentialsController(BackendApiClient api) => _api = api;

    // Every lock slot mapped to a person, across all users.
    public async Task<IActionResult> Index()
    {
        var users = await _api.GetUsersAsync();
        return View(await _api.GetAllCredentialsAsync(users));
    }

    // The form lives inside UserDetailsViewModel, so its fields post as "NewCredential.Index", "NewCredential.Type", ...
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = nameof(UserDetailsViewModel.NewCredential))] CredentialFormModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Choose a credential type and a slot index (0 or higher).";
            return RedirectToAction("Details", "Users", new { id = model.UserId });
        }

        var result = await _api.AddCredentialAsync(model);
        TempData[result.Ok ? "Success" : "Error"] = result.Ok ? "Credential slot mapped." : result.Error;
        return RedirectToAction("Details", "Users", new { id = model.UserId });
    }

    // returnTo=credentials sends you back to the all-credentials page instead of the user's page.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int userId, string? returnTo = null)
    {
        var result = await _api.DeleteCredentialAsync(id);
        TempData[result.Ok ? "Success" : "Error"] = result.Ok ? "Credential mapping removed." : result.Error;

        return returnTo == "credentials"
            ? RedirectToAction(nameof(Index))
            : RedirectToAction("Details", "Users", new { id = userId });
    }
}

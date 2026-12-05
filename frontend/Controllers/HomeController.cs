using CARD_system.Models;
using CARD_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CARD_system.Controllers
{
    public class HomeController : Controller
    {
        private readonly BackendApiClient _api;

        public HomeController(BackendApiClient api) => _api = api;

        // Overview dashboard
        public async Task<IActionResult> Index()
        {
            var deviceTask = _api.GetDeviceStatusAsync();
            var logsTask = _api.GetAccessLogsAsync(0, 50);
            var usersTask = _api.GetUsersAsync();
            await Task.WhenAll(deviceTask, logsTask, usersTask);

            var users = usersTask.Result;
            var logs = logsTask.Result.Items;
            var credentials = await _api.GetAllCredentialsAsync(users);

            return View(new DashboardViewModel
            {
                Device = deviceTask.Result,
                Recent = logs.Take(8).ToList(),
                TotalUsers = users.Count,
                ActiveUsers = users.Count(u => u.Active),
                CredentialCount = credentials.Count,
                Granted = logs.Count(l => l.Status == "AUTHORIZED"),
                Denied = logs.Count(l => l.Status == "DENIED"),
                Tamper = logs.Count(l => l.Status == "TAMPER")
            });
        }

        [AllowAnonymous]
        public IActionResult BackendDown() => View();

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

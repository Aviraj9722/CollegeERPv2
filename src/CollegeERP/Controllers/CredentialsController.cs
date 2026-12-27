using System.Text.Json;
using CollegeERP.Models;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Controllers;

public sealed class CredentialsController : Controller
{
    private const string Key = "IssuedCredentials";

    // Reading TempData removes it, so the temporary password is shown only once.
    [HttpGet("/credentials"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Index() => TempData[Key] is string json
        ? View(JsonSerializer.Deserialize<IssuedCredentials>(json))
        : LocalRedirect("/");

    public static IActionResult Show(Controller controller, IssuedCredentials credentials)
    {
        controller.TempData[Key] = JsonSerializer.Serialize(credentials);
        return controller.LocalRedirect("/credentials");
    }
}

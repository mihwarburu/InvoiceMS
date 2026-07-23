using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[AllowAnonymous]
public class LockController : Controller
{
    public IActionResult Index() => View();
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Persistence.Identity;
using Persistence;
using WebApp.Models;

namespace WebApp.Controllers;

public class AccountController(UserManager<User> users, SignInManager<User> signIn, BankService bank) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        if (!string.IsNullOrEmpty(returnUrl)) ViewBag.Message = "No tiene permiso para acceder a esta seccion.";
        return View(new LoginModel());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByNameAsync(model.UserName);
        if (user == null || !(await signIn.CheckPasswordSignInAsync(user, model.Password, true)).Succeeded)
        {
            ModelState.AddModelError("", "Los datos de acceso son invalidos.");
            return View(model);
        }
        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electronico registrado para poder acceder al sistema.");
            return View(model);
        }
        var roles = await users.GetRolesAsync(user);
        if (!roles.Any(x => x is "Administrador" or "Cajero" or "Cliente") || roles.Contains("Comercio"))
        {
            ModelState.AddModelError("", "Este usuario no tiene permisos para acceder a la aplicacion web.");
            return View(model);
        }
        await signIn.SignInAsync(user, false);
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult Denied() => View();

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Activate(string token)
    {
        try { await bank.Activate(token); TempData["Message"] = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesion."; }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Login));
    }
    [AllowAnonymous, HttpGet]
    public IActionResult RequestReset() => View();
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> RequestReset(string name)
    {
        try
        {
            var sent = await bank.RequestReset(name,$"{Request.Scheme}://{Request.Host}");
            TempData["Message"] = sent ? "Se ha enviado un enlace de restablecimiento al correo registrado." : "Solicitud registrada, pero no fue posible enviar el correo. Contacte al administrador.";
        }
        catch(InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(RequestReset));
    }
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Reset(string token)
    {
        try { await bank.FindToken(token,"Reset"); return View(model:token); }
        catch(InvalidOperationException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Login)); }
    }
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Reset(string token,string password,string confirm)
    {
        try { await bank.Reset(token,password,confirm); TempData["Message"] = "Su contrasena ha sido restablecida correctamente."; return RedirectToAction(nameof(Login)); }
        catch(InvalidOperationException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Reset),new {token}); }
    }
}
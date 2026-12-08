using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Persistence;
using Persistence.Identity;

namespace WebApp.Controllers;

[Authorize(Roles = "Administrador,Cajero,Cliente")]
public class HomeController(BankDb db, UserManager<User> users, BankService bank) : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Administrador")) return RedirectToAction(nameof(Admin));
        if (User.IsInRole("Cajero")) return RedirectToAction(nameof(Cashier));
        return RedirectToAction(nameof(Client));
    }
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Admin()
    {
        var clients = await users.GetUsersInRoleAsync("Cliente");
        var ids = clients.Select(x => x.Id).ToList();
        var today = DateTime.UtcNow.AddHours(-4).Date.AddHours(4);
        var moves = await db.Movements.ToListAsync();
        var payments = moves.Where(x => x.Status == "Aprobada" && (x.Operation == "Pago tarjeta" || x.Operation == "Pago prestamo")).ToList();
        var accounts = await db.Accounts.CountAsync(x => x.IsActive && ids.Contains(x.UserId));
        var loans = await db.Loans.CountAsync(x => x.IsActive && ids.Contains(x.UserId));
        var cards = await db.Cards.CountAsync(x => x.IsActive && ids.Contains(x.UserId));
        return View(new Dictionary<string,string> {
            ["Transacciones historicas"] = moves.Count.ToString(), ["Transacciones del dia"] = moves.Count(x => x.CreatedAt >= today && x.CreatedAt < today.AddDays(1)).ToString(),
            ["Pagos historicos"] = payments.Count.ToString(), ["Pagos del dia"] = payments.Count(x => x.CreatedAt >= today && x.CreatedAt < today.AddDays(1)).ToString(),
            ["Clientes activos"] = clients.Count(x => x.IsActive).ToString(), ["Clientes inactivos"] = clients.Count(x => !x.IsActive).ToString(),
            ["Productos activos"] = (accounts+loans+cards).ToString(), ["Cuentas activas"] = (await db.Accounts.CountAsync(x=>x.IsActive)).ToString(), ["Prestamos vigentes"] = loans.ToString(), ["Tarjetas activas"] = cards.ToString(), ["Deuda promedio"] = "RD$ " + (await bank.AverageDebt()).ToString("N2") });
    }
    [Authorize(Roles = "Cajero")]
    public IActionResult Cashier() => RedirectToAction("Index", "Portal");
    [Authorize(Roles = "Cliente")]
    public IActionResult Client() => RedirectToAction("Index", "Portal");
}
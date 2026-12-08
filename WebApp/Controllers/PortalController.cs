using Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Persistence;
using System.Security.Claims;
using WebApp.Models;

namespace WebApp.Controllers;

[Authorize(Roles = "Cliente,Cajero")]
[AutoValidateAntiforgeryToken]
public class PortalController(BankDb db, OperationService operations) : Controller
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Cashier => User.IsInRole("Cajero");
    private async Task<PortalModel> Model(Operation? form = null)
    {
        var model = new PortalModel { Cashier = Cashier, Form = form ?? new Operation() };
        model.Accounts = await db.Accounts.Where(x => x.IsActive && (Cashier || x.UserId == Actor)).OrderBy(x => x.Number).ToListAsync();
        model.Loans = await db.Loans.Where(x => x.IsActive && (Cashier || x.UserId == Actor)).ToListAsync();
        model.Cards = await db.Cards.Where(x => x.IsActive && (Cashier || x.UserId == Actor)).ToListAsync();
        model.Beneficiaries = await db.Beneficiaries.Include(x => x.Account).Where(x => x.UserId == Actor).ToListAsync();
        var ids = model.Accounts.Select(x => x.UserId).Concat(model.Beneficiaries.Select(x => x.Account.UserId)).Concat(model.Loans.Select(x => x.UserId)).Concat(model.Cards.Select(x => x.UserId)).Distinct().ToList();
        model.Names = await db.Users.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName);
        if (Cashier)
        {
            var today = DateTime.UtcNow.AddHours(-4).Date.AddHours(4);
            var list = await db.Movements.Where(x => x.UserId == Actor && x.CreatedAt >= today && x.CreatedAt < today.AddDays(1)).ToListAsync();
            var groups = list.GroupBy(x => x.Reference).Select(x => x.First()).ToList();
            model.Stats = new() { ["Transacciones hoy"] = groups.Count, ["Pagos hoy"] = groups.Count(x => x.Status == "Aprobada" && (x.Operation == "Pago tarjeta" || x.Operation == "Pago prestamo")), ["Depositos hoy"] = groups.Count(x => x.Operation == "Deposito" && x.Status == "Aprobada"), ["Retiros hoy"] = groups.Count(x => x.Operation == "Retiro" && x.Status == "Aprobada"), ["Transferencias hoy"] = groups.Count(x => x.Operation == "Terceros" && x.Status == "Aprobada"), ["Rechazadas hoy"] = groups.Count(x => x.Status == "Rechazada") };
        }
        return model;
    }
    public async Task<IActionResult> Index() => View(await Model());
    public async Task<IActionResult> Form(string kind)
    {
        if (!(Cashier ? OperationService.CashierKinds : OperationService.ClientKinds).Contains(kind)) return Forbid();
        return View(await Model(new Operation { Kind = kind }));
    }
    [HttpPost]
    public async Task<IActionResult> Preview(Operation form)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Datos invalidos."; return RedirectToAction(nameof(Form), new { kind = form.Kind }); }
        try { ViewBag.Description = await operations.Describe(form, Actor, Cashier); return View("Confirm", form); }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Form), new { kind = form.Kind }); }
    }
    [HttpPost]
    public async Task<IActionResult> Execute(Operation form)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Datos invalidos."; return RedirectToAction(nameof(Index)); }
        try { TempData["Message"] = await operations.Execute(form, Actor, Cashier); }
        catch (InvalidOperationException ex) { HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PortalController>>().LogWarning("Operacion del portal rechazada por una regla de negocio."); TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> Beneficiaries() => View(await Model());
    [Authorize(Roles = "Cliente"), HttpPost]
    public async Task<IActionResult> Add(string number)
    {
        try { await operations.AddBeneficiary(Actor, number); TempData["Message"] = "Beneficiario agregado."; }
        catch (InvalidOperationException ex) { HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PortalController>>().LogWarning("Operacion del portal rechazada por una regla de negocio."); TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Beneficiaries));
    }
    [Authorize(Roles = "Cliente"), HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        try { await operations.RemoveBeneficiary(Actor, id); TempData["Message"] = "Beneficiario eliminado."; }
        catch (InvalidOperationException ex) { HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PortalController>>().LogWarning("Operacion del portal rechazada por una regla de negocio."); TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Beneficiaries));
    }
    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> Detail(string type, int id)
    {
        var result = new PortalDetail();
        if (type == "account")
        {
            var item = await db.Accounts.Include(x => x.Movements).SingleOrDefaultAsync(x => x.Id == id && x.UserId == Actor);
            if (item == null) return NotFound();
            result.Title = "Cuenta " + item.Number + " | RD$ " + item.Balance.ToString("N2");
            result.Headers = ["Fecha", "Tipo", "Operacion", "Monto RD$", "Detalle", "Estado"];
            result.Rows = item.Movements.OrderByDescending(x => x.CreatedAt).Select(x => new[] { x.CreatedAt.ToString("g"), x.Type, x.Operation, x.Amount.ToString("N2"), x.Description, x.Status }).ToList();
        }
        else if (type == "loan")
        {
            var item = await db.Loans.Include(x => x.Installments).SingleOrDefaultAsync(x => x.Id == id && x.UserId == Actor);
            if (item == null) return NotFound();
            result.Title = "Prestamo " + item.Number + " | Deuda RD$ " + item.Debt.ToString("N2");
            result.Headers = ["Cuota", "Vencimiento", "Capital", "Interes", "Monto", "Pagado", "Estado"];
            result.Rows = item.Installments.OrderBy(x => x.Number).Select(x => new[] { x.Number.ToString(), x.DueDate.ToString("d"), x.Principal.ToString("N2"), x.Interest.ToString("N2"), x.Amount.ToString("N2"), x.Paid.ToString("N2"), x.Paid >= x.Amount ? "Pagada" : x.DueDate.Date < DateTime.UtcNow.Date ? "Atrasada" : x.Paid > 0 ? "Parcial" : "Pendiente" }).ToList();
        }
        else if (type == "card")
        {
            var item = await db.Cards.Include(x => x.Consumptions).SingleOrDefaultAsync(x => x.Id == id && x.UserId == Actor);
            if (item == null) return NotFound();
            result.Title = "Tarjeta **** " + item.Number[^4..] + " | Deuda RD$ " + item.Debt.ToString("N2");
            result.Headers = ["Fecha", "Comercio / Operacion", "Monto", "Estado"];
            result.Rows = item.Consumptions.OrderByDescending(x => x.CreatedAt).Select(x => new[] { x.CreatedAt.ToString("g"), x.Description, x.Amount.ToString("N2"), x.Status }).ToList();
        }
        else return NotFound();
        return View(result);
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Persistence;
using Persistence.Identity;
using WebApp.Models;

namespace WebApp.Controllers;

[Authorize(Roles = "Administrador")]
public class AdminController(BankDb db, UserManager<User> users, BankService bank) : Controller
{
    private string Actor => users.GetUserId(User)!;
    private string BaseUrl => $"{Request.Scheme}://{Request.Host}";
    private async Task<IActionResult> Run(string module, Func<Task> action)
    {
        try { await action(); TempData["Message"] ??= "Operacion completada."; }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { module });
    }
    public async Task<IActionResult> Index(string module = "users", int page = 1, string? search = null, string? filter = null, string? type = null)
    {
        if (!new[] { "users", "accounts", "loans", "cards" }.Contains(module)) return NotFound();
        var model = new AdminModel { Module = module, Page = Math.Max(1, page), Search = search ?? "", Filter = filter ?? (module == "users" ? "all" : "active"), Type = type ?? "all" };
        var all = await users.Users.ToListAsync();
        var clients = await users.GetUsersInRoleAsync("Cliente");
        model.Clients = clients.Where(x => x.IsActive).Select(x => (x.Id, x.FirstName + " " + x.LastName + " - " + x.Document)).ToList();
        var names = all.ToDictionary(x => x.Id);
        bool Match(string id) => names.TryGetValue(id, out var u) && (string.IsNullOrEmpty(search) || u.Document.Contains(search));
        string Name(string id) => names.TryGetValue(id, out var u) ? u.FirstName + " " + u.LastName : "";
        bool State(bool active) => model.Filter == "all" || (model.Filter == "active" && active) || (model.Filter == "inactive" && !active);
        if (module == "users")
        {
            model.Title = "Gestion de usuarios"; model.Headers = ["Nombre", "Cedula", "Usuario", "Correo", "Rol", "Estado"];
            foreach (var u in all.AsEnumerable().Reverse())
            {
                var role = (await users.GetRolesAsync(u)).FirstOrDefault() ?? "";
                if (role == "Comercio" || (model.Filter != "all" && role != model.Filter) || !Match(u.Id)) continue;
                model.Rows.Add(new(u.Id, [Name(u.Id), u.Document, u.UserName ?? "", u.Email ?? "", role, u.IsActive ? "Activo" : "Inactivo"], u.IsActive, u.Id != Actor, u.Id != Actor));
            }
        }
        if (module == "accounts")
        {
            model.Title = "Gestion de cuentas de ahorro"; model.Headers = ["Numero", "Cliente", "Tipo", "Balance RD$", "Estado"];
            model.Rows = (await db.Accounts.OrderByDescending(x => x.Id).ToListAsync()).Where(x => Match(x.UserId) && State(x.IsActive) && (model.Type == "all" || (model.Type == "main") == x.IsMain)).Select(x => new AdminRow(x.Id.ToString(), [x.Number, Name(x.UserId), x.IsMain ? "Principal" : "Secundaria", x.Balance.ToString("N2"), x.IsActive ? "Activa" : "Cancelada"], x.IsActive, !x.IsMain && x.IsActive)).ToList();
        }
        if (module == "loans")
        {
            model.Title = "Gestion de prestamos"; model.Headers = ["Numero", "Cliente", "Monto RD$", "Tasa anual", "Deuda RD$", "Estado"];
            model.Rows = (await db.Loans.OrderByDescending(x => x.Id).ToListAsync()).Where(x => Match(x.UserId) && State(x.IsActive)).Select(x => new AdminRow(x.Id.ToString(), [x.Number, Name(x.UserId), x.Amount.ToString("N2"), x.Rate.ToString("0.##") + "%", x.Debt.ToString("N2"), x.IsActive ? "Activo" : "Saldado"], x.IsActive, false, x.IsActive)).ToList();
        }
        if (module == "cards")
        {
            model.Title = "Gestion de tarjetas de credito"; model.Headers = ["Tarjeta", "Cliente", "Limite RD$", "Deuda RD$", "Disponible RD$", "Vencimiento", "Estado"];
            model.Rows = (await db.Cards.OrderByDescending(x => x.Id).ToListAsync()).Where(x => Match(x.UserId) && State(x.IsActive)).Select(x => new AdminRow(x.Id.ToString(), ["**** **** **** " + x.Number[^4..], Name(x.UserId), x.Limit.ToString("N2"), x.Debt.ToString("N2"), (x.Limit-x.Debt).ToString("N2"), x.Expiration.ToString("MM/yy"), x.IsActive ? "Activa" : "Cancelada"], x.IsActive, x.IsActive && x.Debt == 0, x.IsActive)).ToList();
        }
        model.Pages = Math.Max(1, (model.Rows.Count + 19) / 20); model.Page = Math.Min(model.Page, model.Pages);
        model.Rows = model.Rows.Skip((model.Page - 1) * 20).Take(20).ToList();
        return View(model);
    }
    [HttpGet]
    public async Task<IActionResult> UserForm(string? id)
    {
        if (id == null) return View(new UserForm());
        var u = await users.FindByIdAsync(id);
        if (u == null || u.Id == Actor || await users.IsInRoleAsync(u, "Comercio")) return Forbid();
        return View(new UserForm { Id = id, First = u.FirstName, Last = u.LastName, Document = u.Document, Email = u.Email ?? "", Name = u.UserName ?? "", Role = (await users.GetRolesAsync(u)).FirstOrDefault() ?? "" });
    }
    [HttpPost]
    public async Task<IActionResult> UserForm(UserForm m)
    {
        if (!ModelState.IsValid || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(m.Email)) { ModelState.AddModelError("", "Revise los datos ingresados."); return View(m); }
        try
        {
            if (string.IsNullOrEmpty(m.Id))
            {
                if (!await bank.CreateUser(m.First,m.Last,m.Document,m.Email,m.Name,m.Password ?? "",m.Confirm ?? "",m.Role,m.Amount,Actor,BaseUrl)) TempData["Message"] = "Usuario creado. No fue posible enviar el correo de activacion.";
            }
            else await bank.EditUser(m.Id,m.First,m.Last,m.Document,m.Email,m.Name,m.Password,m.Confirm,m.Amount,Actor);
            TempData["Message"] ??= "Usuario guardado."; return RedirectToAction(nameof(Index), new { module = "users" });
        }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View(m); }
    }
    [HttpPost] public Task<IActionResult> Status(string id) => Run("users", () => bank.Status(id, Actor));
    [HttpPost] public Task<IActionResult> AccountCreate(ProductForm m) => Run("accounts", async () => { BankService.Check(ModelState.IsValid, "Datos invalidos."); await bank.CreateAccount(m.ClientId,m.Amount,Actor); });
    [HttpPost] public Task<IActionResult> AccountCancel(int id) => Run("accounts", () => bank.CancelAccount(id,Actor));
    [HttpPost] public async Task<IActionResult> LoanCreate(ProductForm m)
    {
        try
        {
            BankService.Check(ModelState.IsValid, "Datos invalidos.");
            if (!await bank.CreateLoan(m.ClientId,m.Amount,m.Rate,m.Months,m.Confirm,Actor)) return View("Risk",m);
            TempData["Message"] = "Prestamo asignado correctamente.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { module = "loans" });
    }
    [HttpPost] public Task<IActionResult> LoanRate(int id, decimal value) => Run("loans", async () => { BankService.Check(ModelState.IsValid,"Tasa invalida."); if (!await bank.Rate(id,value,Actor)) TempData["Message"] = "Tasa actualizada. No fue posible enviar el correo."; });
    [HttpPost] public Task<IActionResult> CardCreate(ProductForm m) => Run("cards", async () => { BankService.Check(ModelState.IsValid,"Datos invalidos."); if (!await bank.CreateCard(m.ClientId,m.Amount,Actor)) TempData["Message"] = "Tarjeta creada. No fue posible enviar el correo."; });
    [HttpPost] public Task<IActionResult> CardLimit(int id, decimal value) => Run("cards", async () => { BankService.Check(ModelState.IsValid,"Limite invalido."); if (!await bank.Limit(id,value)) TempData["Message"] = "Limite actualizado. No fue posible enviar el correo."; });
    [HttpPost] public Task<IActionResult> CardCancel(int id) => Run("cards", () => bank.CancelCard(id,Actor));
    public async Task<IActionResult> Detail(string module, int id)
    {
        var m = new AdminModel { Module = module };
        if (module == "accounts")
        {
            var a = await db.Accounts.FindAsync(id); if (a == null) return NotFound();
            m.Title = "Historial de cuenta " + a.Number; m.Headers = ["Fecha","Tipo","Operacion","Monto RD$","Estado"];
            m.Rows = (await db.Movements.Where(x => x.AccountId == id).OrderByDescending(x => x.Id).ToListAsync()).Select(x => new AdminRow("",[x.CreatedAt.ToString("dd/MM/yyyy HH:mm"),x.Type,x.Operation,x.Amount.ToString("N2"),x.Status],true)).ToList();
        }
        else if (module == "loans")
        {
            var l = await db.Loans.Include(x => x.Installments).SingleOrDefaultAsync(x => x.Id == id); if (l == null) return NotFound();
            m.Title = "Tabla de amortizacion " + l.Number; m.Headers = ["Cuota","Vencimiento","Capital","Interes","Monto","Pagado","Estado"];
            m.Rows = l.Installments.OrderBy(x => x.Number).Select(x => new AdminRow("",[x.Number.ToString(),x.DueDate.ToString("dd/MM/yyyy"),x.Principal.ToString("N2"),x.Interest.ToString("N2"),x.Amount.ToString("N2"),x.Paid.ToString("N2"),x.Paid >= x.Amount ? "Pagada" : x.DueDate.Date < DateTime.UtcNow.Date ? "Atrasada" : x.Paid > 0 ? "Parcial" : "Pendiente"],true)).ToList();
        }
        else if (module == "cards")
        {
            var c = await db.Cards.FindAsync(id); if (c == null) return NotFound();
            m.Title = "Consumos de tarjeta **** " + c.Number[^4..]; m.Headers = ["Fecha","Descripcion","Monto","Estado"];
            m.Rows = (await db.Consumptions.Where(x => x.CardId == id).OrderByDescending(x => x.Id).ToListAsync()).Select(x => new AdminRow("",[x.CreatedAt.ToString("dd/MM/yyyy HH:mm"),x.Description,x.Amount.ToString("N2"),x.Status],true)).ToList();
        }
        else return NotFound();
        return View(m);
    }
}
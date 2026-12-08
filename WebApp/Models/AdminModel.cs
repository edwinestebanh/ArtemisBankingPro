namespace WebApp.Models;

public class AdminModel
{
    public string Module { get; set; } = "";
    public string Title { get; set; } = "";
    public string[] Headers { get; set; } = [];
    public List<AdminRow> Rows { get; set; } = [];
    public List<(string Id, string Name)> Clients { get; set; } = [];
    public int Page { get; set; } = 1;
    public int Pages { get; set; } = 1;
    public string Search { get; set; } = "";
    public string Filter { get; set; } = "";
    public string Type { get; set; } = "";
}
public record AdminRow(string Id, string[] Values, bool Active, bool CanCancel = false, bool CanEdit = false);
public class UserForm
{
    public string? Id { get; set; }
    public string First { get; set; } = "";
    public string Last { get; set; } = "";
    public string Document { get; set; } = "";
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Password { get; set; }
    public string? Confirm { get; set; }
    public string Role { get; set; } = "Cliente";
    public decimal Amount { get; set; }
}
public class ProductForm
{
    public string ClientId { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Rate { get; set; }
    public int Months { get; set; } = 12;
    public bool Confirm { get; set; }
}
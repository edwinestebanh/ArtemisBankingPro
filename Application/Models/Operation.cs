namespace Application.Models;

public class Operation
{
    public string Kind { get; set; } = "";
    public string? Source { get; set; }
    public string? Target { get; set; }
    public int Product { get; set; }
    public decimal Amount { get; set; }
}
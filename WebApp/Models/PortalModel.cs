using Application.Models;
using Domain.Entities;

namespace WebApp.Models;

public class PortalModel
{
    public bool Cashier { get; set; }
    public Operation Form { get; set; } = new();
    public List<Account> Accounts { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
    public List<Card> Cards { get; set; } = [];
    public List<Beneficiary> Beneficiaries { get; set; } = [];
    public Dictionary<string,string> Names { get; set; } = [];
    public Dictionary<string,int> Stats { get; set; } = [];
}
public class PortalDetail
{
    public string Title { get; set; } = "";
    public string[] Headers { get; set; } = [];
    public List<string[]> Rows { get; set; } = [];
}
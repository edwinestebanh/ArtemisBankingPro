using AutoMapper;
using Domain.Entities;

namespace Application.Models;

public class CommerceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Email { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Rnc { get; set; } = "";
    public bool IsActive { get; set; }
}

public class AccountDto
{
    public string Id { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientFullName { get; set; } = "";
    public string Identification { get; set; } = "";
    public decimal Balance { get; set; }
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class BankProfile : Profile
{
    public BankProfile()
    {
        CreateMap<Commerce, CommerceDto>()
            .ForMember(d => d.Description, o => o.MapFrom(s => s.Address))
            .ForMember(d => d.PhoneNumber, o => o.MapFrom(s => s.Phone));
        CreateMap<CommerceInput, Commerce>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.Ignore())
            .ForMember(d => d.Address, o => o.MapFrom(s => s.Description ?? ""))
            .ForMember(d => d.Phone, o => o.MapFrom(s => s.PhoneNumber));
        CreateMap<Account, AccountDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id.ToString()))
            .ForMember(d => d.AccountNumber, o => o.MapFrom(s => s.Number))
            .ForMember(d => d.ClientId, o => o.MapFrom(s => s.UserId))
            .ForMember(d => d.ClientFullName, o => o.Ignore())
            .ForMember(d => d.Identification, o => o.Ignore())
            .ForMember(d => d.Type, o => o.MapFrom(s => s.IsMain ? "Principal" : "Secundaria"))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.IsActive ? "Activa" : "Cancelada"));
    }
}
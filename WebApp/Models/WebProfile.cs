using AutoMapper;
using Persistence.Identity;

namespace WebApp.Models;

public class WebProfile : Profile
{
    public WebProfile()
    {
        CreateMap<User, UserForm>()
            .ForMember(d => d.First, o => o.MapFrom(s => s.FirstName))
            .ForMember(d => d.Last, o => o.MapFrom(s => s.LastName))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.UserName ?? ""))
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email ?? ""))
            .ForMember(d => d.Password, o => o.Ignore())
            .ForMember(d => d.Confirm, o => o.Ignore())
            .ForMember(d => d.Role, o => o.Ignore())
            .ForMember(d => d.Amount, o => o.Ignore());
    }
}
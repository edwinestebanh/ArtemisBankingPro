using Application.Models;
using AutoMapper;
using Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace UnitTests;

public class MappingTests
{
    private readonly MapperConfiguration config = new(c => c.AddProfile<BankProfile>(), NullLoggerFactory.Instance);

    [Fact]
    public void ConfigurationIsValid()
    {
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void CommerceEditPreservesStatusAndId()
    {
        var entity = new Commerce { Id = 7, IsActive = false };
        config.CreateMapper().Map(new CommerceInput("Tienda", "Local", "demo@example.invalid", "8095551234", "101999999"), entity);
        Assert.Equal(7, entity.Id);
        Assert.False(entity.IsActive);
        Assert.Equal("Local", entity.Address);
        var dto = config.CreateMapper().Map<CommerceDto>(entity);
        Assert.Equal("8095551234", dto.PhoneNumber);
    }

    [Fact]
    public void AccountMappingPreservesBalance()
    {
        var dto = config.CreateMapper().Map<AccountDto>(new Account { Id = 4, Number = "123456789", Balance = 125.50m, IsMain = true });
        Assert.Equal("4", dto.Id);
        Assert.Equal("123456789", dto.AccountNumber);
        Assert.Equal(125.50m, dto.Balance);
        Assert.Equal("Principal", dto.Type);
        Assert.Equal("Activa", dto.Status);
    }
}
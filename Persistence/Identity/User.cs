using Microsoft.AspNetCore.Identity;

namespace Persistence.Identity;

public class User : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Document { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int? CommerceId { get; set; }
}
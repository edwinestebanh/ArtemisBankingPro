using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

public class LoginModel
{
    [Required(ErrorMessage = "El nombre de usuario es requerido.")]
    public string UserName { get; set; } = string.Empty;
    [Required(ErrorMessage = "La contrasena es requerida.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
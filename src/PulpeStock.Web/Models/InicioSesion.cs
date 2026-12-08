using System.ComponentModel.DataAnnotations;

namespace PulpeStock.Web.Models;

public sealed class InicioSesion
{
    [Required(ErrorMessage = "Ingresá tu correo.")]
    [EmailAddress(ErrorMessage = "Ingresá un correo válido.")]
    [StringLength(254)]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá tu contraseña.")]
    [DataType(DataType.Password)]
    [StringLength(128)]
    public string Clave { get; set; } = string.Empty;
}

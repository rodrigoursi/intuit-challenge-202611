using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.DTOs;

public class ActualizarAfiliadoDto
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El DNI es obligatorio.")]
    public string DNI { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Models;

namespace ConsultasPlan.DTOs;

public class CrearConsultaDto
{
    [Required(ErrorMessage = "El afiliado es obligatorio.")]
    public int? AfiliadoId { get; set; }

    [Required(ErrorMessage = "El profesional es obligatorio.")]
    public int? ProfesionalId { get; set; }

    [Required(ErrorMessage = "La fecha y hora son obligatorias.")]
    public DateTime? FechaHora { get; set; }

    [Required(ErrorMessage = "La modalidad es obligatoria.")]
    [EnumDataType(typeof(ModalidadConsulta), ErrorMessage = "La modalidad informada no es válida.")]
    public ModalidadConsulta? Modalidad { get; set; }

    public string Motivo { get; set; } = string.Empty;
}

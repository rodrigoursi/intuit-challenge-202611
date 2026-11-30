namespace ConsultasPlan.Models;

public class CupoAfiliado
{
    public int Id { get; set; }
    public int AfiliadoId { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int CuposOcupados { get; set; }
    public Afiliado? Afiliado { get; set; }
}

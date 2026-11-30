namespace ConsultasPlan.Configuration;

public class PoliticaCuposOptions
{
    public const string Seccion = "PoliticaCupos";

    public int LimiteAnual { get; set; }
    public int LimiteMensual { get; set; }
    public bool RecalcularAlInicio { get; set; }
}

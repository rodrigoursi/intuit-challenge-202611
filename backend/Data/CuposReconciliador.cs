using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ConsultasPlan.Models;
using System.Data;

namespace ConsultasPlan.Data;

public static class CuposReconciliador
{
    public static void Reconciliar(AppDbContext db, ILogger? logger = null)
    {
        logger?.LogInformation("Iniciando reconciliación de cupos de nutrición presencial.");

        int creados = 0;
        int actualizados = 0;
        int enCero = 0;

        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            var consultas = db.Consultas
                .Where(c => c.AfiliadoId != null)
                .Where(c => c.Modalidad == ModalidadConsulta.Presencial)
                .Where(c => c.Estado == EstadoConsulta.Pendiente
                    || c.Estado == EstadoConsulta.Confirmado
                    || c.Estado == EstadoConsulta.Atendido)
                .Include(c => c.Profesional)
                .ToList();

            var consultasQueOcupan = consultas
                .Where(c => c.Profesional != null
                    && c.Profesional.Especialidad.Trim()
                        .Equals(Especialidades.Nutricion, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var grupos = consultasQueOcupan
                .GroupBy(c => new { AfiliadoId = c.AfiliadoId!.Value, Anio = c.FechaHora.Year, Mes = c.FechaHora.Month })
                .Select(g => new
                {
                    g.Key.AfiliadoId,
                    g.Key.Anio,
                    g.Key.Mes,
                    Cantidad = g.Count()
                })
                .ToList();

            var existentes = db.CuposAfiliados.ToList();
            var porClave = existentes.ToDictionary(c => (c.AfiliadoId, c.Anio, c.Mes));

            var clavesGrupos = new HashSet<(int AfiliadoId, int Anio, int Mes)>();

            foreach (var grupo in grupos)
            {
                clavesGrupos.Add((grupo.AfiliadoId, grupo.Anio, grupo.Mes));

                if (porClave.TryGetValue((grupo.AfiliadoId, grupo.Anio, grupo.Mes), out var cupo))
                {
                    if (cupo.CuposOcupados != grupo.Cantidad)
                    {
                        cupo.CuposOcupados = grupo.Cantidad;
                        actualizados++;
                    }
                }
                else
                {
                    db.CuposAfiliados.Add(new CupoAfiliado
                    {
                        AfiliadoId = grupo.AfiliadoId,
                        Anio = grupo.Anio,
                        Mes = grupo.Mes,
                        CuposOcupados = grupo.Cantidad
                    });
                    creados++;
                }
            }

            foreach (var cupo in existentes)
            {
                if (!clavesGrupos.Contains((cupo.AfiliadoId, cupo.Anio, cupo.Mes)))
                {
                    if (cupo.CuposOcupados != 0)
                    {
                        cupo.CuposOcupados = 0;
                        enCero++;
                    }
                }
            }

            db.SaveChanges();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        logger?.LogInformation(
            "Reconciliación de cupos finalizada. Registros creados: {Creados}, actualizados: {Actualizados}, establecidos en cero: {EnCero}.",
            creados, actualizados, enCero);
    }
}

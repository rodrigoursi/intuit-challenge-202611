using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using ConsultasPlan.Configuration;
using ConsultasPlan.Data;
using ConsultasPlan.DTOs;
using ConsultasPlan.Models;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class AfiliadosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IOptions<PoliticaCuposOptions> _politicaCuposOptions;

    public AfiliadosController(AppDbContext context, IOptions<PoliticaCuposOptions> politicaCuposOptions)
    {
        _context = context;
        _politicaCuposOptions = politicaCuposOptions;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var ahora = DateTime.Now;
        var anioActual = ahora.Year;
        var mesActual = ahora.Month;
        var limiteAnual = _politicaCuposOptions.Value.LimiteAnual;
        var limiteMensual = _politicaCuposOptions.Value.LimiteMensual;

        var afiliados = await _context.Afiliados
            .OrderBy(a => a.NombreCompleto)
            .Select(a => new
            {
                a.Id,
                a.NombreCompleto,
                a.DNI,
                a.Email,
                a.Telefono,
                a.Plan,
                a.Bloqueado,
                a.FechaBloqueo,
                a.createdAt,
                a.isActive,
                CupoAnualOcupado = _context.CuposAfiliados
                    .Where(c => c.AfiliadoId == a.Id && c.Anio == anioActual)
                    .Sum(c => (int?)c.CuposOcupados) ?? 0,
                LimiteAnual = limiteAnual,
                CupoMensualOcupado = _context.CuposAfiliados
                    .Where(c => c.AfiliadoId == a.Id && c.Anio == anioActual && c.Mes == mesActual)
                    .Sum(c => (int?)c.CuposOcupados) ?? 0,
                LimiteMensual = limiteMensual
            })
            .ToListAsync();

        return Ok(afiliados);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var afiliado = await _context.Afiliados
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (afiliado == null) return NotFound();
        return Ok(afiliado);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearAfiliadoDto dto)
    {
        var trimmedDni = dto.DNI.Trim();

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            bool dniExists = await _context.Afiliados
                .AnyAsync(a => a.DNI.Trim() == trimmedDni);

            if (dniExists)
            {
                await transaction.RollbackAsync();
                return Conflict(new { mensaje = "Ya existe un afiliado con el DNI informado." });
            }

            var afiliado = new Afiliado
            {
                NombreCompleto = dto.NombreCompleto.Trim(),
                DNI = trimmedDni,
                Email = dto.Email,
                Telefono = dto.Telefono,
                createdAt = DateTime.UtcNow,
                isActive = true
            };

            _context.Afiliados.Add(afiliado);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { id = afiliado.Id }, afiliado);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            // La transacción no confirmada se desecha automáticamente al salir del bloque try,
            // lo que provoca un rollback silencioso.
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar el alta del afiliado en este momento. Intente nuevamente." });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] ActualizarAfiliadoDto dto)
    {
        var trimmedDni = dto.DNI.Trim();

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var existing = await _context.Afiliados
                .FirstOrDefaultAsync(a => a.Id == id);

            if (existing == null)
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            bool dniExists = await _context.Afiliados
                .AnyAsync(a => a.Id != existing.Id && a.DNI.Trim() == trimmedDni);

            if (dniExists)
            {
                await transaction.RollbackAsync();
                return Conflict(new { mensaje = "El DNI informado ya pertenece a otro afiliado." });
            }

            existing.NombreCompleto = dto.NombreCompleto.Trim();
            existing.DNI = trimmedDni;
            existing.Email = dto.Email;
            existing.Telefono = dto.Telefono;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(existing);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            // La transacción no confirmada se desecha automáticamente al salir del bloque try,
            // lo que provoca un rollback silencioso.
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar la actualización en este momento. Intente nuevamente." });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var afiliado = await _context.Afiliados
                .FirstOrDefaultAsync(a => a.Id == id);

            if (afiliado == null)
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            if (!afiliado.isActive)
            {
                // Ya está inactiva; la operación es idempotente.
                await transaction.RollbackAsync();
                return NoContent();
            }

            // Verificar si tiene consultas pendientes o confirmadas.
            bool tieneConsultasActivas = await _context.Consultas
                .AnyAsync(c => c.AfiliadoId == id &&
                               (c.Estado == EstadoConsulta.Pendiente ||
                                c.Estado == EstadoConsulta.Confirmado));

            if (tieneConsultasActivas)
            {
                await transaction.RollbackAsync();
                return Conflict(new { mensaje = "No se puede dar de baja un afiliado con consultas pendientes o confirmadas." });
            }

            // Baja lógica: marcar como inactivo.
            afiliado.isActive = false;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return NoContent();
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            // La transacción no confirmada se desecha automáticamente al salir del bloque try,
            // lo que provoca un rollback silencioso.
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar la baja del afiliado en este momento. Intente nuevamente." });
        }
    }

    private const int SqliteBusy = 5;
    private const int SqliteLocked = 6;

    private static bool EsErrorBloqueoSqlite(Exception ex)
        => ex switch
        {
            SqliteException sqlite => sqlite.SqliteErrorCode is SqliteBusy or SqliteLocked,
            DbUpdateException dbUpdate =>
                dbUpdate.InnerException is SqliteException inner &&
                inner.SqliteErrorCode is SqliteBusy or SqliteLocked,
            _ => false
        };
}

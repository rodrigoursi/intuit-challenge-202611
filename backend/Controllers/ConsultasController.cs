using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ConsultasPlan.Configuration;
using ConsultasPlan.Data;
using ConsultasPlan.DTOs;
using ConsultasPlan.Models;
using ConsultasPlan.Helpers;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class ConsultasController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IOptions<TurnosOptions> _turnosOptions;
    private readonly IOptions<PoliticaCuposOptions> _politicaCuposOptions;

    public ConsultasController(AppDbContext context, IOptions<TurnosOptions> turnosOptions, IOptions<PoliticaCuposOptions> politicaCuposOptions)
    {
        _context = context;
        _turnosOptions = turnosOptions;
        _politicaCuposOptions = politicaCuposOptions;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var consultas = await _context.Consultas
            .AsNoTracking()
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
            .OrderByDescending(c => c.FechaHora)
            .ToListAsync();
        return Ok(consultas);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var consulta = await _context.Consultas
            .AsNoTracking()
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (consulta == null) return NotFound();
        return Ok(consulta);
    }

    [HttpPost]
    public async Task<IActionResult> CrearConsulta([FromBody] CrearConsultaDto dto)
    {
        if (dto.FechaHora <= DateTime.Now)
            return BadRequest(new { mensaje = "La fecha y hora de la consulta debe ser posterior a la fecha y hora actual." });

        var fechaHora = dto.FechaHora!.Value;
        var duracionTurno = _turnosOptions.Value.DuracionTurno;

        var limiteInferior = fechaHora.AddMinutes(-duracionTurno);
        var limiteSuperior = fechaHora.AddMinutes(duracionTurno);

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var afiliado = await _context.Afiliados.FindAsync(dto.AfiliadoId!.Value);
            if (afiliado == null)
                return NotFound(new { mensaje = "Afiliado no encontrado." });

            if (!afiliado.isActive)
                return Conflict(new { mensaje = "No se puede agendar una consulta para un afiliado inactivo." });

            if (afiliado.Bloqueado)
                return BadRequest(new { mensaje = "El afiliado se encuentra bloqueado para agendar consultas." });

            var profesional = await _context.Profesionales.FindAsync(dto.ProfesionalId!.Value);
            if (profesional == null)
                return NotFound(new { mensaje = "Profesional no encontrado." });

            var profesionalOcupado = await _context.Consultas.AnyAsync(c =>
                c.ProfesionalId == dto.ProfesionalId!.Value &&
                c.Estado != EstadoConsulta.Cancelado &&
                c.FechaHora > limiteInferior &&
                c.FechaHora < limiteSuperior);
            if (profesionalOcupado)
                return BadRequest(new { mensaje = "El profesional ya tiene una consulta en ese rango horario." });

            var afiliadoOcupado = await _context.Consultas.AnyAsync(c =>
                c.AfiliadoId == dto.AfiliadoId!.Value &&
                c.Estado != EstadoConsulta.Cancelado &&
                c.FechaHora > limiteInferior &&
                c.FechaHora < limiteSuperior);
            if (afiliadoOcupado)
                return BadRequest(new { mensaje = "El afiliado ya tiene una consulta en ese rango horario." });

            var aplicaPoliticaCupos =
                profesional.Especialidad.Trim().Equals(Especialidades.Nutricion, StringComparison.OrdinalIgnoreCase) &&
                dto.Modalidad!.Value == ModalidadConsulta.Presencial;

            if (aplicaPoliticaCupos)
            {
                var anio = fechaHora.Year;
                var mes = fechaHora.Month;

                var totalAnual = await _context.CuposAfiliados
                    .Where(c => c.AfiliadoId == dto.AfiliadoId!.Value && c.Anio == anio)
                    .SumAsync(c => c.CuposOcupados);

                var cupoMensual = await _context.CuposAfiliados
                    .FirstOrDefaultAsync(c => c.AfiliadoId == dto.AfiliadoId!.Value && c.Anio == anio && c.Mes == mes);

                var cuposMensuales = cupoMensual?.CuposOcupados ?? 0;

                var limiteAnual = _politicaCuposOptions.Value.LimiteAnual;
                var limiteMensual = _politicaCuposOptions.Value.LimiteMensual;

                if (totalAnual >= limiteAnual)
                {
                    return Conflict(new
                    {
                        mensaje = $"El afiliado alcanzó el límite anual de {limiteAnual} {(limiteAnual == 1 ? "consulta" : "consultas")} de nutrición presencial para el año {anio}."
                    });
                }

                if (cuposMensuales >= limiteMensual)
                {
                    var cultura = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
                    var nombreMes = cultura.DateTimeFormat.GetMonthName(mes);
                    return Conflict(new
                    {
                        mensaje = $"El afiliado alcanzó el límite mensual de {limiteMensual} {(limiteMensual == 1 ? "consulta" : "consultas")} de nutrición presencial para {nombreMes} de {anio}."
                    });
                }

                if (cupoMensual != null)
                {
                    cupoMensual.CuposOcupados += 1;
                }
                else
                {
                    _context.CuposAfiliados.Add(new CupoAfiliado
                    {
                        AfiliadoId = dto.AfiliadoId!.Value,
                        Anio = anio,
                        Mes = mes,
                        CuposOcupados = 1
                    });
                }
            }

            var consulta = new Consulta
            {
                AfiliadoId = dto.AfiliadoId!.Value,
                ProfesionalId = dto.ProfesionalId!.Value,
                FechaHora = dto.FechaHora!.Value,
                Modalidad = dto.Modalidad!.Value,
                Motivo = dto.Motivo ?? string.Empty,
                FechaCreacion = DateTime.UtcNow,
                Estado = EstadoConsulta.Pendiente
            };

            _context.Consultas.Add(consulta);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { id = consulta.Id }, consulta);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar el agendamiento en este momento. Intente nuevamente." });
        }
    }

    private async Task LiberarCupoSiCorrespondeAsync(Consulta consulta)
    {
        if (!consulta.AfiliadoId.HasValue || consulta.Modalidad != ModalidadConsulta.Presencial)
            return;

        var profesional = await _context.Profesionales.FindAsync(consulta.ProfesionalId);
        if (profesional == null ||
            !profesional.Especialidad.Trim().Equals(Especialidades.Nutricion, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var cupo = await _context.CuposAfiliados.FirstOrDefaultAsync(c =>
            c.AfiliadoId == consulta.AfiliadoId.Value &&
            c.Anio == consulta.FechaHora.Year &&
            c.Mes == consulta.FechaHora.Month);

        if (cupo != null && cupo.CuposOcupados > 0)
        {
            cupo.CuposOcupados -= 1;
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

    [HttpPost("{id}/confirmar")]
    public async Task<IActionResult> ConfirmarConsulta(int id)
    {
        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var consulta = await _context.Consultas.FindAsync(id);
            if (consulta == null) return NotFound();

            if (consulta.Estado != EstadoConsulta.Pendiente)
                return BadRequest(new { mensaje = "Solo se puede confirmar una consulta en estado Pendiente." });

            if (consulta.FechaHora.Date != DateTime.Now.Date)
                return BadRequest(new { mensaje = "Solo se pueden confirmar consultas del día en curso." });

            consulta.Estado = EstadoConsulta.Confirmado;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(consulta);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar la confirmación en este momento. Intente nuevamente." });
        }
    }

    [HttpPost("{id}/cancelar")]
    public async Task<IActionResult> CancelarConsulta(int id)
    {
        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var consulta = await _context.Consultas.FindAsync(id);
            if (consulta == null) return NotFound();

            if (consulta.Estado != EstadoConsulta.Pendiente)
                return BadRequest(new { mensaje = "Solo se puede cancelar una consulta en estado Pendiente." });

            if (consulta.FechaHora - DateTime.Now < TimeSpan.FromHours(24))
                return BadRequest(new { mensaje = "No se puede cancelar con menos de 24 horas de anticipación." });

            consulta.Estado = EstadoConsulta.Cancelado;
            await LiberarCupoSiCorrespondeAsync(consulta);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(consulta);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible procesar la cancelación en este momento. Intente nuevamente." });
        }
    }

    [HttpPost("{id}/inasistencia")]
    public async Task<IActionResult> MarcarInasistencia(int id)
    {
        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var consulta = await _context.Consultas.FindAsync(id);
            if (consulta == null) return NotFound();

            if (consulta.Estado != EstadoConsulta.Pendiente)
                return BadRequest(new { mensaje = "Solo se puede marcar inasistencia de una consulta en estado Pendiente." });

            if (consulta.FechaHora > DateTime.Now)
                return BadRequest(new { mensaje = "No se puede registrar una inasistencia sobre una consulta futura." });

            consulta.Estado = EstadoConsulta.Inasistencia;
            await LiberarCupoSiCorrespondeAsync(consulta);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(consulta);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible registrar la inasistencia en este momento. Intente nuevamente." });
        }
    }

    [HttpPost("{id}/atencion")]
    public async Task<IActionResult> RegistrarAtencion(int id)
    {
        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var consulta = await _context.Consultas.FindAsync(id);
            if (consulta == null) return NotFound();

            if (consulta.Estado != EstadoConsulta.Confirmado)
                return BadRequest(new { mensaje = "Solo se puede atender una consulta en estado Confirmado." });

            if (consulta.FechaHora.Date > DateTime.Now.Date)
                return BadRequest(new { mensaje = "No se pueden registrar atenciones de consultas futuras." });

            if (!consulta.FechaHora.IsInCurrentYear())
                return BadRequest(new { mensaje = "Solo se pueden registrar atenciones de consultas del año en curso." });

            consulta.Estado = EstadoConsulta.Atendido;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(consulta);
        }
        catch (Exception ex) when (EsErrorBloqueoSqlite(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "No fue posible registrar la atención en este momento. Intente nuevamente." });
        }
    }
}

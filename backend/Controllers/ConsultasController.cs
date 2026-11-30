using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class ConsultasController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICupoNutricionService _cupoNutricion;

    public ConsultasController(AppDbContext context, ICupoNutricionService cupoNutricion)
    {
        _context = context;
        _cupoNutricion = cupoNutricion;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var consultas = await _context.Consultas
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
            .ToListAsync();
        return Ok(consultas);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var consulta = await _context.Consultas
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (consulta == null) return NotFound();
        return Ok(consulta);
    }

    [HttpPost]
    public async Task<IActionResult> CrearConsulta([FromBody] Consulta consulta)
    {
        await using var transaccion = await _context.Database.BeginTransactionAsync();
        var afiliado = await _context.Afiliados.FindAsync(consulta.AfiliadoId);
        if (afiliado == null)
            return NotFound(new { mensaje = "Afiliado no encontrado." });

        if (!afiliado.isActive)
            return Conflict(new { mensaje = "El afiliado está dado de baja y no puede agendar consultas." });

        if (afiliado.Bloqueado)
            return BadRequest(new { mensaje = "El afiliado se encuentra bloqueado para agendar consultas." });

        var especialidad = await _context.Profesionales
            .Where(p => p.Id == consulta.ProfesionalId)
            .Select(p => p.Especialidad)
            .SingleOrDefaultAsync();
        if (especialidad == null)
            return NotFound(new { mensaje = "Profesional no encontrado." });

        // Vue envía la hora local de agenda. Una fecha con sufijo Z expresa un instante UTC.
        if (consulta.FechaHora.Kind == DateTimeKind.Utc)
            consulta.FechaHora = consulta.FechaHora.ToLocalTime();

        var consultaConflicto = await _context.Consultas.AnyAsync(c =>
            c.ProfesionalId == consulta.ProfesionalId &&
            c.FechaHora == consulta.FechaHora &&
            c.Estado != EstadoConsulta.Cancelado);
        if (consultaConflicto)
            return BadRequest(new { mensaje = "El profesional ya tiene una consulta en ese horario." });

        var rechazo = await _cupoNutricion.ValidarReservaAsync(consulta, especialidad);
        if (rechazo != null)
            return Conflict(new { mensaje = rechazo });

        consulta.FechaCreacion = DateTime.UtcNow;
        consulta.Estado = EstadoConsulta.Pendiente;
        _context.Consultas.Add(consulta);
        await _context.SaveChangesAsync();
        await transaccion.CommitAsync();
        return CreatedAtAction(nameof(GetById), new { id = consulta.Id }, consulta);
    }

    [HttpPost("{id}/cancelacion")]
    public Task<IActionResult> CancelarConsulta(int id) =>
        CambiarEstado(id, EstadoConsulta.Cancelado);

    [HttpPost("{id}/inasistencia")]
    public Task<IActionResult> MarcarInasistencia(int id) =>
        CambiarEstado(id, EstadoConsulta.Inasistencia);

    [HttpPost("{id}/atencion")]
    public Task<IActionResult> RegistrarAtencion(int id) =>
        CambiarEstado(id, EstadoConsulta.Atendido);

    [HttpPut("{id}/estado")]
    public Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoRequest request) =>
        CambiarEstado(id, request.Estado);

    private async Task<IActionResult> CambiarEstado(int id, EstadoConsulta destino)
    {
        var consulta = await _context.Consultas.FindAsync(id);
        if (consulta == null) return NotFound();

        var error = consulta.CambiarEstado(destino, DateTime.Now);
        if (error != null) return BadRequest(new { mensaje = error });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { mensaje = "La consulta cambió durante la operación. Volvé a cargar el detalle." });
        }

        return Ok(consulta);
    }
}

public class ActualizarEstadoRequest
{
    public EstadoConsulta Estado { get; set; }
}

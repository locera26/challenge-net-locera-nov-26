using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ConsultasPlan.Data;
using ConsultasPlan.Models;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class AfiliadosController : ControllerBase
{
    private readonly AppDbContext _context;

    public AfiliadosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var afiliados = await _context.Afiliados.Where(a => a.isActive).ToListAsync();
        return Ok(afiliados);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var afiliado = await _context.Afiliados.FindAsync(id);
        if (afiliado == null) return NotFound();
        return Ok(afiliado);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Afiliado afiliado)
    {
        afiliado.createdAt = DateTime.UtcNow;
        afiliado.isActive = true;
        _context.Afiliados.Add(afiliado);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = afiliado.Id }, afiliado);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] Afiliado afiliado)
    {
        var existing = await _context.Afiliados.FindAsync(id);
        if (existing == null) return NotFound();

        existing.NombreCompleto = afiliado.NombreCompleto;
        existing.DNI = afiliado.DNI;
        existing.Email = afiliado.Email;
        existing.Telefono = afiliado.Telefono;

        await _context.SaveChangesAsync();
        return Ok(existing);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        // La baja y el alta de consultas comprueban sus condiciones dentro de una transacción de escritura.
        await using var transaccion = await _context.Database.BeginTransactionAsync();
        var afiliado = await _context.Afiliados.FindAsync(id);
        if (afiliado == null) return NotFound();
        if (!afiliado.isActive) return NoContent();

        var abiertas = await _context.Consultas
            .Where(c => c.AfiliadoId == id &&
                (c.Estado == EstadoConsulta.Pendiente || c.Estado == EstadoConsulta.Confirmado))
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.Estado })
            .ToListAsync();
        if (abiertas.Count > 0)
        {
            var detalle = string.Join(", ", abiertas.Select(c => $"#{c.Id} ({c.Estado})"));
            return Conflict(new { mensaje = $"Para dar de baja al afiliado, resolvé estas consultas abiertas: {detalle}." });
        }

        afiliado.isActive = false;
        await _context.SaveChangesAsync();
        await transaccion.CommitAsync();
        return NoContent();
    }
}

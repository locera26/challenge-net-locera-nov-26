using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface ICupoNutricionService
{
    Task<string?> ValidarReservaAsync(Consulta consulta, string especialidad);
}

public class CupoNutricionService(AppDbContext context) : ICupoNutricionService
{
    private const string Nutricion = "Nutrición";
    private const int LimiteAnual = 6;

    public async Task<string?> ValidarReservaAsync(Consulta consulta, string especialidad)
    {
        if (consulta.Modalidad != ModalidadConsulta.Presencial || especialidad != Nutricion)
            return null;

        var fecha = consulta.FechaHora;
        var inicioAnio = new DateTime(fecha.Year, 1, 1);
        var finAnio = new DateOnly(fecha.Year, 12, 31).ToDateTime(TimeOnly.MaxValue);
        var inicioMes = new DateTime(fecha.Year, fecha.Month, 1);
        var ultimoDia = DateTime.DaysInMonth(fecha.Year, fecha.Month);
        var finMes = new DateOnly(fecha.Year, fecha.Month, ultimoDia).ToDateTime(TimeOnly.MaxValue);

        var ocupacion = await context.Consultas
            .Where(c => c.AfiliadoId == consulta.AfiliadoId &&
                c.FechaHora >= inicioAnio && c.FechaHora <= finAnio &&
                c.Modalidad == ModalidadConsulta.Presencial && c.Profesional!.Especialidad == Nutricion &&
                (c.Estado == EstadoConsulta.Pendiente || c.Estado == EstadoConsulta.Confirmado ||
                 c.Estado == EstadoConsulta.Atendido))
            .GroupBy(c => c.AfiliadoId)
            .Select(g => new {
                Anual = g.Count(),
                Mensual = g.Count(c => c.FechaHora >= inicioMes && c.FechaHora <= finMes)
            })
            .SingleOrDefaultAsync();

        if (ocupacion == null) return null;

        var limites = new List<string>();
        if (ocupacion.Mensual >= 1) limites.Add($"mensual (1 consulta en {fecha:MM/yyyy})");
        if (ocupacion.Anual >= LimiteAnual) limites.Add($"anual ({LimiteAnual} consultas en {fecha.Year})");

        return limites.Count == 0 ? null :
            $"Cupo de nutrición presencial agotado: {string.Join(" y ", limites)}.";
    }
}

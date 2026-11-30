namespace ConsultasPlan.Models;

public class Consulta
{
    public int Id { get; set; }
    public int? AfiliadoId { get; set; }
    public Afiliado? Afiliado { get; set; }
    public int ProfesionalId { get; set; }
    public Profesional? Profesional { get; set; }
    public DateTime FechaHora { get; set; }
    public EstadoConsulta Estado { get; set; }
    public ModalidadConsulta Modalidad { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string Motivo { get; set; } = string.Empty;

    public string? CambiarEstado(EstadoConsulta destino, DateTime ahora)
    {
        if (Estado == destino)
            return $"La consulta ya se encuentra en estado {Estado}.";

        if (Estado is not (EstadoConsulta.Pendiente or EstadoConsulta.Confirmado))
            return $"La consulta está cerrada en estado {Estado}.";

        switch (destino)
        {
            case EstadoConsulta.Confirmado:
                break;
            case EstadoConsulta.Cancelado:
                if (FechaHora - ahora < TimeSpan.FromHours(24))
                    return "No se puede cancelar con menos de 24 horas de anticipación.";
                break;
            case EstadoConsulta.Atendido:
                if (Estado != EstadoConsulta.Confirmado)
                    return "La consulta debe estar confirmada para registrar la atención.";
                if (FechaHora > ahora)
                    return "No se puede registrar la atención antes de la hora de la consulta.";
                break;
            case EstadoConsulta.Inasistencia:
                if (FechaHora > ahora)
                    return "No se puede registrar una inasistencia sobre una consulta futura.";
                break;
            default:
                return $"No se puede cambiar de {Estado} a {destino}.";
        }

        Estado = destino;
        return null;
    }
}

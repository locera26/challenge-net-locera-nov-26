import { ref, watchEffect } from 'vue'

const unDia = 24 * 60 * 60 * 1000

export function estaAbierta(consulta) {
  return consulta.estado === 'Pendiente' || consulta.estado === 'Confirmado'
}

export function motivoBloqueo(consulta, destino, ahora) {
  if (!estaAbierta(consulta)) return 'La consulta está cerrada.'
  if (destino === consulta.estado) return 'La consulta ya está en ese estado.'
  if (destino === 'Confirmado') return ''
  if (destino === 'Pendiente') return 'No se puede volver a Pendiente.'
  if (destino === 'Atendido' && consulta.estado !== 'Confirmado') {
    return 'Primero hay que confirmar la consulta.'
  }

  const horario = Date.parse(consulta.fechaHora)
  if (!Number.isFinite(horario)) return 'No se pudo verificar el horario de la consulta.'
  switch (destino) {
    case 'Cancelado':
      return horario - ahora >= unDia ? '' : 'La cancelación requiere al menos 24 horas de anticipación.'
    case 'Atendido':
    case 'Inasistencia':
      return ahora >= horario ? '' : 'Se habilita al llegar la hora de la consulta.'
    default:
      return 'Cambio de estado no disponible.'
  }
}

export function useHoraAgenda(obtenerConsultas) {
  const ahora = ref(Date.now())
  watchEffect(alLimpiar => {
    const horarios = obtenerConsultas().filter(estaAbierta).map(c => Date.parse(c.fechaHora))
    let temporizador

    function actualizar() {
      const instante = Date.now()
      ahora.value = instante
      let proximo = Infinity
      for (const horario of horarios) {
        // A las 24 horas exactas todavía se puede cancelar.
        const cierreCancelacion = horario - unDia + 1
        if (cierreCancelacion > instante) proximo = Math.min(proximo, cierreCancelacion)
        if (horario > instante) proximo = Math.min(proximo, horario)
      }
      if (Number.isFinite(proximo)) {
        temporizador = setTimeout(actualizar, Math.min(proximo - instante, 2 ** 31 - 1))
      }
    }

    actualizar()
    alLimpiar(() => clearTimeout(temporizador))
  })
  return ahora
}

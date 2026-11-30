<template>
  <div>
    <h2>Consultas</h2>
    <table v-if="consultas.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Afiliado</th>
          <th>Profesional</th>
          <th>Especialidad</th>
          <th>Fecha y hora</th>
          <th>Modalidad</th>
          <th>Estado</th>
          <th>Motivo</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="consulta in consultas" :key="consulta.id">
          <td>{{ consulta.id }}</td>
          <td>{{ consulta.afiliado?.nombreCompleto }}</td>
          <td>{{ consulta.profesional?.nombreCompleto }}</td>
          <td>{{ consulta.profesional?.especialidad }}</td>
          <td>{{ formatFecha(consulta.fechaHora) }}</td>
          <td>{{ consulta.modalidad }}</td>
          <td>
            <span :class="['badge', `badge-${consulta.estado?.toLowerCase()}`]">{{ consulta.estado }}</span>
          </td>
          <td>{{ consulta.motivo }}</td>
          <td>
            <div class="acciones-fila">
              <router-link class="enlace-secundario" :to="`/consultas/${consulta.id}`"
                           :aria-label="`Ver consulta ${consulta.id}`">Ver</router-link>
              <button class="btn-danger"
                      :disabled="cancelacionesEnCurso.has(consulta.id) || !!motivoCancelacion(consulta)"
                      :aria-describedby="motivoCancelacion(consulta) ? 'cancelacion-' + consulta.id : undefined"
                      @click="cancelar(consulta)">Cancelar</button>
            </div>
            <small v-if="motivoCancelacion(consulta)" :id="'cancelacion-' + consulta.id" class="motivo-accion">
              {{ motivoCancelacion(consulta) }}
            </small>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay consultas registradas.</p>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'
import { ref } from 'vue'
import { motivoBloqueo, useHoraAgenda } from '../services/accionesConsulta'

export default {
  name: 'ConsultasList',
  setup() {
    const consultas = ref([])
    const ahora = useHoraAgenda(() => consultas.value)
    return { consultas, ahora }
  },
  data() {
    return {
      cancelacionesEnCurso: new Set()
    }
  },
  async mounted() {
    try {
      const res = await consultasApi.getAll()
      this.consultas = res.data
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    motivoCancelacion(consulta) {
      return motivoBloqueo(consulta, 'Cancelado', this.ahora)
    },
    async cancelar(consulta) {
      if (this.cancelacionesEnCurso.has(consulta.id) || motivoBloqueo(consulta, 'Cancelado', Date.now())) return
      this.cancelacionesEnCurso.add(consulta.id)
      try {
        const { data } = await consultasApi.cancelar(consulta.id)
        consulta.estado = data.estado
      } catch (error) {
        alert(error.response?.data?.mensaje || 'No se pudo confirmar la cancelación. Revisá el estado de la consulta.')
      } finally {
        this.cancelacionesEnCurso.delete(consulta.id)
      }
    }
  }
}
</script>

<style scoped>
.acciones-fila {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: max-content;
}
.acciones-fila > * {
  line-height: 1.3;
}
.badge {
  padding: 3px 10px;
  border-radius: 12px;
  font-size: 12px;
  font-weight: 600;
}
.badge-pendiente    { background: #fff3cd; color: #856404; }
.badge-confirmado   { background: #d4edda; color: #155724; }
.badge-cancelado    { background: #f8d7da; color: #721c24; }
.badge-atendido     { background: #d1ecf1; color: #0c5460; }
.badge-inasistencia { background: #e2e3e5; color: #383d41; }
</style>

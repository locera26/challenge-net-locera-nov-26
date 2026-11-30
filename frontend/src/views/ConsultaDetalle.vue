<template>
  <div>
    <router-link to="/consultas" style="font-size:14px; color:#1a73e8">← Volver a consultas</router-link>
    <div v-if="consulta" class="card" style="margin-top: 20px; max-width: 560px">
      <h2>Consulta #{{ consulta.id }}</h2>
      <div class="detail-row"><span class="label">Afiliado</span><span>{{ consulta.afiliado?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">DNI</span><span>{{ consulta.afiliado?.dni }}</span></div>
      <div class="detail-row"><span class="label">Profesional</span><span>{{ consulta.profesional?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">Especialidad</span><span>{{ consulta.profesional?.especialidad }}</span></div>
      <div class="detail-row"><span class="label">Fecha y hora</span><span>{{ formatFecha(consulta.fechaHora) }}</span></div>
      <div class="detail-row"><span class="label">Modalidad</span><span>{{ consulta.modalidad }}</span></div>
      <div class="detail-row"><span class="label">Estado</span><span>{{ consulta.estado }}</span></div>
      <div class="detail-row"><span class="label">Motivo</span><span>{{ consulta.motivo }}</span></div>

      <div style="margin-top: 24px">
        <div class="form-group">
          <label for="nuevo-estado">Cambiar estado</label>
          <select id="nuevo-estado" v-model="nuevoEstado" :disabled="guardando || !hayDestinos"
                  :aria-describedby="ayudaEstado ? 'ayuda-estado' : undefined">
            <option v-for="e in estados" :key="e" :value="e" :disabled="!!motivos[e]">{{ e }}</option>
          </select>
          <small v-if="ayudaEstado" id="ayuda-estado" class="motivo-accion">{{ ayudaEstado }}</small>
        </div>
        <button @click="cambiarEstado" :disabled="guardando || !!motivos[nuevoEstado]"
                :aria-describedby="ayudaEstado ? 'ayuda-estado' : undefined" style="margin-bottom: 16px">Actualizar estado</button>
      </div>

      <div class="acciones">
        <div v-for="accion in acciones" :key="accion.destino">
          <button :class="{ 'btn-danger': accion.destino === 'Cancelado' }"
                  :disabled="guardando || !!motivos[accion.destino]"
                  :aria-describedby="!abierta ? 'ayuda-estado' : motivos[accion.destino] ? 'motivo-' + accion.destino : undefined"
                  @click="aplicarCambio(accion.destino, accion.ejecutar)">{{ accion.texto }}</button>
          <small v-if="abierta && motivos[accion.destino]" :id="'motivo-' + accion.destino" class="motivo-accion">
            {{ motivos[accion.destino] }}
          </small>
        </div>
      </div>
    </div>
    <p v-else>Cargando...</p>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'
import { ref } from 'vue'
import { estaAbierta, motivoBloqueo, useHoraAgenda } from '../services/accionesConsulta'

export default {
  name: 'ConsultaDetalle',
  setup() {
    const consulta = ref(null)
    const ahora = useHoraAgenda(() => consulta.value ? [consulta.value] : [])
    return { consulta, ahora }
  },
  data() {
    return {
      guardando: false,
      nuevoEstado: 'Pendiente',
      estados: ['Pendiente', 'Confirmado', 'Cancelado', 'Atendido', 'Inasistencia'],
      acciones: [
        { destino: 'Atendido', texto: 'Registrar atención', ejecutar: consultasApi.registrarAtencion },
        { destino: 'Cancelado', texto: 'Cancelar consulta', ejecutar: consultasApi.cancelar },
        { destino: 'Inasistencia', texto: 'Marcar inasistencia', ejecutar: consultasApi.marcarInasistencia }
      ]
    }
  },
  computed: {
    abierta() {
      return this.consulta && estaAbierta(this.consulta)
    },
    motivos() {
      if (!this.consulta) return {}
      return Object.fromEntries(this.estados.map(e => [e, motivoBloqueo(this.consulta, e, this.ahora)]))
    },
    hayDestinos() {
      return this.estados.some(e => !this.motivos[e])
    },
    ayudaEstado() {
      if (!this.abierta) return this.motivos[this.consulta.estado]
      if (!this.hayDestinos) return 'No hay cambios de estado disponibles en este horario.'
      if (this.nuevoEstado === this.consulta.estado) return 'Elegí otro estado para actualizar.'
      return this.motivos[this.nuevoEstado]
    }
  },
  watch: {
    motivos(disponibilidad) {
      if (this.consulta && disponibilidad[this.nuevoEstado]) this.nuevoEstado = this.consulta.estado
    }
  },
  async mounted() {
    try {
      const res = await consultasApi.getById(this.$route.params.id)
      this.consulta = res.data
      this.nuevoEstado = this.consulta.estado
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    cambiarEstado() {
      const destino = this.nuevoEstado
      return this.aplicarCambio(destino, id => consultasApi.actualizarEstado(id, { estado: destino }))
    },
    async aplicarCambio(destino, accion) {
      if (this.guardando || motivoBloqueo(this.consulta, destino, Date.now())) return
      this.guardando = true
      try {
        const { data } = await accion(this.consulta.id)
        this.consulta.estado = data.estado
      } catch (error) {
        alert(error.response?.data?.mensaje || 'Error al procesar la solicitud')
      } finally {
        this.nuevoEstado = this.consulta.estado
        this.guardando = false
      }
    }
  }
}
</script>

<style scoped>
.acciones {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}
.acciones > div {
  flex: 0 1 13rem;
}
.detail-row {
  display: flex;
  padding: 10px 0;
  border-bottom: 1px solid #f0f0f0;
  font-size: 14px;
}
.label {
  width: 130px;
  font-weight: 600;
  color: #666;
  flex-shrink: 0;
}
</style>

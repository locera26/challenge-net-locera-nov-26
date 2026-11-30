<template>
  <div>
    <router-link class="enlace-secundario" to="/consultas">Volver a consultas</router-link>
    <div v-if="consulta" class="card ficha-consulta">
      <h2>Consulta #{{ consulta.id }}</h2>
      <div class="detail-row"><span class="label">Afiliado</span><span>{{ consulta.afiliado?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">DNI</span><span>{{ consulta.afiliado?.dni }}</span></div>
      <div class="detail-row"><span class="label">Profesional</span><span>{{ consulta.profesional?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">Especialidad</span><span>{{ consulta.profesional?.especialidad }}</span></div>
      <div class="detail-row"><span class="label">Fecha y hora</span><span>{{ formatFecha(consulta.fechaHora) }}</span></div>
      <div class="detail-row"><span class="label">Modalidad</span><span>{{ consulta.modalidad }}</span></div>
      <div class="detail-row"><span class="label">Estado</span><span>{{ consulta.estado }}</span></div>
      <div class="detail-row"><span class="label">Motivo</span><span>{{ consulta.motivo }}</span></div>

      <div class="form-group cambio-estado">
        <label for="nuevo-estado">Cambiar estado</label>
        <div class="controles-estado">
          <select id="nuevo-estado" v-model="nuevoEstado" :disabled="guardando || !hayDestinos"
                  :aria-describedby="ayudaEstado ? 'ayuda-estado' : undefined">
            <option v-for="e in estados" :key="e" :value="e" :disabled="!!motivos[e]">{{ e }}</option>
          </select>
          <button @click="cambiarEstado" :disabled="guardando || !!motivos[nuevoEstado]"
                  :aria-describedby="ayudaEstado ? 'ayuda-estado' : undefined">Actualizar estado</button>
        </div>
        <small v-if="ayudaEstado" id="ayuda-estado" class="motivo-accion">{{ ayudaEstado }}</small>
      </div>

      <div class="acciones">
        <div v-for="accion in acciones" :key="accion.destino" class="fila-accion">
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
        { destino: 'Inasistencia', texto: 'Marcar inasistencia', ejecutar: consultasApi.marcarInasistencia },
        { destino: 'Cancelado', texto: 'Cancelar consulta', ejecutar: consultasApi.cancelar }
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
.ficha-consulta {
  max-width: 560px;
  margin-top: 20px;
  container-type: inline-size;
}
.cambio-estado {
  margin: 24px 0 16px;
}
.controles-estado {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 10px;
}
.acciones {
  display: grid;
  gap: 12px;
  border-top: 1px solid #eee;
  padding-top: 16px;
}
.fila-accion {
  display: grid;
  grid-template-columns: 10rem minmax(0, 1fr);
  align-items: center;
  gap: 12px;
}
.fila-accion .motivo-accion {
  margin: 0;
}
@container (max-width: 25rem) {
  .controles-estado, .fila-accion {
    grid-template-columns: minmax(0, 1fr);
    gap: 4px;
  }
  .detail-row .label {
    width: 40%;
  }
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

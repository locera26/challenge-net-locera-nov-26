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
          <label>Cambiar estado</label>
          <select v-model="nuevoEstado" :disabled="guardando">
            <option v-for="e in estados" :key="e" :value="e">{{ e }}</option>
          </select>
        </div>
        <button @click="cambiarEstado" :disabled="guardando" style="margin-bottom: 16px">Actualizar estado</button>
      </div>

      <div style="display: flex; gap: 10px">
        <button @click="registrarAtencion" :disabled="guardando">Registrar atención</button>
        <button class="btn-danger" @click="cancelar" :disabled="guardando">Cancelar consulta</button>
        <button @click="marcarInasistencia" :disabled="guardando">Marcar inasistencia</button>
      </div>
    </div>
    <p v-else>Cargando...</p>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'

export default {
  name: 'ConsultaDetalle',
  data() {
    return {
      consulta: null,
      guardando: false,
      nuevoEstado: 'Pendiente',
      estados: ['Pendiente', 'Confirmado', 'Cancelado', 'Atendido', 'Inasistencia']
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
      return this.aplicarCambio(id => consultasApi.actualizarEstado(id, { estado: this.nuevoEstado }))
    },
    registrarAtencion() {
      return this.aplicarCambio(consultasApi.registrarAtencion)
    },
    cancelar() {
      return this.aplicarCambio(consultasApi.cancelar)
    },
    marcarInasistencia() {
      return this.aplicarCambio(consultasApi.marcarInasistencia)
    },
    async aplicarCambio(accion) {
      if (this.guardando) return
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

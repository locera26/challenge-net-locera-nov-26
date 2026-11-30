<template>
  <div class="card" style="max-width: 560px">
    <h2>Nueva consulta</h2>
    <form novalidate @submit.prevent="guardar" @change="alEditar">
      <div class="form-group">
        <label for="afiliado">Afiliado</label>
        <select id="afiliado" v-model="form.afiliadoId" required
                :aria-invalid="!!errores.afiliadoId" :aria-describedby="errores.afiliadoId && 'error-afiliado'">
          <option value="">Seleccioná un afiliado</option>
          <option v-for="a in afiliados" :key="a.id" :value="a.id" :disabled="a.bloqueado">
            {{ a.nombreCompleto }} — DNI {{ a.dni }}{{ a.bloqueado ? ' — Bloqueado para agendar' : '' }}
          </option>
        </select>
        <small v-if="errores.afiliadoId" id="error-afiliado" class="error">{{ errores.afiliadoId }}</small>
      </div>
      <div class="form-group">
        <label for="profesional">Profesional</label>
        <select id="profesional" v-model="form.profesionalId" required
                :aria-invalid="!!errores.profesionalId" :aria-describedby="errores.profesionalId && 'error-profesional'">
          <option value="">Seleccioná un profesional</option>
          <option v-for="p in profesionales" :key="p.id" :value="p.id">
            {{ p.nombreCompleto }} — {{ p.especialidad }}
          </option>
        </select>
        <small v-if="errores.profesionalId" id="error-profesional" class="error">{{ errores.profesionalId }}</small>
      </div>
      <div class="form-group">
        <label for="modalidad">Modalidad</label>
        <select id="modalidad" v-model="form.modalidad" required
                :aria-invalid="!!errores.modalidad" :aria-describedby="errores.modalidad && 'error-modalidad'">
          <option value="Presencial">Presencial</option>
          <option value="Virtual">Virtual</option>
        </select>
        <small v-if="errores.modalidad" id="error-modalidad" class="error">{{ errores.modalidad }}</small>
      </div>
      <div class="form-group">
        <label for="fecha-hora">Fecha y hora</label>
        <input id="fecha-hora" type="datetime-local" v-model="form.fechaHora" required
               :aria-invalid="!!errores.fechaHora" :aria-describedby="errores.fechaHora && 'error-fecha'" />
        <small v-if="errores.fechaHora" id="error-fecha" class="error">{{ errores.fechaHora }}</small>
      </div>
      <div class="form-group">
        <label for="motivo">Motivo (opcional)</label>
        <input id="motivo" type="text" v-model="form.motivo" placeholder="Motivo de la consulta" />
      </div>
      <p v-if="mensajeError" class="error" role="alert">{{ mensajeError }}</p>
      <div class="acciones-formulario">
        <button type="submit" :disabled="enviando">{{ enviando ? 'Guardando…' : 'Confirmar consulta' }}</button>
        <router-link class="enlace-secundario" to="/consultas">Volver a consultas</router-link>
      </div>
    </form>
  </div>
</template>

<script>
import { consultasApi, afiliadosApi, profesionalesApi } from '../services/api'

export default {
  name: 'ConsultaNueva',
  data() {
    return {
      form: {
        afiliadoId: '',
        profesionalId: '',
        modalidad: 'Presencial',
        fechaHora: '',
        motivo: ''
      },
      afiliados: [],
      profesionales: [],
      errores: {},
      mensajeError: '',
      enviando: false
    }
  },
  async mounted() {
    try {
      const [aRes, pRes] = await Promise.all([afiliadosApi.getAll(), profesionalesApi.getAll()])
      this.afiliados = aRes.data
      this.profesionales = pRes.data
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    validarCampos() {
      const errores = {}
      const { afiliadoId, profesionalId, modalidad, fechaHora } = this.form
      const afiliado = this.afiliados.find(a => a.id === afiliadoId)
      if (!afiliado) errores.afiliadoId = 'Seleccioná un afiliado.'
      else if (afiliado.bloqueado) errores.afiliadoId = 'El afiliado se encuentra bloqueado para agendar consultas.'
      if (!this.profesionales.some(p => p.id === profesionalId)) errores.profesionalId = 'Seleccioná un profesional.'
      if (!['Presencial', 'Virtual'].includes(modalidad)) errores.modalidad = 'Seleccioná una modalidad válida.'
      const horario = Date.parse(fechaHora)
      if (!Number.isFinite(horario)) errores.fechaHora = 'Ingresá una fecha y hora válidas.'
      else if (horario <= Date.now()) errores.fechaHora = 'Elegí una fecha y hora futuras.'
      return errores
    },
    alEditar() {
      this.mensajeError = ''
      if (Object.keys(this.errores).length) this.errores = this.validarCampos()
    },
    async guardar() {
      if (this.enviando) return
      this.mensajeError = ''
      this.errores = this.validarCampos()
      if (Object.keys(this.errores).length) return

      this.enviando = true
      try {
        await consultasApi.create({
          afiliadoId: Number(this.form.afiliadoId),
          profesionalId: Number(this.form.profesionalId),
          modalidad: this.form.modalidad,
          fechaHora: this.form.fechaHora,
          motivo: this.form.motivo
        })
        await this.$router.push('/consultas')
      } catch (error) {
        const respuesta = error.response
        if (!respuesta) {
          this.mensajeError = 'No se pudo confirmar el alta. Verificá la conexión y revisá el listado antes de reintentar.'
        } else if (respuesta.status >= 500) {
          this.mensajeError = 'El servidor tuvo un problema. Revisá el listado antes de reintentar.'
        } else {
          this.mensajeError = respuesta.data?.mensaje || 'La API rechazó la consulta. Revisá los datos ingresados.'
        }
      } finally {
        this.enviando = false
      }
    }
  }
}
</script>

<style scoped>
.acciones-formulario {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}
.error {
  display: block;
  margin: 4px 0 8px;
  color: #a32121;
}
</style>

<template>
  <div class="card" style="max-width: 560px">
    <h2>Nueva consulta</h2>

    <p v-if="cargandoSelectores">Cargando afiliados y profesionales...</p>
    <p v-if="errorCarga" class="msg msg-error" style="white-space: pre-line">{{ errorCarga }}</p>
    <template v-if="!cargandoSelectores && !errorCarga">
      <p v-if="afiliados.length === 0" class="msg msg-warning">No hay afiliados activos disponibles.</p>
      <p v-if="profesionales.length === 0" class="msg msg-warning">No hay profesionales disponibles.</p>
    </template>

    <div v-if="errorRegistro" class="msg msg-error" style="white-space: pre-line">{{ errorRegistro }}</div>

    <form @submit.prevent="guardar">
      <div class="form-group">
        <label>Afiliado</label>
        <select v-model="form.afiliadoId" :disabled="cargandoSelectores || !!errorCarga">
          <option value="">Seleccioná un afiliado</option>
          <option v-for="a in afiliados" :key="a.id" :value="a.id">
            {{ a.nombreCompleto }} — DNI {{ a.dni }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Profesional</label>
        <select v-model="form.profesionalId" :disabled="cargandoSelectores || !!errorCarga">
          <option value="">Seleccioná un profesional</option>
          <option v-for="p in profesionales" :key="p.id" :value="p.id">
            {{ p.nombreCompleto }} — {{ p.especialidad }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Modalidad</label>
        <select v-model="form.modalidad">
          <option value="Presencial">Presencial</option>
          <option value="Virtual">Virtual</option>
        </select>
      </div>
      <div class="form-group">
        <label>Fecha y hora</label>
        <input type="datetime-local" v-model="form.fechaHora" />
      </div>
      <div class="form-group">
        <label>Motivo</label>
        <input type="text" v-model="form.motivo" placeholder="Motivo de la consulta" />
      </div>
      <button type="submit" :disabled="envioDeshabilitado">
        {{ guardando ? 'Agendando...' : 'Agendar consulta' }}
      </button>
    </form>
  </div>
</template>

<script>
import { consultasApi, afiliadosApi, profesionalesApi } from '../services/api'
import { obtenerMensajeError } from '../utils/errores'

export const agendamientoExitoso = { pendiente: false }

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
      cargandoSelectores: true,
      errorCarga: null,
      errorRegistro: null,
      guardando: false
    }
  },
  computed: {
    seleccionValida() {
      const afiliadoId = Number(this.form.afiliadoId)
      const profesionalId = Number(this.form.profesionalId)
      return !!this.form.afiliadoId &&
        !!this.form.profesionalId &&
        Number.isFinite(afiliadoId) &&
        afiliadoId > 0 &&
        Number.isFinite(profesionalId) &&
        profesionalId > 0
    },
    envioDeshabilitado() {
      return this.guardando ||
        this.cargandoSelectores ||
        this.errorCarga !== null ||
        this.afiliados.length === 0 ||
        this.profesionales.length === 0 ||
        !this.seleccionValida
    }
  },
  async mounted() {
    try {
      await this.cargarSelectores()
    } catch (e) {
      // El error ya fue registrado en errorCarga por cargarSelectores.
    }
  },
  methods: {
    async cargarSelectores() {
      this.cargandoSelectores = true
      this.errorCarga = null
      try {
        const [aRes, pRes] = await Promise.all([afiliadosApi.getAll(), profesionalesApi.getAll()])
        // Filtrar solo afiliados activos para el selector
        this.afiliados = aRes.data.filter(a => a.isActive)
        this.profesionales = pRes.data
      } catch (error) {
        this.errorCarga = obtenerMensajeError(error, 'No fue posible cargar los afiliados y profesionales.')
        throw error
      } finally {
        this.cargandoSelectores = false
      }
    },
    mensajeErrorRegistro(error) {
      const status = error?.response?.status
      let mensajePorDefecto = 'No fue posible agendar la consulta.'

      if (status === 400) {
        mensajePorDefecto = 'Error de validación en la solicitud.'
      } else if (status === 409) {
        mensajePorDefecto = 'No se puede agendar una consulta para un afiliado inactivo o con restricciones.'
      } else if (status === 503) {
        mensajePorDefecto = 'No fue posible procesar el agendamiento en este momento. Intente nuevamente.'
      } else if (error?.request && !error?.response) {
        mensajePorDefecto = 'No fue posible comunicarse con el servidor. Intente nuevamente.'
      }

      return obtenerMensajeError(error, mensajePorDefecto)
    },
    async guardar() {
      if (this.envioDeshabilitado) {
        return
      }

      const afiliadoId = Number(this.form.afiliadoId)
      const profesionalId = Number(this.form.profesionalId)

      this.errorRegistro = null
      this.guardando = true

      try {
        await consultasApi.create({
          afiliadoId,
          profesionalId,
          modalidad: this.form.modalidad,
          fechaHora: this.form.fechaHora,
          motivo: this.form.motivo
        })
        agendamientoExitoso.pendiente = true
        this.$router.push('/consultas')
      } catch (error) {
        this.errorRegistro = this.mensajeErrorRegistro(error)
      } finally {
        this.guardando = false
      }
    }
  }
}
</script>

<style scoped>
.msg {
  padding: 10px 14px;
  border-radius: 4px;
  margin-bottom: 12px;
  font-size: 14px;
}
.msg-error   { background: #f8d7da; color: #721c24; }
.msg-warning { background: #fff3cd; color: #856404; }
</style>

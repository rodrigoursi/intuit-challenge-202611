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
        <button @click="confirmar" style="margin-bottom: 16px">Confirmar consulta</button>
      </div>

      <div style="display: flex; gap: 10px">
        <button @click="registrarAtencion">Registrar atención</button>
        <button class="btn-danger" @click="cancelar">Cancelar consulta</button>
        <button @click="marcarInasistencia">Marcar inasistencia</button>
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
      consulta: null
    }
  },
  async mounted() {
    try {
      const res = await consultasApi.getById(this.$route.params.id)
      this.consulta = res.data
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR', { hour12: false })
    },
    mensajeError(error) {
      return error?.response?.data?.mensaje || 'Error al procesar la solicitud'
    },
    async confirmar() {
      try {
        const res = await consultasApi.confirmarConsulta(this.consulta.id)
        this.consulta = res.data
      } catch (error) {
        alert(this.mensajeError(error))
      }
    },
    async registrarAtencion() {
      try {
        const res = await consultasApi.registrarAtencion(this.consulta.id)
        this.consulta = res.data
      } catch (error) {
        alert(this.mensajeError(error))
      }
    },
    async cancelar() {
      try {
        const res = await consultasApi.cancelar(this.consulta.id)
        this.consulta = res.data
      } catch (error) {
        alert(this.mensajeError(error))
      }
    },
    async marcarInasistencia() {
      try {
        const res = await consultasApi.marcarInasistencia(this.consulta.id)
        this.consulta = res.data
      } catch (error) {
        alert(this.mensajeError(error))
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

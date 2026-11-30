
<template>
  <div>
    <h2>Consultas</h2>

    <p v-if="cargando && consultas.length === 0">Cargando consultas...</p>
    <p v-else-if="errorCarga && consultas.length === 0" class="msg msg-error" style="white-space: pre-line">{{ errorCarga }}</p>
    <p v-else-if="!cargando && !errorCarga && consultas.length === 0">No hay consultas registradas.</p>

    <div v-if="mensajeExito" class="msg msg-success" style="white-space: pre-line">{{ mensajeExito }}</div>
    <div v-if="errorOperacion" class="msg msg-error" style="white-space: pre-line">{{ errorOperacion }}</div>
    <div v-if="datosDesactualizados" class="msg msg-warning" style="white-space: pre-line">La consulta se canceló correctamente, pero no fue posible actualizar el listado. Recargá la página para obtener la información actualizada.</div>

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
            <router-link :to="`/consultas/${consulta.id}`">Ver</router-link>
            <button
              class="btn-danger"
              style="margin-left: 8px"
              :disabled="cancelandoId !== null || cargando || datosDesactualizados"
              @click="cancelar(consulta.id)"
            >
              {{ cancelandoId === consulta.id ? 'Cancelando...' : 'Cancelar' }}
            </button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'
import { obtenerMensajeError } from '../utils/errores'
import { agendamientoExitoso } from './ConsultaNueva.vue'

export default {
  name: 'ConsultasList',
  data() {
    return {
      consultas: [],
      cargando: true,
      errorCarga: null,
      errorOperacion: null,
      mensajeExito: null,
      cancelandoId: null,
      datosDesactualizados: false
    }
  },
  async mounted() {
    this.consumirMensajeAgendamiento()
    try {
      await this.cargarConsultas()
    } catch (e) {
      // El error ya fue registrado en errorCarga por cargarConsultas.
    }
  },
  methods: {
    consumirMensajeAgendamiento() {
      if (agendamientoExitoso.pendiente) {
        agendamientoExitoso.pendiente = false
        this.mensajeExito = 'La consulta se agendó correctamente.'
      }
    },
    async cargarConsultas() {
      this.cargando = true
      this.errorCarga = null
      try {
        const res = await consultasApi.getAll()
        this.consultas = res.data
        this.datosDesactualizados = false
        return res.data
      } catch (error) {
        this.errorCarga = obtenerMensajeError(error, 'No fue posible cargar las consultas.')
        throw error
      } finally {
        this.cargando = false
      }
    },
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR', { hour12: false })
    },
    async cancelar(id) {
      if (this.cancelandoId !== null || this.cargando || this.datosDesactualizados) {
        return
      }

      if (!window.confirm('¿Seguro que desea cancelar esta consulta?')) return

      this.errorOperacion = null
      this.mensajeExito = null
      this.cancelandoId = id

      try {
        await consultasApi.cancelar(id)

        try {
          await this.cargarConsultas()
          this.mensajeExito = 'La consulta se canceló correctamente.'
        } catch (getError) {
          this.datosDesactualizados = true
        }
      } catch (postError) {
        this.errorOperacion = obtenerMensajeError(postError, 'No fue posible cancelar la consulta.')
      } finally {
        this.cancelandoId = null
      }
    }
  }
}
</script>

<style scoped>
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

.msg {
  padding: 10px 14px;
  border-radius: 4px;
  margin-bottom: 12px;
  font-size: 14px;
}
.msg-error   { background: #f8d7da; color: #721c24; }
.msg-success { background: #d4edda; color: #155724; }
.msg-warning { background: #fff3cd; color: #856404; }
</style>

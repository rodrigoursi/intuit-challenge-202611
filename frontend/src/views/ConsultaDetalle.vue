<template>
  <div>
    <router-link to="/consultas" style="font-size:14px; color:#1a73e8">← Volver a consultas</router-link>

    <p v-if="cargando && !consulta" style="margin-top: 20px">Cargando consulta...</p>
    <p v-else-if="errorCarga && !consulta" class="msg msg-error" style="margin-top: 20px; white-space: pre-line">{{ errorCarga }}</p>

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

      <div v-if="mensajeExito" class="msg msg-success" style="margin-top: 20px; white-space: pre-line">{{ mensajeExito }}</div>
      <div v-if="advertenciaOperacion" class="msg msg-warning" style="margin-top: 20px; white-space: pre-line">{{ advertenciaOperacion }}</div>
      <div v-if="errorOperacion" class="msg msg-error" style="margin-top: 20px; white-space: pre-line">{{ errorOperacion }}</div>

      <div style="margin-top: 24px">
        <button :disabled="accionesDeshabilitadas" @click="confirmar" style="margin-bottom: 16px">
          {{ accionEnCurso === 'confirmar' ? 'Confirmando...' : 'Confirmar consulta' }}
        </button>
      </div>

      <div style="display: flex; gap: 10px">
        <button :disabled="accionesDeshabilitadas" @click="registrarAtencion">
          {{ accionEnCurso === 'atencion' ? 'Registrando atención...' : 'Registrar atención' }}
        </button>
        <button class="btn-danger" :disabled="accionesDeshabilitadas" @click="cancelar">
          {{ accionEnCurso === 'cancelar' ? 'Cancelando...' : 'Cancelar consulta' }}
        </button>
        <button :disabled="accionesDeshabilitadas" @click="marcarInasistencia">
          {{ accionEnCurso === 'inasistencia' ? 'Registrando inasistencia...' : 'Marcar inasistencia' }}
        </button>
      </div>
    </div>
  </div>
</template>

<script>
import { consultasApi } from '../services/api'
import { obtenerMensajeError } from '../utils/errores'

export default {
  name: 'ConsultaDetalle',
  data() {
    return {
      consulta: null,
      cargando: true,
      errorCarga: null,
      errorOperacion: null,
      mensajeExito: null,
      accionEnCurso: null,
      datosDesactualizados: false,
      advertenciaOperacion: null
    }
  },
  computed: {
    accionesDeshabilitadas() {
      return this.accionEnCurso !== null || this.cargando || this.datosDesactualizados
    }
  },
  async mounted() {
    try {
      await this.cargarConsulta()
    } catch (e) {
      // El error ya fue registrado en errorCarga por cargarConsulta.
    }
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR', { hour12: false })
    },
    async cargarConsulta() {
      this.cargando = true
      this.errorCarga = null
      try {
        const res = await consultasApi.getById(this.$route.params.id)
        this.consulta = res.data
        return res.data
      } catch (error) {
        if (!this.consulta) {
          this.errorCarga = error?.response?.status === 404
            ? obtenerMensajeError(error, 'La consulta solicitada no existe.')
            : obtenerMensajeError(error, 'No fue posible cargar la consulta.')
        }
        throw error
      } finally {
        this.cargando = false
      }
    },
    ejecutarOperacion(accion, id) {
      switch (accion) {
        case 'confirmar':
          return consultasApi.confirmarConsulta(id)
        case 'cancelar':
          return consultasApi.cancelar(id)
        case 'atencion':
          return consultasApi.registrarAtencion(id)
        case 'inasistencia':
          return consultasApi.marcarInasistencia(id)
      }
    },
    async ejecutarAccion(accion, mensajeExito, mensajeErrorAlternativo) {
      if (this.accionEnCurso !== null || this.cargando || this.datosDesactualizados) {
        return
      }

      if (accion === 'cancelar' && !window.confirm('¿Seguro que desea cancelar esta consulta?')) return

      this.errorOperacion = null
      this.mensajeExito = null
      this.advertenciaOperacion = null
      this.accionEnCurso = accion

      try {
        let postExitoso = false

        try {
          await this.ejecutarOperacion(accion, this.consulta.id)
          postExitoso = true
        } catch (postError) {
          this.errorOperacion = obtenerMensajeError(postError, mensajeErrorAlternativo)
        }

        if (postExitoso) {
          try {
            await this.cargarConsulta()
            this.mensajeExito = mensajeExito
          } catch (getError) {
            this.datosDesactualizados = true
            this.advertenciaOperacion = `${mensajeExito} Sin embargo, no fue posible actualizar la información. Recargá la página para ver los datos actualizados.`
          }
        }
      } finally {
        this.accionEnCurso = null
      }
    },
    confirmar() {
      return this.ejecutarAccion(
        'confirmar',
        'La consulta se confirmó correctamente.',
        'No fue posible confirmar la consulta.'
      )
    },
    cancelar() {
      return this.ejecutarAccion(
        'cancelar',
        'La consulta se canceló correctamente.',
        'No fue posible cancelar la consulta.'
      )
    },
    registrarAtencion() {
      return this.ejecutarAccion(
        'atencion',
        'La atención se registró correctamente.',
        'No fue posible registrar la atención.'
      )
    },
    marcarInasistencia() {
      return this.ejecutarAccion(
        'inasistencia',
        'La inasistencia se registró correctamente.',
        'No fue posible registrar la inasistencia.'
      )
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

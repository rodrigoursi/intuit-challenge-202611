<template>
  <div>
    <h2>Afiliados</h2>
    <p>Los cupos corresponden a consultas de nutrición presencial del año y mes actuales.</p>

    <p v-if="cargando && afiliados.length === 0">Cargando afiliados...</p>
    <p v-else-if="errorCarga && afiliados.length === 0" class="msg msg-error" style="white-space: pre-line">{{ errorCarga }}</p>
    <p v-else-if="!cargando && !errorCarga && afiliados.length === 0">No hay afiliados registrados.</p>

    <div v-if="mensajeExito" class="msg msg-success" style="white-space: pre-line">{{ mensajeExito }}</div>
    <div v-if="errorOperacion" class="msg msg-error" style="white-space: pre-line">{{ errorOperacion }}</div>

    <table v-if="afiliados.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Nombre</th>
          <th>DNI</th>
          <th>Email</th>
          <th>Teléfono</th>
          <th>Plan</th>
          <th>Cupo anual</th>
          <th>Cupo mensual</th>
          <th>Bloqueado</th>
          <th>Estado</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="a in afiliados" :key="a.id">
          <td>{{ a.id }}</td>
          <td>{{ a.nombreCompleto }}</td>
          <td>{{ a.dni }}</td>
          <td>{{ a.email }}</td>
          <td>{{ a.telefono }}</td>
          <td>{{ a.plan }}</td>
          <td>{{ a.cupoAnualOcupado }}/{{ a.limiteAnual }}</td>
          <td>{{ a.cupoMensualOcupado }}/{{ a.limiteMensual }}</td>
          <td>
            <span v-if="a.bloqueado" style="color: #d32f2f; font-weight: 600">Sí</span>
            <span v-else style="color: #388e3c">No</span>
          </td>
          <td>
            <span v-if="a.isActive" style="color: #388e3c">Activo</span>
            <span v-else style="color: #d32f2f">Inactivo</span>
          </td>
          <td>
            <button
              v-if="a.isActive"
              class="btn-danger"
              :disabled="bajandoId !== null || cargando"
              @click="darDeBaja(a.id)"
            >
              {{ bajandoId === a.id ? 'Procesando baja...' : 'Dar de baja' }}
            </button>
            <span v-if="!a.isActive" style="color: #666; font-size: 12px">Inactivo</span>
          </td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<script>
import { afiliadosApi } from '../services/api'
import { obtenerMensajeError } from '../utils/errores'

export default {
  name: 'AfiliadosList',
  data() {
    return {
      afiliados: [],
      cargando: true,
      errorCarga: null,
      errorOperacion: null,
      mensajeExito: null,
      bajandoId: null
    }
  },
  async mounted() {
    try {
      await this.cargarAfiliados()
    } catch (e) {
      // El error ya fue registrado en errorCarga por cargarAfiliados.
    }
  },
  methods: {
    async cargarAfiliados() {
      this.cargando = true
      this.errorCarga = null
      try {
        const res = await afiliadosApi.getAll()
        this.afiliados = res.data
        return res.data
      } catch (error) {
        this.errorCarga = obtenerMensajeError(error, 'No fue posible cargar los afiliados.')
        throw error
      } finally {
        this.cargando = false
      }
    },
    mensajeErrorBaja(error) {
      const status = error?.response?.status
      let mensajePorDefecto = 'No fue posible dar de baja al afiliado.'

      if (status === 400) {
        mensajePorDefecto = 'Error de validación en la solicitud.'
      } else if (status === 404) {
        mensajePorDefecto = 'Afiliado no encontrado.'
      } else if (status === 409) {
        mensajePorDefecto = 'No se puede dar de baja un afiliado con consultas pendientes o confirmadas.'
      } else if (status === 503) {
        mensajePorDefecto = 'No fue posible procesar la baja del afiliado en este momento. Intente nuevamente.'
      } else if (error?.request && !error?.response) {
        mensajePorDefecto = 'No fue posible comunicarse con el servidor. Intente nuevamente.'
      }

      return obtenerMensajeError(error, mensajePorDefecto)
    },
    async darDeBaja(id) {
      if (this.bajandoId !== null || this.cargando) {
        return
      }

      if (!confirm('¿Seguro que desea dar de baja este afiliado?')) return

      this.errorOperacion = null
      this.mensajeExito = null
      this.bajandoId = id

      try {
        const res = await afiliadosApi.delete(id)
        // 204 No Content: baja exitosa, actualizar estado a inactivo manteniendo en la lista
        if (res.status === 204) {
          const afiliado = this.afiliados.find(a => a.id === id)
          if (afiliado) {
            afiliado.isActive = false
          }
          this.mensajeExito = 'El afiliado se dio de baja correctamente.'
        }
      } catch (error) {
        this.errorOperacion = this.mensajeErrorBaja(error)
      } finally {
        this.bajandoId = null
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
.msg-success { background: #d4edda; color: #155724; }
</style>

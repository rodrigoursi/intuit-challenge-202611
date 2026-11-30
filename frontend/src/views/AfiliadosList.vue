<template>
  <div>
    <h2>Afiliados</h2>
    <p>Los cupos corresponden a consultas de nutrición presencial del año y mes actuales.</p>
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
            <button v-if="a.isActive" class="btn-danger" @click="darDeBaja(a.id)">Dar de baja</button>
            <span v-if="!a.isActive" style="color: #666; font-size: 12px">Inactivo</span>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay afiliados registrados.</p>
  </div>
</template>

<script>
import { afiliadosApi } from '../services/api'

export default {
  name: 'AfiliadosList',
  data() {
    return {
      afiliados: []
    }
  },
  async mounted() {
    try {
      const res = await afiliadosApi.getAll()
      this.afiliados = res.data
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    async darDeBaja(id) {
      if (!confirm('¿Seguro que desea dar de baja este afiliado?')) return
      try {
        const res = await afiliadosApi.delete(id)
        // 204 No Content: baja exitosa, actualizar estado a inactivo manteniendo en la lista
        if (res.status === 204) {
          const afiliado = this.afiliados.find(a => a.id === id)
          if (afiliado) {
            afiliado.isActive = false
          }
          return
        }
      } catch (error) {
        if (error.response) {
          // Error con respuesta del servidor
          const status = error.response.status
          // Priorizar mensajes devueltos por el backend
          if (status === 404) {
            alert('Afiliado no encontrado.')
          } else if (status === 409) {
            alert(error.response.data?.mensaje || 'No se puede dar de baja un afiliado con consultas pendientes o confirmadas.')
          } else if (status === 503) {
            alert(error.response.data?.mensaje || 'No fue posible procesar la baja del afiliado en este momento. Intente nuevamente.')
          } else {
            alert('Error ' + status + ': ' + (error.response.data?.mensaje || error.message))
          }
        } else {
          alert('Error al procesar la solicitud')
        }
      }
    }
  }
}
</script>

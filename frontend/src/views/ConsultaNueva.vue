<template>
  <div class="card" style="max-width: 560px">
    <h2>Nueva consulta</h2>
    <form @submit.prevent="guardar">
      <div class="form-group">
        <label>Afiliado</label>
        <select v-model="form.afiliadoId">
          <option value="">Seleccioná un afiliado</option>
          <option v-for="a in afiliados" :key="a.id" :value="a.id">
            {{ a.nombreCompleto }} — DNI {{ a.dni }}
          </option>
        </select>
      </div>
      <div class="form-group">
        <label>Profesional</label>
        <select v-model="form.profesionalId">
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
          <button type="submit">Agendar consulta</button>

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
      profesionales: []
    }
  },
  async mounted() {
    try {
      const [aRes, pRes] = await Promise.all([afiliadosApi.getAll(), profesionalesApi.getAll()])
      // Filtrar solo afiliados activos para el selector
      this.afiliados = aRes.data.filter(a => a.isActive)
      this.profesionales = pRes.data
    } catch {
      alert('Error al procesar la solicitud')
    }
  },
  methods: {
    async guardar() {
      try {
        await consultasApi.create({
          afiliadoId: Number(this.form.afiliadoId),
          profesionalId: Number(this.form.profesionalId),
          modalidad: this.form.modalidad,
          fechaHora: this.form.fechaHora,
          motivo: this.form.motivo
        })
        this.$router.push('/consultas')
      } catch (error) {
        if (error.response) {
          const status = error.response.status
          if (status === 409) {
            alert(error.response.data?.mensaje || 'No se puede agendar una consulta para un afiliado inactivo o con restricciones.')
          } else if (status === 400) {
        const errors = error.response.data?.errors

        if (errors && Object.keys(errors).length > 0) {
            alert(Object.values(errors).flat().join('\n'))
        } else {
            alert(error.response.data?.mensaje || 'Error de validación en la solicitud.')
        }
          } else if (status === 503) {
            alert(error.response.data?.mensaje || 'No fue posible procesar el agendamiento en este momento. Intente nuevamente.')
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

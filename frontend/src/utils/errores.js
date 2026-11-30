export function obtenerMensajeError(error, mensajePorDefecto = 'Error al procesar la solicitud.') {
  const defaultExplicito = arguments.length >= 2

  try {
    const response = error?.response
    const data = response?.data

    // 1. Errores de validación de ASP.NET Core
    const mensajesValidacion = extraerMensajesValidacion(data?.errors).filter(esMensajeAceptable)
    if (mensajesValidacion.length > 0) {
      return mensajesValidacion.join('\n')
    }

    // 2. Mensajes descriptivos del backend
    if (esMensajeAceptable(data?.mensaje)) {
      return data.mensaje.trim()
    }

    // 3. Respuestas en texto plano
    if (esMensajeAceptable(data)) {
      return data.trim()
    }

    // 4. Respuestas HTTP sin mensaje descriptivo
    if (response) {
      const status = response.status
      if (status === 400 || status === 404 || status === 409 || status === 503) {
        if (defaultExplicito) {
          return mensajePorDefecto
        }
        switch (status) {
          case 400:
            return 'Error de validación en la solicitud.'
          case 404:
            return 'No se encontró el recurso solicitado.'
          case 409:
            return 'La operación no pudo realizarse debido a un conflicto.'
          case 503:
            return 'El servicio no se encuentra disponible temporalmente. Intente nuevamente.'
        }
      }
      return mensajePorDefecto
    }

    // 5. Errores de comunicación
    if (error?.request) {
      return 'No fue posible comunicarse con el servidor. Intente nuevamente.'
    }

    // 6. Errores inesperados
    return mensajePorDefecto
  } catch (e) {
    return mensajePorDefecto
  }
}

// Filtrado heurístico: reduce la exposición de contenido técnico, pero no garantiza detectar todos los casos posibles.
function esMensajeAceptable(valor) {
  if (typeof valor !== 'string') return false
  const texto = valor.trim()
  if (texto === '') return false
  if (/<[a-z][\s\S]*>/i.test(texto)) return false
  if (/exception|stack trace|traceback/i.test(texto)) return false
  return true
}

function extraerMensajesValidacion(errors) {
  const mensajes = []
  const visitar = (valor, profundidad = 0) => {
    if (profundidad > 5 || valor == null) return
    if (typeof valor === 'string') {
      if (valor.trim() !== '') mensajes.push(valor)
      return
    }
    if (Array.isArray(valor)) {
      valor.forEach((item) => visitar(item, profundidad + 1))
      return
    }
    if (typeof valor === 'object') {
      Object.keys(valor).forEach((clave) => visitar(valor[clave], profundidad + 1))
    }
  }
  try {
    visitar(errors)
  } catch (e) {
    // ignorar estructuras inesperadas
  }
  return mensajes
}

import { boot } from 'quasar/wrappers'
import axios from 'axios'

/**
 * Instancia global de Axios configurada para el backend .NET.
 * Se utiliza la variable de entorno API_URL definida en quasar.config.js 
 * para facilitar el despliegue entre ambientes (Dev, Staging, Prod).
 */
const api = axios.create({
  baseURL: process.env.API_URL || 'http://localhost:5000',
  headers: { 'Content-Type': 'application/json' }
})

api.interceptors.request.use(config => {
  if (process.env.DEV) {
    console.debug(`[API →] ${config.method?.toUpperCase()} ${config.url}`)
  }
  return config
})

api.interceptors.response.use(
  response => {
    if (process.env.DEV) {
      console.debug(`[API ←] ${response.status} ${response.config.url}`)
    }
    return response
  },
  error => {
    const message =
      error.response?.data?.error || error.message || 'Network error'
    console.error('[API ✗]', message)
    return Promise.reject(error)
  }
)

export default boot(({ app }) => {
  app.config.globalProperties.$api = api
})

export { api }

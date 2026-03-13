import { api } from 'src/boot/axios'

/**
 * Configuración por defecto para las consultas al API de INEGI.
 * DEFAULT_INDICATORS: IDs de población y vivienda según el Censo.
 * DEFAULT_STATE: '00' representa el total Nacional.
 */
const DEFAULT_INDICATORS = '6207129061,1002000038,6207019009'
const DEFAULT_STATE       = '00'

/**
 * Capa de servicio para el API de INEGI.
 * * Esta estructura centraliza los endpoints, facilitando el mantenimiento si
 * las rutas del backend .NET llegan a cambiar.
 */
export const inegiApi = {
  /**
   * @param {string} indicators - Comma-separated indicator IDs
   * @param {string} state      - INEGI geographic code ("00" = national)
   * @returns {Promise<AxiosResponse<ApiResponse<IndicatorDto[]>>>}
   */
  getIndicators (indicators = DEFAULT_INDICATORS, state = DEFAULT_STATE) {
    return api.get('/api/inegi/indicators', { params: { indicators, state } })
  },

  /**
   * Obtiene valores crudos (Series de tiempo) sin nombres ni descripciones.
   * Útil para procesos rápidos de cálculo o gráficas comparativas simples.   *
   * @param {string} indicators
   * @param {string} state
   */
  getIndicatorValues (indicators = DEFAULT_INDICATORS, state = DEFAULT_STATE) {
    return api.get('/api/inegi/indicators/values', { params: { indicators, state } })
  },

  /**
   * Obtiene únicamente los catálogos de metadatos (CL_INDICATOR).
   * Sirve para obtener las descripciones oficiales del INEGI sin descargar valores.   *
   * @param {string} indicators
   */
  getIndicatorMetadata (indicators = DEFAULT_INDICATORS) {
    return api.get('/api/inegi/indicators/metadata', { params: { indicators } })
  }
}

<template>
  <q-page class="dashboard-page" padding>

    <!-- ─── Cabecera ──────────────────────────────────────────────────── -->
    <div class="row items-start q-mb-md">
      <div class="col">
        <div class="row items-center q-gutter-sm q-mb-xs">
          <q-chip color="primary" text-color="white" icon="home" dense>INEGI</q-chip>
          <q-chip color="red-2" text-color="red-9" icon="analytics" dense>Analítica Avanzada</q-chip>
        </div>
        <h4 class="q-my-none text-primary text-weight-bold">Prospectos de Crédito de Vivienda</h4>
        <p class="text-caption text-grey-6 q-mb-none">
          Población en edad de adquirir vivienda · Fuente: INEGI BIE 2.0 · Censo de Población y Vivienda 2020
        </p>
      </div>
      <div v-if="lastUpdated" class="col-auto text-caption text-grey-5">
        <q-icon name="update" class="q-mr-xs" />{{ lastUpdated }}
      </div>
    </div>

    <!-- ─── Filtro por Estado ──────────────────────────────────────────────────── -->
    <q-card flat bordered class="q-mb-lg">
      <q-card-section>
        <div class="row q-gutter-md items-center">
          <div class="col-12 col-sm-7">
            <q-select
              v-model="selectedState"
              :options="STATE_OPTIONS"
              label="Entidad Federativa"
              outlined dense emit-value map-options options-dense
            >
              <template #prepend><q-icon name="location_on" /></template>
            </q-select>
          </div>
          <div class="col-12 col-sm-auto">
            <q-btn
              label="Actualizar"
              color="primary"
              icon="refresh"
              unelevated
              :loading="loading"
              @click="fetchData"
            />
          </div>
          <div class="col-12 col-sm-auto">
            <q-btn
              label="Nacional"
              color="grey-6"
              flat
              icon="public"
              :disable="loading || selectedState === '00'"
              @click="selectedState = '00'"
            />
          </div>
        </div>
      </q-card-section>
    </q-card>

    <!-- ─── Sección de Error ──────────────────────────────────────────────────── -->
    <q-banner v-if="error" class="bg-negative text-white q-mb-md" rounded>
      <template #avatar><q-icon name="error_outline" color="white" size="sm" /></template>
      {{ error }}
      <template #action>
        <q-btn flat color="white" dense label="Cerrar" @click="error = null" />
      </template>
    </q-banner>

    <!-- ─── Cargando ───────────────────────────────────────────────────────── -->
    <div v-if="loading">
      <q-skeleton height="100px" class="q-mb-md" />
      <div class="row q-gutter-md q-mb-md">
        <div v-for="n in 3" :key="n" class="col-12 col-sm-4">
          <q-card flat bordered>
            <q-card-section>
              <q-skeleton type="text" width="60%" />
              <q-skeleton type="text" width="40%" height="2.5rem" class="q-mt-sm" />
              <q-skeleton type="text" width="50%" class="q-mt-sm" />
            </q-card-section>
          </q-card>
        </div>
      </div>
      <q-skeleton height="340px" class="q-mb-md" />
    </div>

    <!-- ─── Información ──────────────────────────────────────────────────────────── -->
    <div v-else-if="enrichedIndicators.length">

      <!-- KPI + tarjetas individuales -->
      <stats-cards :indicators="enrichedIndicators" />

      <!-- Tabla + Mapa -->
      <div class="row q-gutter-md q-mb-md">
        <div class="col-12 col-lg-5">
          <!-- Solo los 3 grupos de edad en la dona -->
          <indicator-chart
            :indicators="populationIndicators"
            title="Distribución por Grupo de Edad"
          />
        </div>
        <div class="col-12 col-lg-6">
          <mexico-map
            :selected-state="selectedState"
            :indicators="populationIndicators"
            @update:selected-state="onMapStateSelected"
          />
        </div>
      </div>

      <!-- Comparativo estatal de No pobre / No vulnerable -->
      <state-comparison-chart
        :selected-state="selectedState"
        class="q-mb-md"
        @update:selected-state="onMapStateSelected"
      />

      <!-- Insight narrativo -->
      <q-card flat bordered class="q-mb-md" style="border-left: 4px solid #dd0528">
        <q-card-section class="row items-start q-gutter-md">
          <div class="col-auto">
            <q-icon name="lightbulb" color="amber-8" size="2rem" />
          </div>
          <div class="col">
            <div class="text-subtitle2 text-weight-bold q-mb-xs text-primary">
              ¿Por qué este segmento es clave para INFONAVIT?
            </div>
            <p class="text-body2 text-grey-8 q-mb-none">
              La población de <strong>20 a 34 años</strong> en <strong>{{ selectedStateLabel }}</strong>
              suma <strong class="text-primary">{{ formatNum(totalProspects) }} personas</strong>
              (Censo 2020): el universo de prospectos potenciales por rango de edad.
              Al cruzarlo con el indicador de <strong>población no pobre y no vulnerable
              ({{ noPobreVulnerablePct != null ? noPobreVulnerablePct.toFixed(1) + '%' : 'N/D' }})</strong>,
              se estima un universo de
              <strong class="text-secondary">{{ formatNum(effectiveProspects) }} prospectos efectivos</strong>
              con condiciones financieras favorables para adquirir un crédito INFONAVIT.
            </p>
          </div>
        </q-card-section>
      </q-card>
    </div>

    <!-- ─── Estado Vacio ───────────────────────────────────────────────────── -->
    <div v-else class="text-center q-py-xl text-grey-5">
      <q-icon name="query_stats" size="5rem" color="grey-4" />
      <p class="text-h6 q-mt-sm q-mb-xs">Sin datos</p>
      <p class="text-caption">Selecciona una entidad o presiona <strong>Actualizar</strong></p>
    </div>

  </q-page>
</template>

<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import { useQuasar }   from 'quasar'
import { inegiApi }    from 'src/services/api'
import StatsCards            from 'src/components/StatsCards.vue'
import IndicatorChart        from 'src/components/IndicatorChart.vue'
import MexicoMap             from 'src/components/MexicoMap.vue'
import StateComparisonChart  from 'src/components/StateComparisonChart.vue'

// ─── Constantes ────────────────────────────────────────────────────────────────
const DEFAULT_INDICATORS = '1002000070,1002000073,1002000076,8999998764'

// IDs que representan conteos de población (no porcentajes)
const POPULATION_IDS = new Set(['1002000070', '1002000073', '1002000076'])

// Nombres cortos para cada indicador
const AGE_SHORT = {
  '1002000070': '20 – 24 años',
  '1002000073': '25 – 29 años',
  '1002000076': '30 – 34 años',
  '8999998764': 'No pobre / No vulnerable'
}

const STATE_OPTIONS = [
  { label: 'Nacional',                        value: '00' },
  { label: 'Aguascalientes',                  value: '01' },
  { label: 'Baja California',                 value: '02' },
  { label: 'Baja California Sur',             value: '03' },
  { label: 'Campeche',                        value: '04' },
  { label: 'Coahuila de Zaragoza',            value: '05' },
  { label: 'Colima',                          value: '06' },
  { label: 'Chiapas',                         value: '07' },
  { label: 'Chihuahua',                       value: '08' },
  { label: 'Ciudad de México',                value: '09' },
  { label: 'Durango',                         value: '10' },
  { label: 'Guanajuato',                      value: '11' },
  { label: 'Guerrero',                        value: '12' },
  { label: 'Hidalgo',                         value: '13' },
  { label: 'Jalisco',                         value: '14' },
  { label: 'Estado de México',                value: '15' },
  { label: 'Michoacán de Ocampo',             value: '16' },
  { label: 'Morelos',                         value: '17' },
  { label: 'Nayarit',                         value: '18' },
  { label: 'Nuevo León',                      value: '19' },
  { label: 'Oaxaca',                          value: '20' },
  { label: 'Puebla',                          value: '21' },
  { label: 'Querétaro',                       value: '22' },
  { label: 'Quintana Roo',                    value: '23' },
  { label: 'San Luis Potosí',                 value: '24' },
  { label: 'Sinaloa',                         value: '25' },
  { label: 'Sonora',                          value: '26' },
  { label: 'Tabasco',                         value: '27' },
  { label: 'Tamaulipas',                      value: '28' },
  { label: 'Tlaxcala',                        value: '29' },
  { label: 'Veracruz de Ignacio de la Llave', value: '30' },
  { label: 'Yucatán',                         value: '31' },
  { label: 'Zacatecas',                       value: '32' }
]

// ─── Estado ────────────────────────────────────────────────────────────────────
const $q            = useQuasar()
const loading       = ref(false)
const error         = ref(null)
const indicators    = ref([])
const lastUpdated   = ref(null)
const selectedState = ref('00')

watch(selectedState, () => fetchData())

// ─── Calculado ─────────────────────────────────────────────────────────────────
const enrichedIndicators = computed(() =>
  indicators.value.map(ind => ({
    ...ind,
    nombre: AGE_SHORT[ind.id] || ind.nombre,
    type:   POPULATION_IDS.has(ind.id) ? 'population' : 'percentage'
  }))
)

const populationIndicators = computed(() =>
  enrichedIndicators.value.filter(i => i.type === 'population')
)

const totalProspects = computed(() =>
  populationIndicators.value.reduce((sum, ind) => sum + (ind.ultimoValor ?? 0), 0)
)

const noPobreVulnerablePct = computed(() => {
  const ind = enrichedIndicators.value.find(i => i.id === '8999998764')
  return ind?.ultimoValor ?? null
})

const effectiveProspects = computed(() => {
  if (!totalProspects.value || !noPobreVulnerablePct.value) return null
  return totalProspects.value * (noPobreVulnerablePct.value / 100)
})

const selectedStateLabel = computed(() => {
  const opt = STATE_OPTIONS.find(o => o.value === selectedState.value)
  return opt?.label || 'Nacional'
})

// ─── Metodos ──────────────────────────────────────────────────────────────────
function formatNum (n) {
  if (n == null) return 'N/D'
  return n.toLocaleString('es-MX', { maximumFractionDigits: 0 })
}

async function fetchData () {
  loading.value = true
  error.value   = null
  try {
    const { data: envelope } = await inegiApi.getIndicators(DEFAULT_INDICATORS, selectedState.value)
    if (!envelope.success) throw new Error(envelope.error ?? 'Error desconocido')
    indicators.value  = envelope.data ?? []
    lastUpdated.value = new Date().toLocaleString('es-MX')
  } catch (err) {
    error.value =
      err.response?.data?.error ||
      err.message               ||
      'No se pudo conectar con el servidor. Verifica que el backend esté en ejecución.'
  } finally {
    loading.value = false
  }
  if (error.value) {
    try { $q.notify({ type: 'negative', message: error.value }) } catch (_) {}
  }
}

function onMapStateSelected (code) {
  selectedState.value = code
}

onMounted(fetchData)
</script>

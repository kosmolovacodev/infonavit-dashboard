<template>
  <q-card flat bordered>
    <q-card-section class="row items-center q-pb-none">
      <div class="col">
        <div class="text-h6 text-weight-bold" style="color:#dd0528">
          Población No Pobre / No Vulnerable por Estado
        </div>
        <div class="text-caption text-grey-6">
          Ordena los estados por capacidad financiera de adquirir vivienda · Fuente: CONEVAL vía INEGI BIE
        </div>
      </div>
      <q-badge style="background:#283990;color:white" label="Comparativo estatal" />
    </q-card-section>

    <q-card-section>
      <!-- Giratorio inicial -->
      <div v-if="loading && !hasData" class="flex flex-center" style="height:520px">
        <div class="text-center">
          <q-spinner size="3rem" style="color:#283990" />
          <p class="q-mt-sm text-grey-6 q-mb-sm">Consultando {{ progress }}/32 estados...</p>
          <q-linear-progress
            :value="progress / 32"
            style="width:220px; margin:0 auto; height:6px; background:#e8eaf6"
            color="primary"
            rounded
          />
        </div>
      </div>

      <!-- Estado vacío -->
      <div v-else-if="!loading && !hasData" class="flex flex-center text-grey-4" style="height:520px">
        <div class="text-center">
          <q-icon name="bar_chart" size="3rem" />
          <p class="q-mt-sm text-body2">Sin datos disponibles</p>
        </div>
      </div>

      <!-- Grafico con barra de progreso incremental -->
      <div v-else>
        <!-- Progreso mientras sigue cargando -->
        <div v-if="loading" class="q-mb-xs row items-center q-gutter-sm">
          <q-linear-progress
            :value="progress / 32"
            color="secondary"
            rounded
            style="height:4px; flex:1"
          />
          <span class="text-caption text-grey-5" style="white-space:nowrap">{{ progress }}/32</span>
        </div>

        <!-- Canvas con altura explícita para Chart.js -->
        <div style="position:relative; height:560px">
          <canvas ref="canvasRef" />
        </div>
      </div>
    </q-card-section>

    <q-card-section class="q-pt-none">
      <p class="text-caption text-grey-6 q-mb-none">
        <q-icon name="touch_app" size="xs" class="q-mr-xs" />
        Haz clic en una barra para filtrar el mapa y los indicadores ·
        Seleccionado:
        <strong style="color:#dd0528">{{ CODE_TO_NAME[selectedState] || 'Nacional' }}</strong>
      </p>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch, onMounted, onBeforeUnmount, nextTick } from 'vue'
import {
  Chart, CategoryScale, LinearScale, BarElement, Tooltip, Legend, BarController
} from 'chart.js'
import { inegiApi } from 'src/services/api'

Chart.register(CategoryScale, LinearScale, BarElement, BarController, Tooltip, Legend)

// ── INFONAVIT colores ────────────────────────────────────────────────────
const INF_BLUE   = '#283990'
const INF_RED    = '#dd0528'
const INF_GRAY   = '#333333'

const props = defineProps({
  selectedState: { type: String, default: '00' }
})
const emit = defineEmits(['update:selectedState'])

const canvasRef   = ref(null)
let   chartInst   = null
const loading     = ref(true)
const progress    = ref(0)
const stateValues = ref({})

const INDICATOR_ID = '8999998764'
const STATE_CODES  = Array.from({ length: 32 }, (_, i) => String(i + 1).padStart(2, '0'))

const CODE_TO_NAME = {
  '01':'Aguascalientes',      '02':'Baja California',      '03':'Baja California Sur',
  '04':'Campeche',            '05':'Coahuila de Zaragoza', '06':'Colima',
  '07':'Chiapas',             '08':'Chihuahua',            '09':'Ciudad de México',
  '10':'Durango',             '11':'Guanajuato',           '12':'Guerrero',
  '13':'Hidalgo',             '14':'Jalisco',              '15':'Estado de México',
  '16':'Michoacán de Ocampo', '17':'Morelos',              '18':'Nayarit',
  '19':'Nuevo León',          '20':'Oaxaca',               '21':'Puebla',
  '22':'Querétaro',           '23':'Quintana Roo',         '24':'San Luis Potosí',
  '25':'Sinaloa',             '26':'Sonora',               '27':'Tabasco',
  '28':'Tamaulipas',          '29':'Tlaxcala',             '30':'Veracruz de Ign. de la Llave',
  '31':'Yucatán',             '32':'Zacatecas'
}

// ── Calculado ──────────────────────────────────────────────────────────────────
const hasData = computed(() => Object.keys(stateValues.value).length > 0)

const sortedStates = computed(() =>
  STATE_CODES
    .filter(c => stateValues.value[c] != null)
    .map(c => ({ code: c, name: CODE_TO_NAME[c] ?? c, value: stateValues.value[c] }))
    .sort((a, b) => b.value - a.value)
)

// ── Colores ────────────────────────────────────────────────────────────────────
function buildColors () {
  return sortedStates.value.map(s =>
    s.code === props.selectedState
      ? INF_RED                         // rojo INFONAVIT para el seleccionado
      : '#ab5765'          // rojo claro para el resto
  )
}

function buildBorderColors () {
  return sortedStates.value.map(s =>
    s.code === props.selectedState ? '#a8001c' : '#ab5765'
  )
}

// ── Dibujar Grafico ──────────────────────────────────────────────────────────────
async function render () {
  await nextTick()
  if (!canvasRef.value || !hasData.value) return

  if (chartInst) {
    chartInst.destroy()
    chartInst = null
  }

  const states = sortedStates.value
  try{
  chartInst = new Chart(canvasRef.value, {
    type: 'bar',
    data: {
      labels: states.map(s => s.name),
      datasets: [{
        label:           '% No pobre y no vulnerable',
        data:            states.map(s => s.value),
        backgroundColor: buildColors(),
        borderColor:     buildBorderColors(),
        borderWidth:     1.5,
        borderRadius:    5,
        borderSkipped:   false
      }]
    },
    options: {
      indexAxis:           'y',
      responsive:          true,
      maintainAspectRatio: false,
      animation:           { duration: 250 },
      cursor:              'pointer',
      onClick: (_, elements) => {
        if (elements.length) emit('update:selectedState', states[elements[0].index].code)
      },
      plugins: {
        legend: { display: false },
        tooltip: {
          backgroundColor: 'rgba(255,255,255,0.97)',
          titleColor:      INF_BLUE,
          bodyColor:       INF_GRAY,
          borderColor:     INF_BLUE,
          borderWidth:     1,
          padding:         10,
          callbacks: {
            title: ctx => ctx[0]?.label ?? '',
            label: ctx => {
              const rank = ctx.dataIndex + 1
              return `  ${ctx.parsed.x.toFixed(2)}%  ·  #${rank} de 32 estados`
            }
          }
        }
      },
      scales: {
        x: {
          beginAtZero: true,
          suggestedMax: 65,
          ticks: {
            callback: v => v + '%',
            font:     { size: 11 },
            color:    INF_GRAY
          },
          grid: { color: 'rgba(0,0,0,0.05)' }
        },
        y: {
          ticks: {
            font:       { size: 10 },
            color:      INF_GRAY,
            crossAlign: 'far'
          },
          grid: { display: false }
        }
      }
    }
  })
  } catch (error) {
    console.error('Error al instanciar el grafico:', error)
  }
}

// ── Solo actualizar colores cuando cambia el estado seleccionado (sin redibujar completo)
watch(() => props.selectedState, () => {
  if (!chartInst) return
  chartInst.data.datasets[0].backgroundColor = buildColors()
  chartInst.data.datasets[0].borderColor     = buildBorderColors()
  chartInst.update('none')
})

// ── Carga de Datos ─────────────────────────────────────────────────────────────
onMounted(async () => {
  const BATCH = 6
  for (let i = 0; i < STATE_CODES.length; i += BATCH) {
    const batch = STATE_CODES.slice(i, i + BATCH)
    await Promise.allSettled(
      batch.map(async code => {
        try {
          const { data: env } = await inegiApi.getIndicators(INDICATOR_ID, code)
          if (env.success && env.data?.length) {
            const val = env.data[0]?.ultimoValor
            if (val != null) stateValues.value = { ...stateValues.value, [code]: val }
          }
        } catch (e) {
          console.warn('StateComparisonChart: failed state', code, e.message)
        }
        progress.value++
      })
    )
    // Renderizado Incremental: Se va mostrando acorde va cargando 
    if (hasData.value) render()
  }
  loading.value = false
  render()
})

onBeforeUnmount(() => chartInst?.destroy())
</script>

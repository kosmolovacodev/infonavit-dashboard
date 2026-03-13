<template>
  <q-card flat bordered>
    <q-card-section class="row items-center q-pb-none">
      <div class="text-h6 col">{{ title }}</div>
      <q-badge color="primary" outline label="Grupo 20 – 34 años" />
    </q-card-section>

    <q-card-section>
      <div v-if="!hasData" class="flex flex-center text-grey-4" style="height: 340px">
        <div class="text-center">
          <q-icon name="donut_large" size="3rem" />
          <p class="q-mt-sm text-body2">Sin datos para graficar</p>
        </div>
      </div>

      <!-- height must be explicit for Chart.js responsive mode -->
      <div v-else style="position: relative; height: 340px;">
        <canvas ref="canvasRef" />
      </div>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import {
  Chart, DoughnutController, ArcElement, Tooltip, Legend
} from 'chart.js'

// Registro de controladores y elementos necesarios para el gráfico de tipo Doughnut
Chart.register(DoughnutController, ArcElement, Tooltip, Legend)

// ── Plugin: Texto centralizado (KPI) ──────────────────────────────────
// Este plugin dibuja manualmente en el canvas para mostrar el total en el "hoyo" del dona
const centerLabelPlugin = {
  id: 'centerLabel',
  afterDraw (chart) {
    if (chart.config.type !== 'doughnut') return
    const { ctx, chartArea } = chart
    if (!chartArea) return

    // Cálculo de coordenadas centrales del área del gráfico
    const cx    = (chartArea.left + chartArea.right)  / 2
    const cy    = (chartArea.top  + chartArea.bottom) / 2
    
    // Cálculo del total sumando todos los datasets
    const total = chart.data.datasets[0].data.reduce((a, b) => a + (b || 0), 0)
    
    // Formateo de número compacto (ej: 1.2M en lugar de 1,200,000)
    const label = total.toLocaleString('es-MX', { notation: 'compact', maximumFractionDigits: 1 })

    ctx.save()
    ctx.textAlign    = 'center'
    ctx.textBaseline = 'middle'

    // Dibujo del Valor Principal (Número)
    ctx.font      = 'bold 24px Roboto, sans-serif'
    ctx.fillStyle = '#dd0528' // Rojo
    ctx.fillText(label, cx, cy - 12)

    // Dibujo del Subtítulo (Etiqueta)
    ctx.font      = '12px Roboto, sans-serif'
    ctx.fillStyle = '#dd0528'
    ctx.fillText('prospectos', cx, cy + 14)

    ctx.restore()
  }
}

// Registro del plugin personalizado para que esté disponible en la instancia
Chart.register(centerLabelPlugin)

// ── Props y Estado ────────────────────────────────────────────────────────────
const props = defineProps({
  // Indicadores provenientes del API de INEGI
  indicators: { type: Array,  default: () => [] },
  title:      { type: String, default: 'Distribución por Grupo de Edad' }
})

const canvasRef = ref(null) // Referencia al elemento <canvas> del template
let   chartInst = null      // Instancia interna de Chart.js

// Paleta de colores institucional con variantes para jerarquía visual
const PALETTE = [
  { bg: '#dd0528', border: '#ad021e' }, // Rojo Principal
  { bg: '#a6243a', border: '#801d2d' }, // Rojo Oscuro
  { bg: '#e0677a', border: '#91434f' }, // Rojo Claro / Rosa
  { bg: 'rgba(21, 101, 192, 0.88)', border: '#1565C0' }, // Azul (Match con badges)
  { bg: 'rgba(245,127,  23, 0.88)', border: '#E65100' }  // Naranja de contraste
]

// Propiedad computada para verificar si existen datos válidos antes de renderizar
const hasData = computed(() => props.indicators.some(i => i.ultimoValor != null))

// ── Lógica de Datos ───────────────────────────────────────────────────────────
/**
 * Mapea los indicadores a la estructura de datos que entiende Chart.js
 */
function buildDataset () {
  const labels   = []
  const data     = []
  const bgColors = []
  const bdColors = []

  props.indicators.forEach((ind, i) => {
    labels.push(ind.nombre || ind.id)
    data.push(ind.ultimoValor ?? 0)
    // Aplicación cíclica de la paleta si hay más datos que colores definidos
    bgColors.push(PALETTE[i % PALETTE.length].bg)
    bdColors.push(PALETTE[i % PALETTE.length].border)
  })

  return {
    labels,
    datasets: [{
      data,
      backgroundColor: bgColors,
      borderColor:     bdColors,
      borderWidth:     2,
      hoverOffset:     14 // Efecto de expansión al pasar el mouse
    }]
  }
}

// ── Renderizado ───────────────────────────────────────────────────────────────
/**
 * Inicializa o destruye/recrea la instancia del gráfico
 */
function render () {
  if (!canvasRef.value || !hasData.value) return
  
  // Limpieza de instancia previa para evitar fugas de memoria y errores de canvas
  chartInst?.destroy()

  chartInst = new Chart(canvasRef.value, {
    type: 'doughnut',
    data: buildDataset(),
    options: {
      responsive:          true,
      maintainAspectRatio: false,
      cutout:              '62%', // Grosor del anillo (Doughnut)
      animation:           { duration: 500 },
      plugins: {
        legend: {
          display:  true,
          position: 'bottom',
          labels: {
            padding:   18,
            boxWidth:  14,
            font:      { size: 12, family: 'Roboto' },
            color:     '#000000'
          }
        },
        tooltip: {
          callbacks: {
            // Personalización del tooltip para mostrar valor real y porcentaje
            label: ctx => {
              const val   = ctx.parsed
              const total = ctx.dataset.data.reduce((a, b) => a + b, 0)
              const pct   = total ? ((val / total) * 100).toFixed(1) : '0.0'
              const fmt   = val.toLocaleString('es-MX', { maximumFractionDigits: 0 })
              return `  ${fmt}  (${pct}%)`
            }
          }
        }
      }
    }
  })
}

// ── Ciclo de Vida ─────────────────────────────────────────────────────────────
onMounted(render)

// Limpieza explícita al destruir el componente
onBeforeUnmount(() => chartInst?.destroy())

// Observador profundo para refrescar el gráfico cuando los datos del API cambien
watch(() => props.indicators, render, { deep: true })
</script>

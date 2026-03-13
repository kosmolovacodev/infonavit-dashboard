<template>
  <q-card flat bordered>
    <q-card-section class="row items-center no-wrap q-pb-xs">
      <div class="text-h6 col">Mapa de Prospectos por Estado</div>
      <div class="row q-gutter-xs items-center">
        <!-- Mapa de Calor por regiones -->
        <q-chip
          v-if="choroLoading"
          color="orange-2" text-color="orange-9"
          icon="download" dense size="sm"
        >
          {{ choroProgress }}/32 estados
        </q-chip>
        <q-chip
          v-else-if="choroLoaded"
          color="red-2" text-color="red-9"
          icon="layers" dense size="sm"
        >
          Mapa de calor activo
        </q-chip>
        <!-- Selectores de Capas WMS -->
        <q-chip
          v-for="(cfg, key) in WMS_CONFIG"
          :key="key"
          :color="activeLayers[key] ? 'primary' : 'red-4'"
          :text-color="activeLayers[key] ? 'white' : 'red-8'"
          clickable dense size="sm" icon="layers"
          @click="toggleLayer(key)"
        >{{ cfg.label }}</q-chip>
      </div>
    </q-card-section>

    <div style="position: relative">
      <div ref="mapEl" style="height: 420px; width: 100%;" />

      <!-- GeoJSON Capa de superposición -->
      <div v-if="mapLoading" class="absolute-full flex flex-center" style="background:rgba(255,255,255,0.88);z-index:999">
        <div class="text-center">
          <q-spinner color="primary" size="3rem" />
          <p class="q-mt-sm text-grey-7">Cargando mapa...</p>
        </div>
      </div>

      <!-- Capa de superposición en caso de error -->
      <div v-if="mapError" class="absolute-full flex flex-center" style="background:rgba(255,255,255,0.92);z-index:999">
        <div class="text-center text-grey-6">
          <q-icon name="map" size="4rem" />
          <p class="q-mt-sm q-mb-xs">{{ mapError }}</p>
          <q-btn color="primary" unelevated dense label="Reintentar" @click="loadGeoJSON" />
        </div>
      </div>

      <!-- Barra de carga del coroplético -->
      <div
        v-if="choroLoading && !mapLoading"
        style="position:absolute;bottom:0;left:0;right:0;z-index:900;pointer-events:none"
      >
        <q-linear-progress
          :value="choroProgress / 32"
          color="orange"
          style="height:4px"
        />
      </div>

      <!-- Leyenda de gradiente de colores (abajo derecha) -->
      <div
        v-if="choroLoaded"
        style="position:absolute;bottom:28px;right:8px;z-index:900;background:rgba(255,255,255,0.93);padding:8px 10px;border-radius:6px;border:1px solid #ddd;font-size:11px"
      >
        <div style="font-weight:600;margin-bottom:4px;color:#333">Prospectos 20–34 años</div>
        <div style="display:flex;align-items:center;gap:6px">
        <div style="background: linear-gradient(to right, #ffcfd5, #ef5350, #dd0528, #8b0000); width: 90px; height: 10px; border-radius: 3px;"></div>        </div>
        <div style="display:flex;justify-content:space-between;width:90px;color:#888;margin-top:2px">
          <span>Menor</span><span>Mayor</span>
        </div>
      </div>
    </div>

    <q-card-section class="q-py-xs">
      <p class="text-caption text-grey-6 q-mb-none">
        <q-icon name="touch_app" size="xs" class="q-mr-xs" />
        Haz clic en un estado para filtrar los indicadores &nbsp;·&nbsp;
        Seleccionado: <strong class="text-primary">{{ CODE_TO_NAME[selectedState] || 'Nacional' }}</strong>
      </p>
    </q-card-section>
  </q-card>
</template>

<script setup>
import { ref, watch, onMounted, onBeforeUnmount, nextTick } from 'vue'
import { inegiApi } from 'src/services/api'

const props = defineProps({
  selectedState: { type: String, default: '00' },
  indicators:    { type: Array,  default: () => [] }
})
const emit = defineEmits(['update:selectedState'])

// ── Referencias del mapa ─────────────────────────────────────────────────────────────────
const mapEl        = ref(null)
const mapLoading   = ref(true)
const mapError     = ref(null)
const activeLayers = ref({ estatal: false, municipal: false })

let L            = null
let map          = null
let geojsonLayer = null
const wmsInst    = {}

// ── Estado / Reactividad del mapa coroplético ──────────────────────────────────────────────────────────
const stateData     = ref({})
const choroLoading  = ref(false)
const choroProgress = ref(0)
const choroLoaded   = ref(false)

const CHORO_IDS   = '1002000070,1002000073,1002000076'
const STATE_CODES = Array.from({ length: 32 }, (_, i) => String(i + 1).padStart(2, '0'))

const AGE_LABELS = {
  '1002000070': '20–24 años',
  '1002000073': '25–29 años',
  '1002000076': '30–34 años'
}

// ── Configuración de Web Map Service ───────────────────────────────────────────────────────────────────────
const WMS_BASE   = 'https://gaia.inegi.org.mx/wmedios/geoserver/wms'
const WMS_CONFIG = {
  estatal:   { layers: 'mxli8:ent_00', label: 'Estatal' },
  municipal: { layers: 'mxli8:mun_00', label: 'Municipal' }
}

// ── Diccionario de búsqueda de nombres y códigos ─────────────────────────────────────────────────────────
const NAME_TO_CODE = {
  'aguascalientes':'01','baja california':'02','baja california sur':'03',
  'campeche':'04','coahuila':'05','coahuila de zaragoza':'05',
  'colima':'06','chiapas':'07','chihuahua':'08',
  'ciudad de mexico':'09','ciudad de méxico':'09','distrito federal':'09',
  'durango':'10','guanajuato':'11','guerrero':'12','hidalgo':'13',
  'jalisco':'14','estado de mexico':'15','estado de méxico':'15','mexico':'15',
  'michoacan':'16','michoacán':'16','michoacán de ocampo':'16',
  'morelos':'17','nayarit':'18','nuevo leon':'19','nuevo león':'19',
  'oaxaca':'20','puebla':'21','queretaro':'22','querétaro':'22',
  'quintana roo':'23','san luis potosi':'24','san luis potosí':'24',
  'sinaloa':'25','sonora':'26','tabasco':'27','tamaulipas':'28',
  'tlaxcala':'29','veracruz':'30','veracruz de ignacio de la llave':'30',
  'yucatan':'31','yucatán':'31','zacatecas':'32'
}

const CODE_TO_NAME = {
  '00':'Nacional',
  '01':'Aguascalientes',      '02':'Baja California',      '03':'Baja California Sur',
  '04':'Campeche',            '05':'Coahuila de Zaragoza', '06':'Colima',
  '07':'Chiapas',             '08':'Chihuahua',            '09':'Ciudad de México',
  '10':'Durango',             '11':'Guanajuato',           '12':'Guerrero',
  '13':'Hidalgo',             '14':'Jalisco',              '15':'Estado de México',
  '16':'Michoacán de Ocampo', '17':'Morelos',              '18':'Nayarit',
  '19':'Nuevo León',          '20':'Oaxaca',               '21':'Puebla',
  '22':'Querétaro',           '23':'Quintana Roo',         '24':'San Luis Potosí',
  '25':'Sinaloa',             '26':'Sonora',               '27':'Tabasco',
  '28':'Tamaulipas',          '29':'Tlaxcala',             '30':'Veracruz de Ignacio de la Llave',
  '31':'Yucatán',             '32':'Zacatecas'
}

// ── Funciones auxiliares ───────────────────────────────────────────────────────────────────
function normalizeStr (s) {
  return (s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim()
}

function getStateCode (feature) {
  const p   = feature.properties || {}
  const raw = p.CVE_ENT || p.cve_ent || p.code
  if (raw) return raw.toString().padStart(2, '0').substring(0, 2)
  const name = normalizeStr(p.NOM_ENT || p.nombre || p.name || p.NAME || '')
  return NAME_TO_CODE[name] || null
}

// ── Escala de colores del coroplético ───────────────────────────────
function getChoroColor (code) {
  const entry = stateData.value[code]
  // Color base si no hay datos (Rojo muy tenue/Rosa)
  if (!entry || entry.total === 0) return '#FFEBEE' 

  const values = Object.values(stateData.value).map(d => d.total).filter(v => v > 0)
  if (values.length === 0) return '#FFEBEE'

  const min = Math.min(...values)
  const max = Math.max(...values)
  // Normalizamos el valor entre 0 y 1
  const t = max > min ? (entry.total - min) / (max - min) : 0.5

  // Definición de stops (RGB) de claro a oscuro (Estilo Alazan)
  const stops = [
    [255, 235, 238], // #FFEBEE (Muy bajo)
    [239, 83,  80],  // #EF5350 (Medio bajo)
    [221, 5,   40],  // #DD0528 (Rojo Alazan - Medio)
    [183, 28,  28],  // #B71C1C (Alto)
    [121, 0,   0]    // Rojo quemado (Muy alto)
  ]

  const idx  = t * (stops.length - 1)
  const lo   = Math.floor(idx)
  const hi   = Math.min(lo + 1, stops.length - 1)
  const f    = idx - lo
  const lerp = (a, b) => Math.round(a + f * (b - a))

  return `rgb(${lerp(stops[lo][0], stops[hi][0])},${lerp(stops[lo][1], stops[hi][1])},${lerp(stops[lo][2], stops[hi][2])})`
}

// ── Estilo visual de las caracteristicas ─────────────────────────────────────────────────────────────
function featureStyle (feature) {
  const code     = getStateCode(feature)
  const selected = code === props.selectedState
  const fill     = Object.keys(stateData.value).length > 0 ? getChoroColor(code) : '#e00429'

  return {
    fillColor:   fill,
    fillOpacity: selected ? 0.95 : 0.65,
    color:       selected ? '#F57F17' : '#9c061f',
    weight:      selected ? 3.0       : 0.6
  }
}

// ── Generación de estructura HTML para los cuadros de información ──────────────────────────────────────────────────────────────
function buildTooltipHtml (feature) {
  const code  = getStateCode(feature)
  const name  = CODE_TO_NAME[code] || feature.properties?.NOM_ENT || feature.properties?.name || 'Estado'
  const entry = stateData.value[code]

  let html = `<b style="font-size:13px">${name}</b>`
  html += '<hr style="margin:5px 0;border:0;border-top:1px solid #ddd"/>'

  if (entry) {
    // Datos especificos del estado obtenidos de la carga del coropletico
    const total = entry.total.toLocaleString('es-MX', { maximumFractionDigits: 0 })
    html += `<div style="font-size:12px;margin-bottom:4px"><b>Total prospectos:</b> <span style="color:#dd0528;font-weight:700">${total}</span></div>`
    Object.entries(entry.byId).forEach(([id, val]) => {
      const fmt   = val.toLocaleString('es-MX', { maximumFractionDigits: 0 })
      const label = AGE_LABELS[id] || id
      html += `<div style="font-size:11px;color:#555;margin:2px 0">${label}: ${fmt}</div>`
    })
    html += `<div style="font-size:10px;color:#aaa;margin-top:4px">Censo de Población 2020</div>`
  } else {
    html += `<div style="font-size:11px;color:#aaa">Cargando datos del estado...</div>`
  }

  return html
}

// ── Coropletico: consulta de datos de los 32 estados ──────────────────────────────────────────
async function loadChoroData () {
  choroLoading.value  = true
  choroProgress.value = 0
  choroLoaded.value   = false

  const BATCH = 6
  for (let i = 0; i < STATE_CODES.length; i += BATCH) {
    const batch = STATE_CODES.slice(i, i + BATCH)
    await Promise.allSettled(
      batch.map(async code => {
        try {
          const { data: env } = await inegiApi.getIndicators(CHORO_IDS, code)
          if (env.success && env.data?.length) {
            const byId  = {}
            let   total = 0
            env.data.forEach(ind => {
              byId[ind.id] = ind.ultimoValor ?? 0
              total       += ind.ultimoValor ?? 0
            })
            // Disparar la reactividad de Vue mediante el operador spread
            stateData.value = { ...stateData.value, [code]: { total, byId } }
          }
        } catch (e) {
          console.warn('Choro failed for state', code, e.message)
        }
        choroProgress.value++
        // Actualizar colores de fomra incremental cada 6 estados procesados
        if (choroProgress.value % 6 === 0) geojsonLayer?.setStyle(featureStyle)
      })
    )
  }

  geojsonLayer?.setStyle(featureStyle)
  choroLoading.value = false
  choroLoaded.value  = true
}

// ── Inicialización del mapa y configuración de Leaflet ────────────────────────────────────────────────────────
onMounted(async () => {
  await nextTick()
  const lf = await import('leaflet')
  L = lf.default ?? lf

  if (L.Icon?.Default) {
    delete L.Icon.Default.prototype._getIconUrl
    L.Icon.Default.mergeOptions({
      iconRetinaUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon-2x.png',
      iconUrl:       'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon.png',
      shadowUrl:     'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png'
    })
  }

  if (!document.getElementById('leaflet-css')) {
    const link = document.createElement('link')
    link.id    = 'leaflet-css'
    link.rel   = 'stylesheet'
    link.href  = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'
    document.head.appendChild(link)
  }

  map = L.map(mapEl.value, {
    center: [23.6345, -102.5528], zoom: 5, minZoom: 4, maxZoom: 14
  })

  L.tileLayer('https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png', {
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> &copy; <a href="https://carto.com/">CARTO</a>',
    subdomains: 'abcd', maxZoom: 20
  }).addTo(map)

  await loadGeoJSON()
  // Iniciar la carga del coropletico en segundo plano tras el renderizado del mapa.
  loadChoroData()
})

onBeforeUnmount(() => { map?.remove(); map = null })

// ── Obtención del GeoJSON con URLs de Respaldo (Fallbacks) ─────────────────────────────────────────
async function fetchWithTimeout (url, ms = 12000) {
  const ctrl  = new AbortController()
  const timer = setTimeout(() => ctrl.abort(), ms)
  try {
    const res = await fetch(url, { signal: ctrl.signal })
    if (!res.ok) throw new Error('HTTP ' + res.status)
    return res.json()
  } finally {
    clearTimeout(timer)
  }
}

const GEOJSON_URLS = [
  'https://raw.githubusercontent.com/angelnmara/geojson/master/mexicoHigh.json',
  'https://raw.githubusercontent.com/PhantomInsights/mexican-geojson/master/states.geojson',
  'https://cdn.jsdelivr.net/gh/angelnmara/geojson@master/mexicoHigh.json'
]

async function loadGeoJSON () {
  mapLoading.value = true
  mapError.value   = null
  let data    = null
  let lastErr = null

  for (const url of GEOJSON_URLS) {
    try {
      data = await fetchWithTimeout(url)
      break
    } catch (err) {
      console.warn('GeoJSON fetch failed for', url, err.message)
      lastErr = err
    }
  }

  if (!data) {
    mapError.value   = 'No se pudo cargar el mapa (' + (lastErr?.message ?? 'sin conexión') + ')'
    mapLoading.value = false
    return
  }

  try {
    geojsonLayer?.remove()
    geojsonLayer = L.geoJSON(data, {
      style: featureStyle,
      onEachFeature (feature, layer) {
        const code = getStateCode(feature)
        layer.on({
          click () {
            if (code) emit('update:selectedState', code)
          },
          mouseover (e) {
            e.target.setStyle({ weight: 2.5, fillOpacity: 0.85 })
            e.target.bindTooltip(buildTooltipHtml(feature), {
              sticky: true, opacity: 0.97, className: 'inegi-tooltip'
            }).openTooltip()
          },
          mouseout (e) {
            geojsonLayer.resetStyle(e.target)
            e.target.closeTooltip()
          }
        })
      }
    }).addTo(map)
    map.fitBounds(geojsonLayer.getBounds(), { padding: [10, 10] })
  } catch (err) {
    mapError.value = 'Error al renderizar el mapa: ' + err.message
  } finally {
    mapLoading.value = false
  }
}

function toggleLayer (key) {
  activeLayers.value[key] = !activeLayers.value[key]
  if (activeLayers.value[key]) {
    wmsInst[key] = L.tileLayer.wms(WMS_BASE, {
      layers: WMS_CONFIG[key].layers, format: 'image/png',
      transparent: true, version: '1.1.1', attribution: '© INEGI', opacity: 0.65
    }).addTo(map)
  } else {
    wmsInst[key]?.remove()
    delete wmsInst[key]
  }
}

watch(() => props.selectedState, () => { geojsonLayer?.setStyle(featureStyle) })
</script>

<style>
.inegi-tooltip {
  background: rgba(255,255,255,0.97);
  border: 1px solid #2E7D32;
  border-radius: 6px;
  padding: 8px 12px;
  font-family: 'Roboto', sans-serif;
  font-size: 13px;
  box-shadow: 0 2px 8px rgba(0,0,0,0.18);
  min-width: 160px;
}
</style>

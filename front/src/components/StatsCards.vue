<template>
  <div v-if="!indicators.length" class="row justify-center q-py-xl text-grey-5">
    <div class="col-12 text-center">
      <q-icon name="query_stats" size="5rem" color="grey-4" />
      <p class="text-h6 q-mt-sm">Sin datos cargados</p>
    </div>
  </div>

  <div v-else class="q-px-md q-mb-md">

    <!-- ── totales lado a lado ─────────────────────────────────────── -->
    <div class="row q-col-gutter-md q-mb-md">

      <!-- Total por edad -->
      <div class="col-12 col-sm-6">
        <q-card flat class="bg-primary text-white full-height">
          <q-card-section class="row items-center no-wrap full-height">
            <div class="col">
              <div class="text-caption q-mb-xs" style="opacity:.7;text-transform:uppercase;letter-spacing:.06em">
                <q-icon name="groups" class="q-mr-xs" />
                Total Prospectos · Grupo 20 – 34 años · {{ prospectYear }}
              </div>
              <div class="text-h2 text-weight-bold">{{ formatNum(totalProspects) }}</div>
              <div class="text-body2 q-mt-xs" style="opacity:.75">
                personas en rango de edad para crédito INFONAVIT
              </div>
            </div>
            <div class="col-auto q-pl-md gt-xs">
              <q-icon name="home_work" size="4.5rem" style="opacity:.60" />
            </div>
          </q-card-section>
        </q-card>
      </div>

      <!-- Prospectos efectivos -->
      <div class="col-12 col-sm-6" v-if="effectiveProspects != null">
        <q-card flat class="full-height" style="background:#FFB3BD;border:2px solid #dd0528">
          <q-card-section class="row items-center no-wrap full-height">
            <div class="col">
              <div class="text-caption text-red-9 q-mb-xs" style="text-transform:uppercase;letter-spacing:.06em">
                <q-icon name="verified_user" class="q-mr-xs" />
                Prospectos Efectivos
              </div>
              <div class="text-h2 text-weight-bold text-red-9">{{ formatNum(effectiveProspects) }}</div>
              <div class="text-caption text-red-8 q-mt-xs">
                Total edad × {{ noPobrePct?.toFixed(1) }}% no pobre/vulnerable · {{ noPobreYear }}
              </div>
            </div>
            <div class="col-auto q-pl-md gt-xs">
              <q-icon name="how_to_reg" size="4.5rem" color="white" style="opacity:.5" />
            </div>
          </q-card-section>
        </q-card>
      </div>
    </div>

    <!-- ── Tarjetas por grupo de edad ─────────────────────────────────────── -->
    <div class="row q-col-gutter-md q-mb-md">
      <div
        v-for="(ind, idx) in populationIndicators"
        :key="ind.id"
        class="col-12 col-sm-4"
      >
        <q-card
          flat bordered class="full-height"
          :style="{ borderLeft: '4px solid ' + BORDER_COLORS[idx % BORDER_COLORS.length] }"
        >
          <q-card-section>

            <!-- Encabezado -->
            <div class="row items-center no-wrap q-mb-md">
              <q-avatar
                :color="COLORS[idx % COLORS.length]"
                text-color="white" size="34px" class="q-mr-sm"
              >
                <q-icon :name="AGE_ICONS[idx % AGE_ICONS.length]" size="18px" />
              </q-avatar>
              <div class="col">
                <div class="text-subtitle2 text-weight-bold" :style="{ color: BORDER_COLORS[idx % BORDER_COLORS.length] }">
                  {{ ind.nombre || ind.id }}
                </div>
                <q-badge color="grey-4" text-color="grey-7" :label="'Censo ' + (ind.ultimoPeriodo || '2020')" />
              </div>
            </div>

            <!-- Prospectos potenciales -->
            <div class="text-caption text-grey-6 q-mb-xs">Prospectos potenciales</div>
            <div class="text-h4 text-weight-bold" :style="{ color: BORDER_COLORS[idx % BORDER_COLORS.length] }">
              {{ formatNum(ind.ultimoValor) }}
            </div>
            <div class="q-mt-xs q-mb-md">
              <q-linear-progress
                :value="share(ind.ultimoValor)"
                :color="COLORS[idx % COLORS.length]"
                rounded style="height:5px" class="q-mb-xs"
              />
              <span class="text-caption text-grey-6">{{ pct(ind.ultimoValor) }}% del total por edad</span>
            </div>

            <!-- Divisor -->
            <q-separator class="q-mb-md" />

            <!-- Prospectos efectivos por grupo -->
            <div class="text-caption text-grey-6 q-mb-xs">
              <q-icon name="verified_user" size="xs" class="q-mr-xs" color="red-7" />
              Prospectos efectivos
            </div>
            <div v-if="noPobrePct != null" class="row items-end no-wrap q-gutter-xs">
              <div class="text-h5 text-weight-bold text-red-8">
                {{ formatNum(effectivePerGroup(ind.ultimoValor)) }}
              </div>
              <div class="text-caption text-grey-6 q-pb-xs">
                (× {{ noPobrePct.toFixed(1) }}%)
              </div>
            </div>
            <div v-else class="text-caption text-grey-5">Cargando...</div>

          </q-card-section>
        </q-card>
      </div>
    </div>

    <!-- ── Indicador contextual: No pobre / No vulnerable ─────────────────── -->
    <div v-if="contextIndicator" class="row q-mb-sm">
      <div class="col-12">
        <q-card flat bordered style="background:white;border:1px solid #dd0528">
          <q-card-section class="row items-center q-gutter-md">
            <div class="col-auto">
              <q-icon name="shield" color="red-7" size="2.5rem" />
            </div>
            <div class="col">
              <div class="text-caption text-red-9 text-uppercase text-weight-medium q-mb-xs">
                Indicador de Bienestar Económico (CONEVAL) · {{ contextIndicator.ultimoPeriodo }}
              </div>
              <div class="row items-end q-gutter-sm">
                <div class="text-h4 text-weight-bold text-red-9">
                  {{ contextIndicator.ultimoValor?.toFixed(2) }}%
                </div>
                <div class="text-body2 text-red-8 q-pb-xs">
                  de la población es <strong>no pobre y no vulnerable</strong>
                </div>
              </div>
              <div class="text-caption text-grey-7 q-mt-xs">
                Multiplica el total de prospectos por edad × este porcentaje para estimar
                cuántos tienen capacidad financiera real para un crédito hipotecario.
              </div>
            </div>
            <div class="col-auto">
              <q-circular-progress
                :value="contextIndicator.ultimoValor ?? 0"
                :max="100"
                size="70px"
                :thickness="0.16"
                color="red-7"
                track-color="red-2"
                show-value
                class="text-red-9 text-weight-bold"
                font-size="12px"
              >
                {{ contextIndicator.ultimoValor?.toFixed(1) }}%
              </q-circular-progress>
            </div>
          </q-card-section>
        </q-card>
      </div>
    </div>

  </div>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  indicators: { type: Array, default: () => [] }
})

// ─── Constantes ─────────────────────────────────────────────────────────────────

const AGE_ICONS    = ['person', 'people', 'groups']
const COLORS       = ['red-8', 'red-7', 'red-6']
const BORDER_COLORS = ['#dd0528', '#dd0528', '#dd0528']

// ─── Calculado ─────────────────────────────────────────────────────────────────

const populationIndicators = computed(() =>
  props.indicators.filter(i => i.type === 'population')
)

const contextIndicator = computed(() =>
  props.indicators.find(i => i.type === 'percentage') ?? null
)

const totalProspects = computed(() =>
  populationIndicators.value.reduce((sum, i) => sum + (i.ultimoValor ?? 0), 0)
)

const prospectYear = computed(() =>
  populationIndicators.value[0]?.ultimoPeriodo || '2020'
)

const noPobrePct  = computed(() => contextIndicator.value?.ultimoValor ?? null)
const noPobreYear = computed(() => contextIndicator.value?.ultimoPeriodo || '')

const effectiveProspects = computed(() => {
  if (!totalProspects.value || noPobrePct.value == null) return null
  return Math.round(totalProspects.value * (noPobrePct.value / 100))
})

// ─── Metodos ─────────────────────────────────────────────────────────────────

function effectivePerGroup (val) {
  if (val == null || noPobrePct.value == null) return null
  return Math.round(val * (noPobrePct.value / 100))
}

function formatNum (value) {
  if (value == null) return 'N/D'
  return Math.round(value).toLocaleString('es-MX')
}

function share (val) {
  if (!val || !totalProspects.value) return 0
  return val / totalProspects.value
}

function pct (val) {
  return (share(val) * 100).toFixed(1)
}
</script>

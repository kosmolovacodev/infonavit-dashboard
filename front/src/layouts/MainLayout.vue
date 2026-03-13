<template>
  <q-layout view="hHh lpR fFf">

    <q-header elevated class="bg-primary text-white">
      <q-toolbar>
        <q-avatar square size="36px" class="q-mr-sm">
          <img src="../images/logo2.png" alt="INEGI Logo" style="width:100%;height:100%;object-fit:contain";color:white />
        </q-avatar>

        <q-toolbar-title class="text-weight-bold">
          Infonavit
          <span class="text-caption text-white-7 q-ml-sm" style="font-weight: 400">
            Indicadores Económicos
          </span>
        </q-toolbar-title>

        <q-chip
          outline
          color="white"
          text-color="white"
          icon="api"
          label="BISE 2.0"
          class="q-ml-sm"
          dense
        />
      </q-toolbar>
    </q-header>

    <!-- ─── Contenido de la página ─────────────────────────────────────────────────── -->
    <q-page-container>
      <router-view />
    </q-page-container>

    <!-- ─── Pie de Pagina ───────────────────────────────────────────────────────── -->
    <q-footer class="bg-grey-9 text-white text-center q-pa-xs">
      <div class="text-caption">
        Datos proporcionados por
        <a
          href="https://www.inegi.org.mx"
          target="_blank"
          rel="noopener"
          class="text-amber-4"
        >INEGI</a>
        · Banco de Información Económica (BIE) API v2.0 ·
        {{ currentYear }}
      </div>
    </q-footer>

  </q-layout>
</template>

<script setup>
import { useQuasar } from 'quasar'

const $q         = useQuasar()
const currentYear = new Date().getFullYear()
</script>

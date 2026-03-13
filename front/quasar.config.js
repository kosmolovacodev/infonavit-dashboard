/* eslint-env node */
const { configure } = require('quasar/wrappers')

module.exports = configure(function (/* ctx */) {
  return {
    // Archivos de arranque que se ejecutan antes de que la app se monte
    boot: ['axios'],

    // CSS Global
    css: ['app.scss'],

    // Paquetes de Iconos y Fuentes
    extras: [
      'roboto-font',
      'material-icons'
    ],

    build: {
      target: {
        browser: ['es2019', 'edge88', 'firefox78', 'chrome87', 'safari13.1'],
        node: 'node20'
      },
      vueRouterMode: 'hash',
      env: {
        API_URL: process.env.API_URL || 'http://localhost:5000'
      }
    },

    devServer: {
      open: true,
      port: 9000
    },

    framework: {
      config: {
        dark: false,
        // Paleta oficial INFONAVIT
        brand: {
          primary:   '#dd0528',   // Azul INFONAVIT
          secondary: '#dd0528',   // Rojo INFONAVIT
          accent:    '#283990',
          dark:      '#252525',   // Gris INFONAVIT
          positive:  '#f00930',
          negative:  '#C10015',
          info:      '#1565C0',
          warning:   '#F57F17'
        },

        notify: {
          position: 'top-right',
          timeout: 3000
        }
      },

      // Plugins Quasar que se usan en la app
      plugins: ['Notify', 'Loading', 'Dialog']
    },

    animations: []
  }
})

import MainLayout from 'layouts/MainLayout.vue'
import Dashboard  from 'pages/Dashboard.vue'

const routes = [
  {
    path:      '/',
    component: MainLayout,
    children: [
      { path: '', component: Dashboard }
    ]
  },

  // Catch-all — redirect unknown routes back to home
  {
    path:     '/:catchAll(.*)*',
    redirect: '/'
  }
]

export default routes

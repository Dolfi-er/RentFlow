import { createApp } from 'vue'
import App from './App.vue'
import pinia from './services/pinia'
import router from './router/router'

async function enableMocking() {
  if (import.meta.env.VITE_API_MOCKING === 'true') {
    const { network } = await import('virtual:msw')
    const { handlers } = await import('./mocks/handlers.ts')

    network.configure({ handlers })
    await network.enable()
  }
}

enableMocking().then(() => {
  createApp(App).use(pinia).use(router).mount('#app')
})

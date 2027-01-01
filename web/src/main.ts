import { createOrderFlowApp } from '@/app/createOrderFlowApp'
import { answerSilentCheck } from '@/shared/session/silentCheck'

if (!answerSilentCheck()) {
  createOrderFlowApp().app.mount('#app')
}

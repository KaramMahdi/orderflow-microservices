<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { VAlert } from 'vuetify/components/VAlert'
import { VBtn } from 'vuetify/components/VBtn'
import { VProgressLinear } from 'vuetify/components/VProgressLinear'
import { errorText } from '@/shared/api/errorText'
import { registerCustomer, updateMyCustomer } from '@/shared/api/generated/api'
import type { UpdateCustomerDto } from '@/shared/api/generated/api.schemas'
import { useChange } from '@/shared/api/useChange'
import { useMyCustomer } from '@/shared/api/useMyCustomer'
import { config } from '@/shared/config'
import ChangeError from '@/shared/ui/ChangeError.vue'
import MyDetailsForm from './MyDetailsForm.vue'

const { t } = useI18n()
const { customer, error, refetch, setCustomer } = useMyCustomer()

const saving = useChange({
  name: 'save-my-details',
  send: (details: UpdateCustomerDto) =>
    customer.value ? updateMyCustomer(details) : registerCustomer(details),
  onSuccess: setCustomer,
})
const { error: savingError, isPending, isSuccess, secondsLeft } = saving
</script>

<template>
  <h1 class="mb-4">{{ t('navigation.myDetails') }}</h1>

  <VAlert v-if="error" type="error" class="my-4">
    {{ errorText(error, t) }}
    <template #append>
      <VBtn variant="outlined" @click="refetch()">{{ t('actions.tryAgain') }}</VBtn>
    </template>
  </VAlert>

  <template v-if="customer !== undefined">
    <p v-if="!customer" class="mb-4">{{ t('customers.registerHint') }}</p>
    <MyDetailsForm
      :customer="customer"
      :is-saving="isPending"
      :is-blocked="secondsLeft > 0"
      @save="saving.run"
    >
      <ChangeError v-if="savingError" :error="savingError" :seconds-left="secondsLeft" />
      <VAlert v-if="isSuccess" type="success" class="my-4">
        {{ t('customers.saved') }}
        <template #append>
          <VBtn variant="outlined" :to="config.paths.createOrder">
            {{ t('navigation.createOrder') }}
          </VBtn>
        </template>
      </VAlert>
    </MyDetailsForm>
  </template>
  <VProgressLinear v-else-if="!error" indeterminate :aria-label="t('actions.loading')" />
</template>

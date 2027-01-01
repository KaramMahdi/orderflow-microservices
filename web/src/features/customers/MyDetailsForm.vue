<script setup lang="ts">
import { reactive } from 'vue'
import { useI18n } from 'vue-i18n'
import type { SubmitEventPromise } from 'vuetify'
import { VBtn } from 'vuetify/components/VBtn'
import { VCard } from 'vuetify/components/VCard'
import { VForm } from 'vuetify/components/VForm'
import { VTextField } from 'vuetify/components/VTextField'
import type { CustomerDto, UpdateCustomerDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import AddressFields from '@/shared/ui/AddressFields.vue'
import { useFieldRules } from '@/shared/ui/fieldRules'
import { isFormValid } from '@/shared/ui/submitForm'
import { textDirection } from '@/shared/ui/textDirection'

const { customer, isSaving, isBlocked } = defineProps<{
  /** Null for a user who registers. */
  customer: CustomerDto | null
  isSaving: boolean
  isBlocked: boolean
}>()

const emit = defineEmits<{ save: [details: UpdateCustomerDto] }>()

/** What came of the last try. It stands before the button, or it would be below the end of a small screen. */
defineSlots<{ default?: () => unknown }>()

const { t } = useI18n()
const { required } = useFieldRules()
const { limits } = config

// A copy. What the user types stays, also when the page reads the customer again.
const details = reactive({
  name: customer?.name ?? '',
  email: customer?.email ?? '',
  address: { street: '', city: '', postalCode: '', countryCode: '', ...customer?.address },
})

async function submit(submission: SubmitEventPromise) {
  if (await isFormValid(submission)) {
    emit('save', details)
  }
}
</script>

<template>
  <VCard class="panel airmail pa-6" max-width="960">
    <VForm :disabled="isSaving" @submit.prevent="submit">
      <VTextField
        v-model="details.name"
        :label="t('customers.name')"
        :rules="[required]"
        :maxlength="limits.customerName"
        :dir="textDirection(details.name)"
        autocomplete="name"
        class="mb-2"
      />
      <VTextField
        v-model="details.email"
        :label="t('customers.email')"
        :rules="[required]"
        :maxlength="limits.email"
        :dir="textDirection(details.email)"
        type="email"
        autocomplete="email"
        class="mb-2"
      />
      <h2 class="text-title-large my-4">{{ t('customers.address') }}</h2>
      <AddressFields v-model="details.address" />
      <slot />
      <VBtn
        type="submit"
        color="primary"
        size="large"
        class="mt-4"
        :loading="isSaving"
        :disabled="isBlocked"
      >
        {{ t(customer ? 'customers.save' : 'customers.register') }}
      </VBtn>
    </VForm>
  </VCard>
</template>

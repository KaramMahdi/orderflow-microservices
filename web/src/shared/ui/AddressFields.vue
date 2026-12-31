<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { VCol, VRow } from 'vuetify/components/VGrid'
import { VTextField } from 'vuetify/components/VTextField'
import type { AddressDto } from '@/shared/api/generated/api.schemas'
import { config } from '@/shared/config'
import { useLanguage } from '@/shared/i18n/useLanguage'
import { isCountryCode, useFieldRules } from './fieldRules'
import { textDirection } from './textDirection'

/** A draft of the form around it. The fields write into it. */
const address = defineModel<AddressDto>({ required: true })

const { t } = useI18n()
const { language } = useLanguage()
const { required, countryCode } = useFieldRules()
const { limits } = config

/** The browser knows the names of the countries. The name shows the user whether the two letters are the right ones. */
const countryName = computed(() => {
  const code = address.value.countryCode?.trim() ?? ''
  const names = new Intl.DisplayNames([language.value], { type: 'region', fallback: 'none' })
  return isCountryCode(code) ? names.of(code.toUpperCase()) : undefined
})
</script>

<template>
  <VTextField
    v-model="address.street"
    :label="t('address.street')"
    :rules="[required]"
    :maxlength="limits.street"
    :dir="textDirection(address.street)"
    autocomplete="street-address"
    variant="outlined"
    class="mb-2"
  />
  <VRow>
    <VCol cols="12" md="4">
      <VTextField
        v-model="address.city"
        :label="t('address.city')"
        :rules="[required]"
        :maxlength="limits.city"
        :dir="textDirection(address.city)"
        autocomplete="address-level2"
        variant="outlined"
      />
    </VCol>
    <VCol cols="12" md="4">
      <VTextField
        v-model="address.postalCode"
        :label="t('address.postalCode')"
        :maxlength="limits.postalCode"
        :dir="textDirection(address.postalCode)"
        autocomplete="postal-code"
        variant="outlined"
      />
    </VCol>
    <VCol cols="12" md="4">
      <VTextField
        v-model="address.countryCode"
        :label="t('address.countryCode')"
        :hint="countryName ?? t('address.countryCodeHint')"
        persistent-hint
        :rules="[countryCode]"
        :maxlength="limits.countryCode"
        autocomplete="country"
        variant="outlined"
      />
    </VCol>
  </VRow>
</template>

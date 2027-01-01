<script setup lang="ts">
import { computed } from 'vue'
import { parcelLook } from './parcelLook'

const { name } = defineProps<{ name: string }>()

const look = computed(() => parcelLook(name))
</script>

<template>
  <!-- In the place of a missing picture: the product in its packing, with its first letter. Only for the eye. -->
  <svg viewBox="0 0 400 300" aria-hidden="true" class="d-block w-100 h-100">
    <rect width="400" height="300" :fill="look.tint" fill-opacity="0.12" />
    <circle cx="200" cy="146" r="104" :fill="look.tint" fill-opacity="0.14" />
    <ellipse cx="200" cy="224" rx="88" ry="9" fill="#000" fill-opacity="0.14" />

    <template v-if="look.shape === 'box'">
      <path d="M136 112h128v104a6 6 0 0 1-6 6H142a6 6 0 0 1-6-6z" fill="#E3B27A" />
      <g class="lid">
        <path d="M128 94a6 6 0 0 1 6-6h132a6 6 0 0 1 6 6v24H128z" fill="#CF9757" />
        <path d="M186 88h28v46l-14-9-14 9z" fill="#F6E3C8" />
      </g>
    </template>
    <template v-else-if="look.shape === 'bag'">
      <path
        d="M172 98V82a28 28 0 0 1 56 0v16"
        fill="none"
        stroke="#9C6B36"
        stroke-width="6"
        stroke-linecap="round"
        class="lid"
      />
      <path d="M140 96h120l8 120a6 6 0 0 1-6 6H138a6 6 0 0 1-6-6z" :fill="look.tint" />
      <path d="M140 96h120l1 16H139z" fill="#000" fill-opacity="0.16" />
      <circle cx="172" cy="104" r="4" fill="#FFF" />
      <circle cx="228" cy="104" r="4" fill="#FFF" />
    </template>
    <template v-else-if="look.shape === 'tin'">
      <path d="M142 104v104c0 10 26 17 58 17s58-7 58-17V104z" :fill="look.tint" />
      <path d="M142 104v104c0 6 9 11 22 14V104z" fill="#FFF" fill-opacity="0.16" />
      <path d="M142 126c0 10 26 16 58 16s58-6 58-16v-8H142z" fill="#000" fill-opacity="0.12" />
      <g class="lid">
        <path d="M136 92v18c0 10 29 17 64 17s64-7 64-17V92z" fill="#D9C3A0" />
        <ellipse cx="200" cy="92" rx="64" ry="16" fill="#F6E3C8" />
        <ellipse cx="200" cy="90" rx="13" ry="4.5" fill="#B98B52" />
      </g>
    </template>
    <template v-else>
      <path
        d="M146 96h108c-2 36 10 64 10 110 0 10-6 16-16 16h-96c-10 0-16-6-16-16 0-46 12-74 10-110z"
        fill="#F0C896"
      />
      <path d="M145 128h110l2 16H143z" :fill="look.tint" />
      <g class="lid">
        <path d="M142 78a5 5 0 0 1 5-5h106a5 5 0 0 1 5 5v22H142z" fill="#CF9757" />
        <path d="M150 90h100" stroke="#FFF" stroke-width="3" stroke-dasharray="6 6" />
      </g>
    </template>

    <rect x="164" y="154" width="72" height="50" rx="6" fill="#FFF" />
    <text
      x="200"
      y="180"
      text-anchor="middle"
      dominant-baseline="central"
      font-size="30"
      font-weight="600"
      fill="#3A2A18"
    >
      {{ Array.from(name)[0] }}
    </text>
  </svg>
</template>

<style scoped>
.lid {
  transition: transform 0.3s ease-out;
}
</style>

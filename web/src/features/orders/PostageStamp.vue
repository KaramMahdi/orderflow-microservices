<template>
  <!-- A postage stamp with its postmark, for an order that has gone off. Only for the eye. -->
  <svg viewBox="0 0 120 104" aria-hidden="true" class="postage-stamp">
    <g transform="rotate(6 66 52)">
      <rect x="32" y="14" width="68" height="78" fill="#FFF" />
      <rect
        x="32"
        y="14"
        width="68"
        height="78"
        fill="none"
        stroke="rgb(var(--v-theme-hero))"
        stroke-width="6"
        stroke-linecap="round"
        stroke-dasharray="0 9.73"
      />
      <rect x="40" y="22" width="52" height="62" fill="#FFC56B" />
      <path d="M50 48h32v22a3 3 0 0 1-3 3H53a3 3 0 0 1-3-3z" fill="#E3B27A" />
      <path d="M48 40h36v10H48z" fill="#B97F42" />
      <path d="M62 40h8v17l-4-3-4 3z" fill="#FFF" />
    </g>
    <g class="postmark" fill="none" stroke="#FFF" stroke-width="3" stroke-linecap="round">
      <circle cx="32" cy="66" r="21" fill="rgb(var(--v-theme-hero))" />
      <circle cx="32" cy="66" r="15" stroke-width="1.5" />
      <path d="m25 66 5 5 9-10" />
    </g>
  </svg>
</template>

<style scoped>
.postmark {
  transform-origin: 32px 66px;
  animation: press calc(var(--arrival) * 1.4) calc(var(--arrival) * 1.5) ease-in backwards;
}

@keyframes press {
  from {
    opacity: 0;
    transform: scale(1.8);
  }
}
</style>

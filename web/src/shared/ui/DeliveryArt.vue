<template>
  <!-- A small town, and parcels on their way to an address in it. Only for the eye. -->
  <svg viewBox="0 0 480 260" aria-hidden="true" class="delivery-art">
    <circle cx="250" cy="132" r="112" fill="#FFF" fill-opacity="0.09" />
    <path
      d="M8 238v-44l26-22 26 22v10h22v-58h40v58h16v34zM330 238v-74h34v28l28-23 28 23v-60h34v106z"
      fill="#FFF"
      fill-opacity="0.13"
    />
    <path
      d="M94 160h6v9h-6zM106 160h6v9h-6zM94 180h6v9h-6zM106 180h6v9h-6zM342 178h6v9h-6zM342 198h6v9h-6zM434 148h6v9h-6zM434 168h6v9h-6zM384 204h14v34h-14z"
      fill="#FFC56B"
      fill-opacity="0.75"
    />
    <path
      d="M14 128C60 40 150 24 214 48s126 42 196 24"
      fill="none"
      stroke="#FFF"
      stroke-opacity="0.65"
      stroke-width="2.5"
      stroke-linecap="round"
      stroke-dasharray="2 9"
    />
    <g class="pin">
      <path
        d="M410 14c-13 0-23 10-23 22 0 17 23 35 23 35s23-18 23-35c0-12-10-22-23-22z"
        fill="#FFC56B"
      />
      <circle cx="410" cy="37" r="8" fill="#5A3A12" />
    </g>
    <ellipse cx="246" cy="239" rx="158" ry="9" fill="#000" fill-opacity="0.18" />

    <g class="parcel first">
      <rect x="182" y="130" width="138" height="108" rx="7" fill="#E3B27A" />
      <path d="M182 137a7 7 0 0 1 7-7h124a7 7 0 0 1 7 7v15H182z" fill="#CF9757" />
      <path d="M237 130h28v46l-14-9-14 9z" fill="#F6E3C8" />
      <rect x="272" y="198" width="36" height="26" rx="4" fill="#FFF" />
      <path d="M278 207h24M278 215h15" stroke="#B98B52" stroke-width="3" stroke-linecap="round" />
    </g>
    <g class="parcel second">
      <rect x="100" y="172" width="86" height="66" rx="6" fill="#F0C896" />
      <path d="M100 178a6 6 0 0 1 6-6h74a6 6 0 0 1 6 6v9h-86z" fill="#DBA766" />
      <path d="M134 172h18v66h-18z" fill="#FFF" fill-opacity="0.45" />
    </g>
    <g class="parcel third">
      <rect x="204" y="76" width="88" height="54" rx="6" fill="#FFD48F" />
      <path d="M204 98h88v12h-88zM242 76h12v54h-12z" fill="#E8785A" />
      <path
        d="M248 76c-4-13-23-17-25-7-1 8 14 8 25 7 11 1 26 1 25-7-2-10-21-6-25 7z"
        fill="none"
        stroke="#E8785A"
        stroke-width="5"
        stroke-linejoin="round"
      />
    </g>
    <g class="plane">
      <path d="M26 0-20-17l8 17-8 17z" fill="#FFF" />
      <path d="M26 0-12 0l-8 17z" fill="#C9D3E6" />
    </g>
  </svg>
</template>

<style scoped>
.delivery-art {
  display: block;
  width: 100%;
}

/* The way leads from the words to the address, in both directions of reading. */
[dir='rtl'] .delivery-art {
  transform: scaleX(-1);
}

/* Once, when the page opens: the parcels are put down, and the plane flies its way. */
.parcel,
.pin {
  animation: put-down calc(var(--arrival) * 1.6) ease-out backwards;
}

.second {
  animation-delay: calc(var(--arrival) * 0.3);
}

.third {
  animation-delay: calc(var(--arrival) * 0.9);
}

.pin {
  animation-delay: calc(var(--arrival) * 1.4);
}

/* The same way as the dotted line. */
.plane {
  offset-path: path('M14 128C60 40 150 24 214 48s126 42 196 24');
  offset-distance: 27%;
  animation: fly calc(var(--arrival) * 5) ease-out backwards;
}

@keyframes put-down {
  from {
    opacity: 0;
    transform: translateY(-14px);
  }
}

@keyframes fly {
  from {
    offset-distance: 0%;
    opacity: 0;
  }
}
</style>

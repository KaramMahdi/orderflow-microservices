# ADR-0041: Vuetify 3 is the UI kit, with right-to-left from day one

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Superseded by: [ADR-0042](ADR-0042-vuetify-4.md), 2026-12-29: Vuetify 4 instead of 3. Everything else stays.

Risks: R-072

## Context

The website speaks Arabic and English, so every screen exists from right to left and from left to right. A direction that is added at the end
means going through every screen again. A second kit, or our own CSS next to the kit, breaks it in single places.

## Options considered

Karam named the kit directly. The other candidates that the risk register listed were not compared.

## Decision

**Vuetify 3** is the only UI kit of the website.

- Full right-to-left support from day one, not in a later step.
- Two languages: Arabic and English.
- The direction follows the language: Arabic is right to left, English is left to right. There is no separate switch for the direction.
- All screens are tested in both languages.

## Consequences

Checked on 2026-12-29 in the documentation, the npm registry and the source of Vuetify 3.13.8:

- **Vuetify 3 is no longer the newest major version.** Version 4 came out on 2026-02-23. Version 3 gets fixes only for critical bugs and
  security, until **2027-07-27**. The newest version 3 is 3.13.8 (npm tag `v3-stable`). The npm tag `latest` installs version 4, so the
  version must be named and pinned. The documentation of version 3 is at <https://v3.vuetifyjs.com/>.
- Arabic comes with Vuetify and is marked there as right to left, so its components turn with the language. Vuetify has an adapter for
  vue-i18n, so the texts of the kit and ours come from one place.
- The attributes `lang` and `dir` of the page itself also follow the language. Our own CSS uses logical properties only.
- **The strict Content-Security-Policy needs care (ADR-0034, ADR-0038).** Vuetify writes the colours of its theme into a `<style>` element while
  the page runs. A policy without `'unsafe-inline'` blocks it, unless the element has the nonce of the policy (option `theme.cspNonce`).
  A nonce must be new for every answer, and nginx serves fixed files. How this is solved is settled with the nginx configuration in
  Milestone 11.
- vue-i18n and the direction are part of the scaffold (Milestone 3), and every screen is built and tested in both languages in its own
  milestone. The plan has all of this in Milestone 10, after the screens.
- This decision approves `vuetify`. Other packages around it, such as the plugin for Vite or an icon font, still need approval.
- Tests: each screen in Arabic and in English, with the direction of the page checked; changing the language changes the direction.

## Revisit when

Before 2027-07-27, when the support of version 3 ends, or a screen needs something that Vuetify 3 cannot do.

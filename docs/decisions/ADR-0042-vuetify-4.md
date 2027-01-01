# ADR-0042: Vuetify 4 is the UI kit, with right-to-left from day one

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-072 (supersedes ADR-0041)

## Context

[ADR-0041](ADR-0041-vuetify-and-right-to-left.md) chose Vuetify 3. While it was written, the documentation showed that version 3 gets only critical
fixes, until 2027-07-27, and that version 4 is the active one since 2026-02-23. Nothing is built yet, so changing now costs nothing. Later it
would be an upgrade of every screen.

## Options considered

- A. Stay on Vuetify 3 (ADR-0041).
- B. Start with Vuetify 4.

## Decision

Option chosen: **B, Vuetify 4,** the only UI kit of the website. The rest of ADR-0041 stays as it was decided:

- Full right-to-left support from day one, not in a later step.
- Two languages: Arabic and English.
- The direction follows the language: Arabic is right to left, English is left to right. There is no separate switch for the direction.
- All screens are tested in both languages.
- **A first visit shows English, and the choice of the user is remembered** (Karam, 2026-12-30).

**The look of the website** (Karam, 2027-01-01), before Milestone 12. Karam asked for a modern look with a logo, pictures, movement and colours that the user can change, for
every size of screen. A first version, with planets, was too much, and a second one too plain. The third one is the chosen one:

- The idea is a parcel on its way: a banner with a small town, products without a picture as parcels, a stamp on a placed order, the stripes of airmail on an address, and a receipt for the total.
- The user chooses one of five colours, each by day or by night. A first visit is blue and by day, whatever the system of the user says.
- CSS over the kit is allowed for this look, in the one file `look.css`. Everything else stays with the kit.
- A phone and a tablet have the menu at the lower edge instead of a drawer, and a table is one box for each row on a phone.
- The font is Readex Pro, for Arabic and Latin letters. This approves the package `@fontsource-variable/readex-pro`. The font comes from our own server.

## Consequences

Checked on 2026-12-29 in the documentation, the npm registry and the source of Vuetify 4.4.2, the newest version that day:

- It is a stable release (npm tag `latest`), with the MIT licence. It needs Vue 3.5 or newer and TypeScript 5.4 or newer. The exact version is pinned in
  Milestone 3.
- The documentation is at <https://vuetifyjs.com/>. Examples for version 3 can be wrong: names of styles, sizes and breakpoints changed.
- It supports Chrome and Edge from 119, Firefox from 128 and Safari from 16.4. An older browser is not supported by the website.
- Arabic comes with Vuetify and is marked there as right to left, so its components turn with the language. Vuetify has an adapter for
  vue-i18n, so the texts of the kit and ours come from one place.
- The attributes `lang` and `dir` of the page itself also follow the language. Our own CSS uses logical properties only.
- The language of the browser is not asked: a first visit is in English for everybody. English is also the default of the API (ADR-0021).
- The choice is kept in the browser, so it holds for that browser only, not for the user on another machine. Since 2027-01-01 the choice of the colours
  is kept there too, and nothing else: the token never is (ADR-0034). A stored value that is not a known language counts as no choice.
- All styles of Vuetify 4 are in cascade layers, so CSS of ours outside a layer always wins over the kit. One careless rule changes every
  component: one more reason to write no CSS for what the kit does.
- **The strict Content-Security-Policy needs care (ADR-0034, ADR-0038),** as with version 3. Vuetify writes the colours of its theme into a
  `<style>` element while the page runs. A policy without `'unsafe-inline'` blocks it, unless the element has the nonce of the policy (option
  `theme.cspNonce`). A nonce must be new for every answer, and nginx serves fixed files. **nginx makes it** (Karam, 2026-12-31): the build
  writes a fixed word into the page, nginx replaces it with a random number in every answer and names the same number in the policy,
  and the website gives it to Vuetify. No package was needed.
- vue-i18n and the direction are part of the scaffold (Milestone 3), and every screen is built and tested in both languages in its own
  milestone. The plan has all of this in Milestone 10, after the screens.
- This decision approves `vuetify`. Other packages around it, such as the plugin for Vite or an icon font, still need approval.
- Tests: each screen in Arabic and in English, with the direction of the page checked; changing the language changes the direction; a first visit is in English,
  and a reload keeps the choice.

## Revisit when

Vuetify 5 starts the end of the support of version 4, or a screen needs something that Vuetify 4 cannot do.

# Styles, layouts and colour schemes

Open **Appearance** in the top bar, or **Account → Change appearance**. Selection applies immediately to the whole application. Native radio controls support Tab and arrow keys, and the selected card shows a checkmark as well as a border.

| Style | Appearance |
| --- | --- |
| Modern (default) | Geist sans-serif type (bundled, SIL Open Font License), a dark navigation rail (Workspace and Campus), compact cards and dark primary buttons |
| Classic | The original look: serif accents, soft rounded panels and a light sidebar |

Style is a browser preference only. Every deployment starts in Modern; it is not an API setting. Layouts and colour schemes work with both styles. With `Site__Font=serif`, Modern keeps the serif face instead of Geist. The font is served from the site itself, so the strict `font-src 'self'` policy still applies. In Modern, Site brand uses cooler neutral surfaces, and the rail takes its colour from each scheme's ink colour.

| Layout | Use |
| --- | --- |
| Workspace (`Sidebar`) | Persistent side navigation on desktop |
| Campus (`Header`) | Full-width workspace with navigation across the top |
| Focus (`Focus`) | Centred workspace and single-column dashboard and practice setup |

All layouts keep navigation and account actions available on mobile. They share the same page components, learning data, and interaction controls.

| Colour scheme | Appearance |
| --- | --- |
| Site brand (`Brand`) | Botanical surfaces with the deployment’s primary colour |
| Ocean (`Ocean`) | Cool blue |
| Plum (`Plum`) | Lavender and violet |
| Terracotta (`Terracotta`) | Clay and cream |
| Midnight (`Midnight`) | Dark slate and mint, including native form controls |

## Set deployment defaults

Configure the public `Site` section in `apps/api/appsettings.json`, or set environment variables. For example:

```sh
Site__Layout=Header Site__ColorScheme=Ocean dotnet run --project apps/api
```

The API validates named enum values at startup and exposes them through `GET /api/site-settings`. Wire values use camelCase (`sidebar`, `header`, `focus`, `brand`, `ocean`, `plum`, `terracotta`, `midnight`). Existing configurations default to Workspace and Site brand. No database migration is needed.

`Site__PrimaryColor` customizes **Site brand** only. Other schemes retain their curated accents, including the light accent and dark button text in Midnight. Primary colours must be six-digit hex values and pass the existing contrast validation. Use `Site__Font=serif` for serif typography; `system` is the default. Existing logo, site name, copy, and navigation-label settings work in every layout. Locale settings format dates and numbers; they do not translate the interface.

## Personal preferences

Explicit choices are saved under `learnforge.appearance.v1` in localStorage for the current browser and origin. They are shared by people using that browser profile and do not sync with an account. A choice for one setting leaves the others at their defaults: Modern for style, and the deployment defaults for layout and colour scheme. **Use site defaults** deletes the override. Invalid or obsolete saved values fall back independently; if writing browser storage fails, the current choice still applies and the page explains that it could not be saved.

## Pack designs

A course can bring its own colours, type, corners and view (see [Designs](authoring.md#designs)). They apply inside that course only: its page, its stops and its learning-mode sessions. Navigation, account pages, Content Studio and timed mocks keep the site's design, and so do success, warning, error and focus colours.

A course with a [block map](authoring.md#block-maps) and colours of its own fills the window. One bar in the colours of the course takes the place of the site's navigation and footer, and the timed mocks and results of that course have its design too. The bar leads back to the library, to the sections of the course, to Appearance and to the account; on narrow windows these are in its menu. During a timed mock the bar has no sections. The clock, the question numbers and every control stay in the same place as in any other mock, and success, warning and error colours stay the site's. Learners who turn pack designs off, and Midnight without a `dark` palette, keep the site around the course.

The learner decides first, then the pack, then the site:

- **Use pack designs** on the Appearance page is on by default and saved with the other preferences. Turning it off shows every course in the learner's chosen look.
- On Midnight, a pack's `dark` palette is used if it has one. Otherwise its type, corners and view apply and Midnight's colours stay.
- `Site__PackDesigns` sets the deployment's limit: `Full` (default), `ViewOnly` (the pack's view in the site's look) or `Off`.

## Extend the frontend

- `apps/web/src/_themes.scss`: surface, text, accent, focus, border and feedback tokens; scoped palette previews use the same tokens as real pages.
- `apps/web/src/_layouts.scss`: responsive shell variants. Navigation and the router outlet are shared.
- `apps/web/src/_modern.scss`: the Modern style, scoped to `html[data-style='modern']` and layered over the shared base rules, which are the Classic look. `index.html` sets `data-style="modern"` so the first paint already uses it.
- `apps/web/src/_packs.scss` and `apps/web/src/app/pack-design`: pack type, corners, covers and the directive that sets a pack's tokens on its own element.
- `apps/web/src/_frame.scss` and `apps/web/src/app/course-frame`: the bar and the look of a course that fills the window. A page says which course it belongs to with `CourseFrame.follow`.
- `apps/web/src/_network.scss`: the map, routes, stops and cross-checks.
- `apps/web/src/_activities.scss`: lesson activities, test-case labs, the writing square and confidence.
- `apps/web/src/app/appearance/appearance-preferences.ts`: typed preset descriptions and preference persistence.
- `apps/web/src/app/appearance/appearance-page.ts` and `apps/web/src/_appearance.scss`: accessible live picker and CSS previews.

To add a layout or colour scheme, extend the corresponding API enum, run `make api-types`, then add its frontend metadata and styles. Avoid literal colours in page components; use the shared tokens. Keep success, warning and error meanings consistent across palettes.

The Playwright appearance suite checks all 15 combinations at 320, 768 and 1440 pixels, core text-token contrast (4.5:1), keyboard selection, the default style and a Classic switch that survives a reload, reload persistence, configured defaults, and public page overflow. These checks support accessibility testing; they do not constitute a full accessibility audit.

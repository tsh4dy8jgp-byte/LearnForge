# Marketplace

The marketplace lists content packs that are not part of a site yet. Any signed-in user can browse it at **Marketplace** in the navigation. A Publisher installs a listing for everyone on the site; it then appears in the library like any other pack. Learners rate packs once they are installed.

This first version reads listings from a folder that ships with the server. It does not download packs from the internet, take payments or run plugins.

## What a listing shows

| Field | Source |
| --- | --- |
| Title, description, version, licence, objectives, lesson and question counts | Compiled from the listing's pack file with `ContentEngine`, so they match what an install publishes |
| Publisher, category | The listing's index entry |
| Status: GA, Preview or Beta | The index entry. Preview and Beta pages explain that content may still change |
| Price | The index entry. No price means free |
| Install state: Available, Installed or Update to x | Compares the listing version with the newest release stored on the site |
| Rating | The average and count of this site's learner ratings. Listings that are not installed have none |

Learners can filter by search text, price (any, free, paid) and whether to include Preview and Beta listings.

## Installing

`POST /api/marketplace/{packId}/install` requires the Publisher role. It stores the compiled pack as a new immutable release, records a `pack.installed` audit event and returns the updated listing. The rules match publishing:

- A version that is already stored, or older than the newest stored release, is refused (409). A newer listing version installs as an update; sessions in progress keep the release they started with.
- Paid listings are refused (409) until purchasing exists. Their price is still shown.

## Ratings

`PUT /api/marketplace/{packId}/rating` with `{ "stars": 1–5 }` stores one rating per learner and pack, keyed by pack ID so it carries across releases. A pack must be installed before it can be rated. Ratings appear in the learner's data export (`ratings`) and are deleted with the account.

## Add listings

Listings live in `marketplace/` at the repository root, which the API copies to its output. Set `Marketplace:Directory` (for example `Marketplace__Directory=/srv/learnforge/marketplace`) to use another folder.

`marketplace/index.json`:

```json
{
  "listings": [
    {
      "file": "packs/study-habits.json",
      "publisher": "LearnForge examples",
      "category": "Study skills",
      "status": "preview"
    },
    {
      "file": "packs/web-foundations.json",
      "publisher": "LearnForge examples",
      "category": "Software",
      "status": "beta",
      "price": { "amount": 9, "currency": "USD", "billing": "oneTime" }
    }
  ]
}
```

- `file` is a path relative to the marketplace folder and must stay inside it. Pack files use any source format the compiler accepts, including `exam/1`.
- `status` is `ga`, `preview` or `beta`. `billing` is `oneTime` or `monthly`; `currency` is a three-letter ISO code.
- Publisher is 1 to 80 characters and category 1 to 40.

Invalid entries (unknown fields, a missing or unsafe file path, a pack that fails to compile, a pack ID that is already listed) are logged and skipped, so one bad listing never hides the others. The API rereads the index when it or a listed file changes. `make check-content` compiles the bundled listings, and a test fails if any of them stops compiling.

## Bundled examples

| Listing | Demonstrates |
| --- | --- |
| Study habits that last | A free Preview pack with lessons and a short check |
| Recall foundations | The bundled flashcard pack, already installed |
| Web foundations | A paid Beta exam pack, which can't be installed yet |

## Not yet included

Downloading listings from remote registries, purchasing, publisher accounts and plugins are future work (see the [roadmap](roadmap.md)). There is no plugin runtime, so plugins need a separate design for sandboxing and permissions.

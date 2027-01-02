# Marketplace

The marketplace lists content packs that are not part of a site yet. Any signed-in user can browse it at **Marketplace** in the navigation. A Publisher installs a listing for everyone on the site; it then appears in the library like any other pack. Learners rate packs once they are installed.

Content pack listings come from a folder that ships with the server. The **Plugins** tab manages external integrations for each signed-in account.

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

- A version that is already stored, older than the newest stored release, or more than 10,000 major versions above it, is refused (409). A newer listing version installs as an update; sessions in progress keep the release they started with.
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
- `design` (optional) is the path of the pack's design file. The listing previews it, and installing the pack stores it.
- A faulty entry is skipped and logged; the other listings still load.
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


## Connect a plugin

Open **Marketplace → Plugins**, choose **Connect**, enter the provider details, and select **Verify and save**.

| Plugin | Credentials | What you can do |
| --- | --- | --- |
| GitHub | Fine-grained personal access token with read access to repository metadata | Browse up to 30 recently updated repositories and import a pack as a draft |
| GitLab | GitLab.com personal access token with the `read_api` scope | View up to 30 recently active member projects |
| Azure Foundry | Project endpoint, existing agent name, and a Microsoft Entra access token for the `https://ai.azure.com/.default` scope | Link the named agent and check that the token can read it |
| Amazon Bedrock | Planned | Catalog entry only |

Use **Update** to replace a credential, including when a Foundry access token expires. Foundry connections currently support agent metadata verification. **Disconnect** removes the credential from LearnForge. Provider-side credential revocation is managed in the provider account.

LearnForge encrypts credentials using ASP.NET Core Data Protection and stores them with the signed-in account. Preserve the configured Data Protection key directory across restarts and share it between API replicas. Account deletion removes the stored credentials.

Provider references are available in the [GitHub repository API](https://docs.github.com/en/rest/repos/repos#list-repositories-for-the-authenticated-user), [GitLab Projects API](https://docs.gitlab.com/api/projects/#list-all-projects), and [Microsoft Foundry REST API](https://learn.microsoft.com/en-us/rest/api/microsoft-foundry/aiproject#agents---get-agent).


## Import a pack from GitHub

Sign in as a Publisher and connect GitHub with a fine-grained token that has **Contents: Read** on the source repository. Under **Marketplace → Plugins → GitHub**, select **Import pack** and enter the repository, branch/tag/commit, and repository-relative JSON file path. **View repositories** can populate repository suggestions.

**Preview import** resolves the ref to a commit and runs Studio pack validation. Fix validation errors in GitHub and preview again. You can save a valid preview for 20 minutes. **Save as draft** reads the file at the same commit, so changes to the selected branch after preview do not change the draft. Select **Open draft in Content Studio** to edit it and review it before publishing. Studio shows the imported repository, path, and commit on the saved draft.

Use **Check connection** to test current access and see the last successful check. If access has changed or the token was rejected, choose **Reconnect** to replace the credential. A connection check verifies the plugin's browse or agent access. GitHub imports also require permission to read the selected repository's contents.

## Enable GitHub App authorization

Register a GitHub App with **Contents: Read** and install it on the repositories publishers will use. Register the site's full **Authorization callback URL** ending in `/marketplace/plugins`. Configure the server with `Plugins__GitHub__ClientId`, `Plugins__GitHub__ClientSecret`, and `Plugins__GitHub__CallbackUrl`. Use the public HTTPS URL in production. Loopback HTTP is supported for local development.

The GitHub card shows **Authorize GitHub App** when all three settings are valid. Users authorize with GitHub and return to their signed-in LearnForge account. GitHub limits the connection to permissions shared by the user and the app. LearnForge stores the expiring access credential encrypted and prompts users to reauthorize when it expires. The personal access token option remains available.

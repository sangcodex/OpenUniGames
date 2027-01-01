# Release references

Checked on 2027-01-01 against the repository, the public Pages delivery manifest, and the installed GitHub CLI.

- [About releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases) distinguishes a tagged source archive from uploaded player assets. Keep the playable archive in a release.
- [Creating a release with GitHub CLI](https://cli.github.com/manual/gh_release_create) covers selecting a commit, drafting a prerelease, and attaching assets. Verify the uploaded files before publishing the draft.
- [About large files](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github) documents GitHub's file size limits. Ship the two full playtest videos as release downloads.
- [Creating an issue](https://docs.github.com/en/issues/tracking-your-work-with-issues/using-issues/creating-an-issue) and [GitHub CLI issue creation](https://cli.github.com/manual/gh_issue_create) cover labels and parent tasks. Use the repository's existing labels.
- [Deployed web manifest](https://sangcodex.github.io/OpenUniGames/StreamingAssets/CampusDelivery.json) and [the web branch at review](https://github.com/sangcodex/OpenUniGames/tree/f1dc053146c9e84666581c647bfa08c21ee77dde) include NCUT and thirteen downloadable packs. The [static export in dev](../../web/StreamingAssets/CampusDelivery.json) includes twelve.

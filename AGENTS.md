# Project maintenance

- Comment non-obvious gameplay rules, coordinate conversions, save compatibility and multiplayer decisions. Update comments whenever their assumptions change.
- Add or update Vintage Story Survival Handbook entries for every new or changed gameplay mechanic. Verify in-game that a player can find the instructions and complete the task using the handbook alone.
- Record player-visible changes and compatibility notes under Unreleased in CHANGELOG.md.
- Build with `dotnet build -c Release` after code changes. Report in-game and multiplayer checks separately from compilation.
- Keep each logical change in a focused Git commit. Review the staged diff and exclude unrelated edits, game binaries and generated output.
- For each release, match the changelog version to modinfo.json and create an annotated vX.Y.Z tag.

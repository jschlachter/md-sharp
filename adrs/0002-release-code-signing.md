# 0002: Sign and notarize release binaries

**Status:** Proposed. Deferred to a later iteration; the initial releases under [ADR 0001](0001-static-renderer-on-dotnet.md) ship unsigned.

## Context

md-sharp is distributed as prebuilt binaries on GitHub Releases. Unsigned binaries trigger operating-system warnings:

- **macOS:** Gatekeeper blocks downloaded unsigned binaries. Users must remove the quarantine attribute (`xattr -d com.apple.quarantine mdsharp`) or approve the binary in System Settings.
- **Windows:** SmartScreen warns about unsigned executables from an unknown publisher until the binary builds up a reputation.

Signing needs paid accounts and secrets stored in CI, none of which exist yet. The project does not have a GitHub repository yet either.

## Decision

When this ADR is accepted:

- **macOS:** sign the macOS arm64 and x64 binaries with an Apple Developer ID Application certificate and hardened runtime, notarize them with `notarytool`, and verify them in the release workflow.
- **Windows:** sign the Windows x64 and arm64 binaries with Azure Trusted Signing in the release workflow.
- Store signing credentials only as GitHub Actions secrets. Signing jobs run only for release tags.
- **Linux:** no signing. The published SHA-256 checksums remain the integrity check.

Bare executables can't have a notarization ticket stapled to them, so macOS checks notarization online the first time the binary runs. That's acceptable for a CLI downloaded from GitHub.

## Alternatives

- **Simplest option: stay unsigned** and document the workaround in the release notes. This is what the initial releases do. It's acceptable for early adopters, but it adds friction and looks untrustworthy to wider users.
- **Distribute through Homebrew instead of signing on macOS.** Homebrew does not quarantine formula installs, which avoids Gatekeeper. It doesn't help Windows or direct downloads, and adds a separate distribution channel.
- **A traditional Windows code-signing certificate (OV/EV) instead of Azure Trusted Signing.** It works, but it costs more and needs a hardware token or a cloud HSM. Azure Trusted Signing is cheaper and fits CI.

## Consequences

- An Apple Developer Program membership and an Azure Trusted Signing account are needed, with yearly or monthly costs and identity verification.
- The release workflow gains secret-dependent steps that can't run on forks or locally.
- Notarization adds minutes to each macOS release job.
- When implemented, PROJECT.md "Signing" changes back to "signed before public distribution", and the unsigned-binary notes come out of the release notes.

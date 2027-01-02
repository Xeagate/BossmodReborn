# Xaiver B.M.R 7.5.8.3919 candidate
Source: FFXIV-CombatReborn/BossmodReborn #1450 (closed and merged), exact three source blobs from upstream main c23f880ecfc64e4f26f2a5d5374346d25973bae9, BSD-3-Clause; original authors and license unchanged. No upstream contribution is submitted.
- FRU P1: after the first rotating cone event bundle, update the existing native AOE activation clock with the upstream 2.1 s interval; unchanged bundle deduplication and rotation.
- FRU P4: keep up to two hourglass AOE previews but mark them risky only at the upstream 4.5 s native danger threshold; no additional navigation or predicted safe point.
- A12 Rhalgr Beacon: use the observed cast activation as the deadline and clear the tracked knockback after the matching native cast finishes. Geometry and cast filters remain unchanged.
- Existing .3918 BMR Draw read-only IPC identities, branch defaults, localization, and sources remain unchanged. No broad upstream IPCv2, planner migration or DSR module rename.
- Fixture compiles actual source fragments with deterministic game-component stubs; .3918 baseline 10/20 pass, candidate 20/20. This demonstrates the narrow source-lifetime differences, not correctness of synthetic geometry or live encounters. Full Windows API15 CI required before release; no in-game validation claimed.

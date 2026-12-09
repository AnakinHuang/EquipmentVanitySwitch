# Proposed Development Standard Addendum — 2026-12-09

Status: adopted locally by EVS on its v4.1.1 feature branch; pending promotion during the five-repository joint review. The canonical shared Development Standard and other Mod repositories are intentionally unchanged in this follow-up.

## 1. ServerAuthority configuration section

For a Mod with a ServerSide configuration page and a RestrictServerConfigChanges control:

- Place RestrictServerConfigChanges in its own first section, `ServerAuthority`, before General and every feature section.
- Use the shared settings header icon `[i:509]`: `[i:509] Server authority` / `[i:509] 服务端权限`.
- Keep the section dedicated to server-side authority; do not mix feature toggles into it.
- ClientSide configuration pages retain General as their first section. ServerSide pages then continue with General and feature-specific sections in logical dependency order.
- English label: `Prevent clients from modifying server-side settings`.
- Simplified Chinese label: `禁止客户端修改服务端设置`.
- English tooltip: `Default on. Prevents clients from modifying server-side settings; only the host can change them. When off, connected clients may request ordinary server-setting changes through native server validation. Only the host or offline server operator can change this protection.`
- Simplified Chinese tooltip: `默认开启。启用后，禁止客户端修改服务端设置，仅房主可以修改。关闭后，已连接的玩家可以通过服务器原生验证申请修改普通服务端设置。仅房主或离线服务器管理员可以修改此保护选项。`
- Rejected-change message: `Only the host can modify server-side settings.` / `仅房主可以修改服务端设置。`.
- This is a presentation/organization rule. It does not alter native AcceptClientChanges, host recognition, NeedsReload, validation, SaveChanges or dedicated-server operator behavior.

## 2. Routine HJSON development acceptance

- After a successful target Build + Reload and a visible EN/ZH content review, tModLoader-generated HJSON serialization differences are recorded as evidence, not treated as a routine local acceptance blocker.
- Preserve before/after raw hashes and a diff or archive for the affected localization files. Do not require byte-for-byte equality or repeat a strict full-file comparison for every development iteration solely because the native serializer changed quotes, indentation, ordering, comments, dotted/nested representation or singleton sections.
- Actual HJSON parse/load failure, missing or incorrect visible localization, lost placeholders/Rich Text, or a failed Build + Reload remains a blocker.
- Intentional localization content changes still require bilingual review; this rule does not silently approve semantic changes.
- The final v4.1.1 release retains the separately reviewed strict/semantic localization integrity gate. Routine nonblocking development evidence is not a final-release Strict PASS.

## 3. Joint adoption boundary

The EVS feature branch implements this addendum locally. MSL, LMC, OTC and SBM are not changed here. Promote the rule into the canonical shared Development Standard, reconcile header titles/icons and LMC policy-aware presentation, update all five DS pins/checkers, and verify identical canonical bytes during the planned joint review.

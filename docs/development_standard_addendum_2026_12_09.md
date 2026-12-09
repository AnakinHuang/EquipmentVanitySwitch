# Historical Development Standard Addendum — 2026-12-09

Status: partially promoted during the five-repository consolidation. The common server-protection label/tooltip/rejection wording from §1 and the visual, rule-badge, tooltip-status and source-footer rules from §4 are now incorporated into the shared `docs/development_standard.md` (canonical blob `c7512afa7368b482e7a30795777f15c113a28ea6`) across all five repositories. The dedicated `ServerAuthority` section layout proposed in §1 was not promoted: the shared standard retains `General` as the first section, matching the existing MSL/SBM majority; EVS source alignment is deferred to a later configuration phase. §2 remains an EVS-local HJSON workflow note and is subordinate to the shared localization-integrity and final-release requirements. This record does not authorize runtime changes.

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

## 3. Joint adoption disposition

- Promoted to the shared DS: the common server-protection label, tooltip and rejection wording from §1; all passive badge, native tooltip status-label palette and external-source footer rules from §4.
- Not promoted: a dedicated `ServerAuthority` first section. The shared DS keeps `General` first; EVS's current header layout is a known minority divergence to align in a later source phase.
- EVS-local: the routine HJSON workflow note in §2 remains scoped to EVS and cannot relax shared semantic localization integrity or the final Strict release gate.
- The five repositories now share identical DS bytes and checker pins. No source/runtime behavior change is authorized by this historical addendum.

## 4. Series status labels, rule badges and source attribution

### 4.1 Existing passive visual rule-badge standard

- Reuse the existing canonical shared Development Standard §5.2 rule-badge appearance. Do not introduce a competing badge shape, emoji, generic rounded pill or custom icon treatment.
- The accepted reference implementations are SBM `Common/Hud/RuleBadge.cs` and LMC `Common/UI/RiskMark.cs`. Both use the same passive 14x14 UI-pixel chamfered-square geometry, one-pixel dark outline `#0C121D`, and pale exclamation symbol `#FFEBEB`; the badge has no independent hitbox, animation or texture allocation.
- Preserve the established state treatment: rejected uses the red fill `#B94848`; accepted/corrected rule marks use the owning provider's established accent. Independent states remain independent; when both rejection and correction are present, draw red first and orange/secondary below it with a 2px gap. Do not reinterpret these rule marks as generic gameplay status, debuff or prediction indicators.
- This 14x14 icon badge is for compact UI surfaces that already display rule/risk marks. Native item tooltips remain native text; do not attempt to inject a 14x14 UIElement into a TooltipLine.

### 4.2 Native tooltip status labels

- Status labels in native tooltips use supported Terraria rich-text color tags and a standalone localized fullwidth-bracket label: `[c/RRGGBB:［localized status］]`. Keep the fullwidth brackets inside the color tag; do not use ASCII square brackets inside the tag, because the native color-tag parser uses ASCII `]` as its terminator.
- Keep each status label on its own line. Preserve native tooltip drawing, complete supported Rich Text, original item/provider descriptions and normal wrapping. Do not create a custom tooltip renderer or invoke arbitrary third-party tag handlers.
- The following semantic text colors are the collection-wide status palette. They apply to tooltip status labels only and do not replace per-Mod theme accents, the accepted 14x14 rule-badge fills, native config row colors or the collection gold:
  - Success / confirmed effective: `#7DDC9B`.
  - Neutral / disabled, unavailable or externally owned: `#AAAAAA`.
  - Warning / not effective, unresolved or normally suppressed: `#F0A66E`.
  - Error / actual execution failure or invalid runtime state: `#FF6E6E`.
  - Source attribution: collection gold `#E3C989`.
- A success label requires observed completion or confirmed applicability, not merely an enabled setting, accepted request or registered API. Normal exclusions, category switches, finite limits and other expected policy outcomes are not runtime errors. Reserve error for an actual failure or corrupted/unavailable execution state. External ownership is neutral unless the provider reports a real error.
- Keep each provider's state vocabulary localized and truthful. EVS uses its approved accessory-slot states; SBM uses its approved rule states. API request mode and actual effective mode remain distinct; if a request falls back, show the effective mode. A missing/unregistered API must not be presented as a successful API state.

### 4.3 External-source footer

- Follow canonical shared Development Standard §5.2 and the accepted LMC reference `Common/UI/ConfigLocalization.cs::OwnerFooter`: aggregators append an optional source footer at the very bottom, after provider content and warnings. Use the localized gold label `Source Mod` / `所属模组`, followed by the provider's complete canonical bilingual `Mod.DisplayName` with its supported original Rich Text colors.
- Do not recolor the provider's entire display name, shorten it to an internal Mod.Name, duplicate the provider title, or place the footer above the content. Providers do not append a self-source footer to their own UI.
- `ShowSourceMod` is client-local, defaults on, belongs under Appearance and is read at hover time. Turning it off hides only the optional source footer; it must not hide status labels, warnings, descriptions, scope or identity required for operation.
- Apply the same footer composition to every eligible EVS aggregated source tooltip (accessory and vanity armor set). The footer format and placement must match other collection aggregators.


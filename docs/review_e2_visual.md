# EVS Individual Review E.2 — presentation alignment

Base ce994724ed4750b6e20fad1d6d22f8a918f262e9. Canonical DS 3c607d630646b8a0c0f1929ae69d2d3446e83ad3; reference SBM 8a8466ae751a8ee901888a55a357fcf442fb28af. Approved E.1 and updated collection decisions.

- Move the existing local default-on ShowSourceMod after ShowStatusBuff under StatusDisplay; no saved key, scope or footer behavior change.
- Extra Mod equipment callbacks: native risk row #742E35, label #FF9696 and first standalone #FF6E6E warning; no authority, callback admission or execution changes.
- Native ModBuff.ModifyBuffText remains sole EVS hover provider with the same content whether SBM is present or not. Preserve legacy Panel Mode, optional SBM source attribution, existing row publication only while panel open and independent fallback. No special provider API or drawing override.
- Read-only HUD: existing max 480x520, native scrollbar, 34px gold section, 54px two-band rows, 1.0 text, six-tick refresh, drag/lock/reset and layout unchanged. Row tooltip uses owner accent for ordinary values, no self footer.
- Welcome retains 30-tick native lifecycle, gold greeting and gray actual version, EVS accent actions; actual keyboard bindings only (controller unsupported). Unbound keys omitted. Bilingual text and semantic line breaks aligned.
- Status asset remains temporary Ironskin until the collection asset pass supplies approved icon_small.png (30x30) and identical Common/Status/EquipmentStatusBuff.png. Then remove Texture override and verify byte equality; no fabricated asset in E.2.
- Debug automatic chat, actual suspension/error semantics, callback/runtime review and final HUD behavior remain E.3/E.4 subjects. No runtime acceptance or freeze is asserted.

The scoped checker is updated; target tML build, visual verification, SBM integration and full native HJSON canonicalization are pending joint acceptance.

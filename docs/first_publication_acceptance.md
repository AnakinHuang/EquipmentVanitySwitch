# EVS v4.1.1 first publication acceptance

Status: RC and final maintainer acceptance complete; first Workshop upload pending. This is the initial upload stage, not a claim that a Workshop item or GitHub Release exists.

- Accepted runtime source: d6719543731a7bb0ed30048638452e936bd4abff
- Accepted Round 2 package SHA256: 2925df84499bb1ee3baa1c51cbbead4d86db5904c77e5282754b15e252fa9fa1
- Target tModLoader: 2026.10.3.1
- Joint automated acceptance: 1839/1839, EVS 418/418; two builds per mod, Strict localization 10/10.
- Final maintainer sign-off: [joint acceptance record](https://github.com/AnakinHuang/SummonBuffManager/blob/10cf36cd87b9bdaa17563d5ce9c35e32fbb51032/docs/final_maintainer_acceptance_v4.1.1_20261211.md). Dedicated Server and scoped EVS A/B passed by maintainer attestation. The reported aggregate damage bonus matched ATS in a complex multi-mod loadout. Individual unreported values are not invented or inferred as separate measured cases. This scoped acceptance resolves the prior historical E.4 release block for this community release, without asserting universal parity. The original A/B protocol remains intact.

The publication-stage changes are limited to root Markdown and docs/ files excluded by buildIgnore. No packaged inputs change, including changelog.txt, whose historical preparation wording is retained intentionally in the accepted binary. Use the exact accepted Round 2 package; do not rebuild only to change cosmetic wording. The original RC ref and checker keep their original historical semantics.

For the first upload, execute the full structural checker with --prepublication-package pointing to the exact accepted EquipmentVanitySwitch.tmod. It verifies the pinned acceptance record and actual package bytes in addition to all existing structural checks. --final remains blocked until the actual Workshop ID is obtained, publication metadata is reconciled and verified. No invented ID, dependency or universal compatibility claim. After the upload, record the actual Workshop item and check published installation before the next stage.

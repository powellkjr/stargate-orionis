# Shared personnel presentation

October29 first-pass authoring adds a `presentation` label per Unit and an
`assignmentPolicy` reference to `personnel-profile-policy.json`. The user's
reserved female traits are face soft/oval and hair bun/braid/tied. Existing
portraits with any reserved trait are assigned female presentation; other
profiles are assigned male presentation for this pass (41/13). Six female
facial-hair mismatches were removed; face/hair geometry choices and colors
were retained. This label has no competency/gameplay meaning. The simulator's
Randomize action respects the selected Unit's label and the authored reserved
style lists. Name assignments live in `personnel-names.json`;3D default head
bindings and explicit tool preloads match the same labels. Missing3D hairstyles
are not inferred from these2D recipe keys.

`personnel-presentation.json` stores a record by stable staffing Unit ID for all 54 personnel. Each record has `favorite` and `portrait: { renderer, appearance }`. Appearance contains editable parts and colors for the current portrait simulator bust renderer; it has no competency meaning. Initial combinations are deterministic, normal-range human variations generated from the stable Unit IDs, with profession collar colors.

Staffing and Offworld use `shared/js/personnel-panel.mjs` and the same stylesheet. The roster builder attaches the shared presentation record; Offworld copies its appearance into the mission unit for map tokens and party portraits. It no longer synthesizes portraits from the old six-person fixture.

Favorite checkboxes persist overrides by Unit ID in browser localStorage under `sgc-personnel-presentation-v1`. Favorites sort first in both demos, with each demo retaining its ordinary secondary order. This is same-origin browser persistence, not a write back to the repository JSON or synchronization across devices. Authored defaults remain false.

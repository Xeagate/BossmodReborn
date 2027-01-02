# Castrum Abania native Sparking Current (candidate)
Formal Xaiver BMR .3922 source 228104699d7b1da56619a4af7b583259e62d87ae, original BMR c23f880ecfc64e4f26f2a5d5374346d25973bae9. Four pertinent original files compared exactly after CRLF normalization. D052 source SHA256 1b62fa914537883fbe3e53727b518247afa652b152ea357abfba0873ee17a0fd.

AEAssist upstream 1.8.9 compare 07a65a72bf2d05fcb83f7320e754e53b645581cc...1de03fee51d55000e0787a89e1f1f484eff9e306. Native marker 33467 targets a player, resolve 33466 is a 20y x 6y line, verified via game Action sheet. Original BMR already has correct shape and marker timing, so preserve both, along with actual hit clear semantics.

Old actual SparkingCurrent adds a null target via suppression operator, duplicates identical actor-pair markers, and has no actor death/destroy callbacks; generic bait state can then retain invalid references or dead-target hazards. Only the component's own lifecycle is changed: known alive actor target and source, idempotent marker within one native event phase, and exact actor instance removal on death/destroy. Other target pairs and resolve behavior remain unchanged; no shared bait or AI movement/retarget/interact code changes.

Local source-linked event fixture 20/20 new, 6/20 exact old. Replay uses actual component and actor callbacks with mock world; no actual game validation claimed.

No Whorleater geometry change: native Darkness 1875 CT3, 6y, 1s cast is enumerated but cone angle not independently proven; AE 18y slide model conflicts with original 25y pre-rotation model, no independent trace adjudicates. No Holminster flow or avoidance change; existing native boss modules already represent their mechanics. No turret forced interact/duty-action or permission change imported from AE.

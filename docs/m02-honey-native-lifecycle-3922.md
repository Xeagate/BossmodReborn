# M02N/M02S native Honey heartbeat audit (candidate)

Formal Xaiver BMR 7.5.8.3921: a591b6666c82886e4328358a9bbe000a7ff22b14. Original BMR current main: c23f880ecfc64e4f26f2a5d5374346d25973bae9. All five pertinent original encounter files were compared and match the fork after normalizing line endings.

Independent comparison: AEAssist official duty pack update commit 07a65a72bf2d05fcb83f7320e754e53b645581cc, compare d7a3709...07a65a72. The original BMR already recognizes native PlayActionTimeline 4563 (0x11D3), Sweetheart OID 0x422C in Normal, 0x422F in Savage, and exact consumed effects 37244/37285 respectively. Existing capsule 1y radius / 3y length, geometry, activation triggers, and AI hint timing remain unchanged.

The exact old list permits multiple entries for the same native actor; a consumed event removes only a single object reference. Duplicate timeline events therefore leave a phantom hazard, and delayed repeat activation can resurrect an already consumed orb. The independent fix tracks exact instance identity; same-ID activation updates the observed actor without duplication, consumed identity survives repeated timeline receipts until destruction, and foreign OID/action/zero-ID events cannot consume. Only the observed current actor list changes, not movement authorization or hazard geometry.

Normal Fracture 37240 existing 4y single-soak tower checks status 3918 (2 hearts) and 3919 (3 hearts), but not 3920 Fatal Attraction. Original native enum identifies 3920 as a 6-second stun at 3 hearts. The current game sheet row 3920 independently identifies Fatal Attraction (Honey B. Lovely): https://v2.xivapi.com/api/sheet/Status/3920?fields=Name,Description . Add only this exact status to the existing exclusion; no AE priority re-ranking or new strategy.

P1N audited with no change: existing Shining Cells arena transition, boss status2195 and Aetherchain explosion, and Intemperance event/cast logic are implemented. AE map-effect fire/ice values contradict BMR's mapping; no independent native log confirms the correction. Seam half-width likewise not altered from inference. No geometry or future hazards ported.

Offline source-linked event fixtures compile actual shared Sweethearts and actual Fracture, with native input mocks; no actual gameplay or movement validation claimed.

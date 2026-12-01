# Finish the queue, then push the artwork

Latest owner scope, 2026-12-01: exactly one returned picture per requested hero portrait/hair job, exact job prompt and listed attachments, no retries or image edits. All 32 requested jobs are now attempted/saved. Current queue: 206 needs-review, zero pending or blocked. Publish only codex/character-art-v2; never push master. The older three-attempt and blocked-template instructions below are historical.

Final verification and unresolved portrait-parts--hair-braid-female square-redo inspection are recorded in HERO-HAIR-CHECKPOINT.md. The selected landscape sheet is preserved. The local publisher now checks existing publication changes from the merge base with current master, because master advanced independently; only the publication branch receives a push. Text checks allow Git's CRLF/LF normalization; PNG checks remain byte exact.

Owner authorization, 30 November 2026: "continue then push when finished". This is the fresh push request required by the original brief. It applies to the current sequential character-art queue. Preserve the other owner override: Valencia uses empty-handed magic, with no carried or dropped weapons.

## Continue generating

Follow START-HERE.md and current jobs.json, one character per fresh chat. Carry this publication instruction into every handoff. Process todo jobs in priority/file order, skip blocked jobs, preserve completed and needs-review outputs, and stop each job after three attempts. Keep failures marked needs-review. Do not describe those source sheets as technically accepted or runtime-integrated.

Do not push between characters. Finish the currently eligible queue first. If usage ends before then, checkpoint the remaining job and attempts; say the run remains unfinished. The blocked hero-hair jobs wait for their templates and are not to be generated without them.

## Publish after no eligible pending jobs remain

The tested local publisher is `C:/Users/Owner/OneDrive/Documents/ChatGPT/LegendQuest/tmp/publish_character_art_v2.py`. It is a local operational helper, intentionally excluded from the art publication. Its default mode only reports progress:

    python tmp/publish_character_art_v2.py

When ready is true, first commit the latest selected images and all current docs/character-art-v2 Markdown/JSON instruction and checkpoint changes under calebkkiatoukaysi-ksu <calebkkiatoukaysi@ksu.edu>. Use explicit paths and preserve unrelated working changes and ZIP archives. Verify the repository job/progress JSON matches the bundle. Then run with the normal escalation needed for Git/network writes:

    python tmp/publish_character_art_v2.py --push

The publisher rechecks the recorded owner authorization, refuses pending jobs, verifies PNG hashes and the unchanged bundle/repo/committed mirrors, and constructs a clean source-art publication from the current public baseline. It publishes only the selected canonical exports under tools/source/pixel/sprites-v2/, current art instruction/checkpoint documents, and attribution in ASSETS.md. No superseded attempts, private generation history, game code, balance changes or runtime conversion are included.

Target: codex/character-art-v2 on origin. It uses the owner's author and committer identity and a normal, non-force push. Do not push codex/pixel-portraits: that local branch contains older generation history. Do not push the live queue early merely to close a chat.

After publishing, verify the remote SHA, report the branch and commit, and clearly state the needs-review and blocked counts. The source-art drafting run can finish while technical review/conversion and blocked templates remain outstanding; do not claim all art passed or that the new whole-character sheets are already in the running game.

## Verification of the publication helper

A disposable local Git fixture verified exact image bytes, clean art-only public history, owner identity, repeated-run idempotence, refusal of an unfinished queue, and preservation of the original checkout. No live repository publication was performed by that test. Test log: tmp/character-art-publication-selftest.log.

The local operational helper is excluded from publication; the two narrowly scoped verification updates above were inspected for this final continuation.

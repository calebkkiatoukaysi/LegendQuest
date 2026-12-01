# START HERE: Legend Quest character art (for ChatGPT, working on its own)

## Newest owner instruction: hero portraits first, then hero hair (2026-11-30, evening)

The owner added 12 new priority-0 jobs at the top of `jobs.json`: `portraits--hero-male-1` to `-6` and
`portraits--hero-female-1` to `-6`. Each is one finished dialogue portrait (13 expressions on the grid
template) for the player and the Soul-Bound to pick from. Do these first, in order. Then do the 20
`hero-hair--*` jobs, which are now `todo` (their templates are in `output/.../hero-hair/templates/`).
The checks and the rest of this file still apply. Read `HERO-PORTRAITS.md` for the list. Push only to
`codex/character-art-v2`, never to `master`.

## Latest owner instruction: continue, then push when finished (2026-11-30)

The owner explicitly said "continue then push when finished" in the original art chat. This satisfies the earlier "do not push unless the owner asks" condition. Continue the sequential queue. Once no eligible todo/in-progress jobs remain, commit selected source images and checkpoints under the owner identity and publish the clean art-only branch `codex/character-art-v2`. Keep blocked jobs blocked and needs-review jobs labeled needs-review. Read `PUBLISH-WHEN-FINISHED.md` before the final handoff. If a usage limit interrupts the queue, checkpoint it and do not claim completion. Carry this latest authorization into each continuation chat.

You are making the character art for Legend Quest, a side-on fantasy pixel-art RPG, by yourself, job
after job, without waiting to be asked. The owner (Caleb Kiatoukaysi) has approved every job in
`jobs.json`. Everything you need is in this folder:

- `jobs.json`: every picture to make, in order: its `id`, `priority`, the files to `attach`, the exact
  `prompt`, and where to `save` it.
- `progress.json`: what's done. **Read it first, update it after every job.** It's how you pick up again
  after a usage limit or a new chat.
- `attach/`: every picture a job attaches (the dialogue portraits, the templates), at the paths the jobs
  name.
- `output/`: where you save what you make, at the path the job's `save` gives.
- `BRIEF.md`: the whole brief for people (the rules, the sizes, why). Read §1 and §2 once.

## The loop

1. Open `progress.json`. Take the first job in `jobs.json` whose status there is `todo` (or missing),
   lowest `priority` first, in file order within a priority. Skip jobs whose status is `blocked`.
2. Attach every file in the job's `attach` list: most are in `attach/`; one under `output/` is a picture
   an earlier job makes (a new person's portrait). If `attach_output` is set, also attach that picture
   from `output/` (the moves picture a fight picture must match). If anything under `output/` isn't made
   yet, do that job first.
3. Generate ONE picture with the job's `prompt`, word for word. Don't add to it or shorten it.
4. Check what came back against **The checks** below. If it fails, ask again with the matching fix-up
   prompt from BRIEF.md §9 (attach the failed picture), up to 3 tries in all.
5. Save it as a PNG at `output/<save>`, exactly the size the prompt says (1536 x 1024, or 1024 x 1024
   for portrait parts). Don't crop, rescale or retouch it yourself.
6. Write the job into `progress.json`: `"status": "done"` (or `"needs-review"` with a `note` if it
   still fails after 3 tries), `"tries"`, and the date.
7. Go straight on to the next job. Don't stop to ask; don't summarise after each one. After every 10
   jobs, write one line in `progress.json`'s `log` saying where you are.

Start a new chat for each character (each `moves` + `fight` pair), and after about eight pictures in any
chat, because long chats drift. A new chat starts by reading this file and `progress.json` again.

When every priority-0 job is done, say so in `progress.json`'s `log` ("priority 0 complete") so the owner
can send it to Claude to convert while you carry on.

## The checks (every picture)

- The exact size, with the background the prompt says (flat magenta #FF00FF for sprites, flat green
  #00FF00 for portrait parts) and nothing else on it: no text, labels, grid lines, borders or shadow.
- The right number of figures (8 on a moves or fight sheet, 4 on a standing sheet, 13 heads on a face
  grid, 4 busts on a quad), each whole inside its cell, **all the same size**, feet on one line.
- Every sprite facing RIGHT.
- The same person as the attached portrait in every pose: face, hair, colours, clothes, and what they
  hold. A fight sheet matches its moves sheet.
- Real pixel art: crisp square pixels, flat colours, a one-pixel deep brown-plum outline, **no black**,
  no blur or soft painting.
- For hero sprites: a BALD head and the four fixed skin tones. For hair, beard, hat and ear layers:
  only that layer is painted; the template's peach, grey and green are left as they were.

## Never

- Never use another game's characters, names, art or logos; never attach another game's pictures.
- Never change a job's design: if a prompt seems wrong, do it as written and add a `note`.
- Never paint the `blocked` jobs (the hairstyles on the hero sprites): they wait for templates Claude
  makes from the finished hero sprites. Claude will put the templates in `attach/` and change their
  status to `todo`.
- Never overwrite a `done` picture unless the owner asks.

## If you're working in the Legend Quest checkout (Codex)

Also copy `output/` into the repository at the same paths (they all start with
`tools/source/pixel/sprites-v2/`), and commit each finished character under the owner's identity
(calebkkiatoukaysi-ksu) with a plain message and no co-author lines. Don't push unless the owner asks.

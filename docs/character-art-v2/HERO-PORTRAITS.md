# Hero portraits and hero hair

Two jobs for ChatGPT so the player and the Soul-Bound look right:

1. **12 hero portraits.** Finished dialogue portraits to pick from on the creation screen. They replace
   the portrait that's stacked from layers, which looks off.
2. **20 hero hair layers.** Hair for the class sprites, which are bald right now.

Everything ChatGPT needs is in `C:\Users\Owner\Downloads\LegendQuest-character-art` (the same folder as
the last batch). The jobs are already at the top of its `jobs.json`.

## What to tell ChatGPT

Start a new chat and attach or open the folder, then paste:

```text
Read START-HERE.md and progress.json in the LegendQuest-character-art folder and continue the queue.
Do the 12 hero portrait jobs first (portraits--hero-male-1 to 6, portraits--hero-female-1 to 6),
then the 20 hero-hair jobs. One picture per job, exactly the job's prompt, save each to output/ at the
job's save path, and update progress.json after every job. When finished, push to the branch
codex/character-art-v2 only. Never push to master.
```

Start a new chat every 6 to 8 pictures, because long chats drift. Each new chat starts with the same
message.

## The 12 portraits

Each one is a single 1024 x 1024 picture: the same person 13 times (neutral, smile, grin, laugh,
smirk, sad, worried, afraid, shock, angry, disgust, cold, tired) on the grid template, on flat green.

| Job | Face | Hair |
| --- | --- | --- |
| hero-male-1 | bright, friendly | tousled |
| hero-male-2 | stern | cropped |
| hero-male-3 | gentle | long |
| hero-male-4 | freckled | tied back |
| hero-male-5 | scarred | braided |
| hero-male-6 | lashed | tousled |
| hero-female-1 | bright, friendly | long |
| hero-female-2 | gentle | braided |
| hero-female-3 | lashed | tied back |
| hero-female-4 | freckled | tousled |
| hero-female-5 | stern | cropped |
| hero-female-6 | scarred | long |

All of them wear the same plain clothes (cream linen shirt, brown leather jerkin) so they fit any
class. Skin is painted in four fixed tones, hair in greys, and eyes blue, so the game can recolor skin,
hair and eyes to what the player picks. The full prompts are in `jobs.json` and in section 7.5 of
`docs/characters-for-ChatGPT.md`.

## What to check

- 1024 x 1024, flat green background, no grid lines or text.
- 13 heads in the template's spots, same person in every one, last 3 cells empty.
- Hair is grey (not colored), skin is the four peach/brown tones, eyes are blue.
- Pixel art like the cast's portraits: crisp pixels, no black outlines.

## When they're done

Pull ChatGPT's branch and ask Claude to bring them in. `tools/pixel/cut_character.py` converts the
portraits and hair, and the creation screen needs a small change to offer the 12 portraits instead
of the layered one.

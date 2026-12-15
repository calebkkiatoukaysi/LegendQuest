# Classes

How classes work after this change: a mix of Baldur's Gate 3 and AdventureQuest Worlds. Under the hood it's still 5e, as now: ability scores, d20 rolls against AC, saving throws, advantage, and proficiency. On top of that sits AQW's class system. You collect classes from trainers and from people you help, equip one at a time, and each class ranks up from 1 to 10 as you fight with it, unlocking its skills as it goes.

The class *names and kits here are LegendQuest's own*. The AQW wiki was the reference for how a class roster is shaped (base classes from a trainer, advanced ones from quests, people and merchants; ranks; a handful of skills and two passives). No AQW class, name or skill is copied.

Combat rules the skills rely on (reach, areas, Focus, the bar) are in `11-combat.md`. Notation for the trainer scenes is as in `04-script-prologue-act1.md`.

---

## 1. The rules

### 1.1 Level and class are separate

| | Belongs to | What it gives |
| --- | --- | --- |
| **Level** (1 to 12 by the end of Act 3) | The character | Hit points, proficiency bonus, ability score increases at 4, 8 and 12, and the skill dice tiers (§1.5). Earned by experience, as now |
| **Class** | The character, one equipped at a time | The auto attack, four skills, two passives, which armour and weapons they're trained in, and a hit point modifier. Each class has its own **rank**, 1 to 10 |

Your creation-screen class is your first class, at rank 1. {sb}'s is theirs. Each companion joins with their own class (Sera a Wildcaller, Mira a Lightbearer, Kael a Shadowstep, Brannock a Warden, Valencia a Hemomancer) already at the rank in §6.

### 1.2 Switching

Anyone can switch to any class they know, any time outside a fight, from the **Classes** tab on the character sheet (Tab or C). Nothing is lost: ranks stay with the class. Switching to a class whose armour you're wearing but aren't trained in gives the 5e penalties (disadvantage on Strength and Dexterity attacks and checks), and the tab warns you before you confirm.

### 1.3 Ranks

The equipped class earns **class points** (CP) from every fight it's equipped for, and from some quests. Classes not equipped earn nothing, as in AQW.

| Rank | CP total | Unlocks |
| --- | --- | --- |
| 1 | 0 | Auto attack and Skill 1 |
| 2 | 40 | Skill 2 |
| 3 | 120 | Skill 3 |
| 4 | 240 | Passive 1 |
| 5 | 400 | Ultimate |
| 6 | 600 | +1 to hit with the class's skills |
| 7 | 850 | +5 Focus at the start of each turn |
| 8 | 1,150 | +1 to the class's save DCs |
| 9 | 1,500 | +10% to the class's healing and damage |
| 10 | 2,000 | Passive 2 |

| Source | CP |
| --- | --- |
| A random fight | 15 |
| The tutorial at sea | 40 (exactly rank 2, so you come ashore with your second skill) |
| A story fight | 35 |
| A boss | 80 |
| A class trial (§4) | 60 |
| Some quests (the scripts say `cp +n`) | as written |

That puts a class equipped for most of an act at rank 7 to 10 by its end, and a class picked up late at rank 3 to 5 within a chapter. Ranks 1 to 5 come quickly on purpose: the skills are the fun, and a new class should feel complete within an evening.

### 1.4 Hit points

Hit points come from level and Constitution, not class: 10 + Con at level 1, then 7 + Con a level. The class adds a modifier on top:

| Modifier | Classes |
| --- | --- |
| +20% | Warden, Ironvein Bulwark, Watchblade |
| +10% | Swordhand, Gilded Knight, Ashwalker, Deckhand, Crownsworn, Wayfarer |
| 0 | Everyone else |
| −10% | Guild Battlemage, Glasswright, Hemomancer |

### 1.5 Skill dice

A skill's dice go up with *level*, not rank: one more die at level 5, and another at 9. Skills written `2d6⁺` follow this (2d6, 3d6 at 5, 4d6 at 9). Skills without the mark don't.

### 1.6 What a skill line means

Each class table lists: the rank it unlocks at; the kind (**A** action, **B** bonus action, **R** reaction, **P** passive); Focus cost; cooldown (**CD**); the target; and the effect. "1/fight" means once per fight.

Combat is real time (`11-combat.md`). The tables below were written for turns, and `11-combat.md` §4.2 to §4.3 say how each column reads now: **A** is on the global cooldown and **B** off it, **R** is armed and fires on its trigger, a turn is 3 seconds, CD 1 to 4 are 3, 6, 9 and 12 seconds, 1/fight is a 45 s cooldown, and the row shapes become areas around the target. Each class also has its way of filling Focus (`11-combat.md` §4.1). The numbers the simulator settled on are in the section **Tuned numbers** at the end of this file, which wins where it differs from a table.

---

## 2. The base classes

These are the eight the game already has, under the same story names (the SRD name is still the code id). Master Imra Vell teaches all of them at the Proving Hall in Questeria (§4.1), so anyone can learn any of them from Act 1 on.

### 2.1 Swordhand (`fighter`)

Front-line damage. Any armour, any weapon, shields.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Strike | A | — | — | 1 foe, front | Weapon dice + Str. +10 Focus |
| 1 | Cleave | A | 20 | 2 | foe + neighbours, front | Weapon dice to each |
| 2 | Second Wind | B | 20 | 4 | self | Heal 1d10 + level |
| 3 | Riposte | B | 20 | 3 | self | Until your next turn, a melee attack that misses you is answered with a Strike |
| 4 | Fighting Style | P | | | | +2 to hit with melee |
| 5 | Action Surge | B | 60 | 1/fight | self | Take another action this turn |
| 10 | Indomitable | P | | | | Once a fight, reroll a failed save |

### 2.2 Shadowstep (`rogue`)

Single-target damage, reaches the back row. Light armour; finesse and light weapons, hand crossbows.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Strike | A | — | — | 1 foe, front | Weapon dice + Dex. **Sneak Attack**: +1d6⁺ if the target has been hit by an ally this round, or is Marked or Prone. +10 Focus |
| 1 | Backstab | A | 20 | 1 | 1 foe, any row | Weapon dice + Dex, with Sneak Attack |
| 2 | Smoke Step | B | 20 | 3 | self | Shift for free; attacks against you have disadvantage until your next turn |
| 3 | Poisoned Edge | B | 20 | 3 | self | Your next hit Poisons (1d4 a turn for 3 turns; disadvantage on attacks) |
| 4 | Cunning | P | | | | +3 initiative; Shift is a bonus action instead of using your one free Shift |
| 5 | Shadow Dance | A | 60 | 1/fight | 3 random foes | A Backstab on each, each with Sneak Attack |
| 10 | Evasion | P | | | | Area skills do half to you, none on a passed save; a fifth less from everything |

### 2.3 Lightbearer (`cleric`)

Healer. Medium armour, shields, simple weapons.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Sacred Flame | A | — | — | 1 foe | Dex save or 1d8⁺ radiant. +10 Focus |
| 1 | Cure Wounds | A | 25 | 1 | 1 ally | Heal 1d8⁺ + Wis. Gets a Downed ally up |
| 2 | Bless | B | 25 | 4 | 3 allies | +1d4 to attacks and saves for 3 turns |
| 3 | Guiding Bolt | A | 30 | 2 | 1 foe | 4d6 radiant; the next attack on it has advantage |
| 4 | Disciple of Life | P | | | | Your heals heal 3 more |
| 5 | Dawnlight | A | 60 | 1/fight | all foes, all allies | Foes: 3d10 radiant, Con save for half (undead save with disadvantage). Allies: heal 2d6 |
| 10 | Blessed Healer | P | | | | When you heal someone else, you heal 1d6 |

### 2.4 Arcanist (`wizard`)

Area damage. No armour; staffs and daggers.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Fire Bolt | A | — | — | 1 foe | 1d10⁺ fire. +10 Focus |
| 1 | Magic Missile | A | 25 | 1 | up to 3 foes | Three darts of 1d4 + 1 force; they always hit |
| 2 | Burning Hands | A | 30 | 2 | 1 row | 3d6 fire, Dex save for half |
| 3 | Shield | R | 20 | 2 | self | +5 AC against one attack, and until your next turn |
| 4 | Arcane Recovery | P | | | | +10 Focus at the start of each turn |
| 5 | Fireball | A | 70 | 1/fight | all foes | 8d6 fire, Dex save for half |
| 10 | Empowered | P | | | | Once a turn, add Int to one damage roll |

### 2.5 Warden (`paladin`)

Tank and burst. Heavy armour, shields, martial weapons.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Strike | A | — | — | 1 foe, front | Weapon dice + Str. +10 Focus |
| 1 | Divine Smite | B | 25 | 1 | after a hit | +2d8 radiant (+1d8 more against undead and fiends) |
| 2 | Lay on Hands | A | 20 | — | 1 ally | Heal from a pool of 5 × level a fight. Can cure Poison |
| 3 | Raise Shield | B | 20 | 3 | self | +2 AC and every foe's next single-target attack must target you |
| 4 | Aura of Protection | P | | | | Allies in your row add your Cha to saves |
| 5 | Unbroken Oath | A | 60 | 1/fight | all allies | Temporary hit points 2d10 + level; immune to Frightened and Charmed for 3 turns |
| 10 | Radiant Strikes | P | | | | Melee hits do +1d8 radiant |

### 2.6 Wildcaller (`druid`)

Control and healing. Light and medium non-metal armour, shields of wood, simple weapons.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Thorn Whip | A | — | — | 1 foe, any row | 1d6⁺ piercing; a back-row foe is pulled to the front. +10 Focus |
| 1 | Entangle | A | 30 | 3 | 1 row | Str save or Restrained 2 turns |
| 2 | Healing Word | B | 20 | 1 | 1 ally | Heal 1d4⁺ + Wis. Gets a Downed ally up |
| 3 | Moonbeam | A | 30 | 3 | a column | 2d10 radiant now and at the start of each of its turns, 3 turns (concentration) |
| 4 | Natural Recovery | P | | | | After a fight, the party heals 10% |
| 5 | Wild Shape: Bear | A | 60 | 1/fight | self | A bear for 4 turns: temporary hit points 3 × level + 10, Claws 2d6⁺, Maul hits foe + neighbours |
| 10 | Nature's Ward | P | | | | Immune to Poisoned |

### 2.7 Hexblade (`warlock`)

Ranged damage and curses. Light armour, simple weapons.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Eldritch Blast | A | — | — | 1 foe | 1d10 force; a second beam at level 5, a third at 9. +10 Focus |
| 1 | Hex | B | 20 | — | 1 foe | Your hits on it do +1d6 necrotic (concentration) |
| 2 | Hellish Rebuke | R | 25 | 2 | who hit you | 2d10 fire, Dex save for half |
| 3 | Armour of Shadows | B | 20 | 4 | self | Temporary hit points 1d8 + level + Cha |
| 4 | Agonising Blast | P | | | | Add Cha to Eldritch Blast's damage |
| 5 | Void Maw | A | 60 | 1/fight | all foes | Blinded 2 turns and 2d6 cold at the start of each of their turns |
| 10 | Devil's Sight | P | | | | Ignore Blinded and darkness |

### 2.8 Skald (`bard`)

Support. Light armour, simple weapons, rapiers.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Vicious Mockery | A | — | — | 1 foe | Wis save or 1d4⁺ psychic and disadvantage on its next attack. +10 Focus |
| 1 | Inspiration | B | 20 | 1 | 1 ally | +1d6 to their next attack, save or check |
| 2 | Healing Word | B | 20 | 1 | 1 ally | Heal 1d4⁺ + Cha. Gets a Downed ally up |
| 3 | Thunderwave | A | 30 | 2 | front row | 2d8 thunder, Con save for half; a failed save pushes them to the back row |
| 4 | Song of Rest | P | | | | After a fight, everyone heals your level; +1 to every check you're not trained in |
| 5 | Battle Hymn | A | 60 | 1/fight | all allies | +1d6 to hit and damage for 3 turns |
| 10 | Countercharm | P | | | | Allies have advantage on saves against Frightened and Charmed |

---

## 3. The advanced classes

Sixteen classes from people and trainers across the story, and one after it. Each is tied to who teaches it: their skills are what that person would know. They're rarely stronger than a base class at the same rank, but they do things the base classes can't.

### 3.1 Act 1

#### Watchblade (`watchblade`) · Captain Hale · the Watch House, Questeria

Defender and controller. Medium armour, shields, swords, cudgels.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Cudgel Blow | A | — | — | 1 foe, front | Weapon dice + Str; a hit on a foe already hit this round knocks it Prone. +10 Focus |
| 1 | Hold the Line | B | 20 | 3 | self | Taunt the front row for 1 turn; +2 AC |
| 2 | Arrest | A | 25 | 3 | 1 foe, front | Str save or Restrained 2 turns. In a brawl or nonlethal fight it takes the foe out at a quarter health |
| 3 | Whistle for the Watch | B | 30 | 1/fight | — | A Watchman joins your side for the fight (an ally, `11-combat.md` §4) |
| 4 | Twenty Years on the Beat | P | | | | +2 to saves; advantage on Insight checks in conversations |
| 5 | Shield Wall | A | 60 | 1/fight | your rows | Everyone on your side takes half damage until your next turn |
| 10 | Keeper of the Peace | P | | | | Foes you've Restrained or knocked Prone take +1d6 from your allies |

#### Netcaster (`netcaster`) · Old Tomas · Saltwind Docks

Support and control from the back row. Light armour, spears, nets, hooks.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Gaff | A | — | — | 1 foe, any row | 1d6⁺ piercing. +10 Focus |
| 1 | Cast the Net | A | 25 | 3 | 1 row | Dex save or Restrained 2 turns |
| 2 | Mend | B | 20 | 1 | 1 ally | Heal 1d6⁺ + Wis; ends Restrained |
| 3 | Haul In | A | 25 | 2 | 1 foe, back row | Pull it to the front row, Prone |
| 4 | Weather Eye | P | | | | +2 initiative for the whole party |
| 5 | High Tide | A | 60 | 1/fight | all foes | 3d8 cold, Str save or Prone; the party's next attacks have advantage |
| 10 | Knots Hold | P | | | | Your Restrained lasts a turn longer |

#### Deckhand (`deckhand`) · Captain Odelle · the *Gull's Wager*, Saltwind Docks

Skirmisher. Light armour, cutlasses, hooks, pistols (a one-shot handgun with 1d10 piercing).

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Cutlass | A | — | — | 1 foe, front | Weapon dice + Dex. +10 Focus |
| 1 | Belaying Pin | B | 20 | 3 | 1 foe, front | Con save or Stunned 1 turn |
| 2 | Rum Ration | B | 20 | 3 | 1 ally | Heal 2d4⁺ and +1d4 to their next attack |
| 3 | Swing Across | A | 30 | 2 | 1 foe, any row | Weapon dice + 1d6, then swap places with an ally |
| 4 | Sea Legs | P | | | | Immune to Prone; +1 AC |
| 5 | Broadside | A | 60 | 1/fight | all foes | The *Gull's Wager* fires from off-screen: 4d10 fire, Dex save for half. Outdoors only; indoors it's Grapeshot, 3d8 to the front row |
| 10 | Captain's Share | P | | | | +20% gold from fights |

#### Lodge Ranger (`lodge-ranger`) · Ranger Tamsin · the Rangers' Lodge, the Mirewood

Ranged damage with a hawk. Light and medium armour, bows, short swords.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Shot | A | — | — | 1 foe | Weapon dice + Dex. +10 Focus |
| 1 | Hunter's Mark | B | 20 | — | 1 foe | Marked: your hits do +1d6 (concentration) |
| 2 | Hawk Strike | B | 20 | 2 | 1 foe, any row | Your hawk: 1d6⁺, and the target can't take reactions |
| 3 | Volley | A | 30 | 3 | 1 row | Weapon dice to each, Dex save for half |
| 4 | Count the Ground | P | | | | Can't be ambushed: the party always acts first in an ambush |
| 5 | Rain of Arrows | A | 60 | 1/fight | all foes | 4d8 piercing, Dex save for half; Marked foes take it twice |
| 10 | Old Growth | P | | | | +2 to hit Marked foes |

#### Guild Battlemage (`battlemage`) · Archmage Thessaly · the Arcanum Spire

Battlefield caster. Light armour, staffs.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Force Bolt | A | — | — | 1 foe | 1d8⁺ force, pushes a front-row foe to the back. +10 Focus |
| 1 | Ward | B | 20 | 2 | 1 ally | Temporary hit points 1d10 + Int + level |
| 2 | Counterspell | R | 30 | 3 | a foe's spell | It fails |
| 3 | Chain Lightning | A | 35 | 3 | foe + 2 more | 3d8 lightning to the first, half to the others |
| 4 | Spire Training | P | | | | Concentration can't be broken by damage |
| 5 | Spire Lance | A | 70 | 1/fight | a column | 10d6 force; ignores resistance |
| 10 | Archmage's Patience | P | | | | Your first skill each fight costs no Focus |

#### Ashwalker (`ashwalker`) · Brenna · Ashfall, Doomward

Bruiser who fights in ash. Medium armour, greatswords and axes.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Ember Edge | A | — | — | 1 foe, front | Weapon dice + Str + 1d4 fire. +10 Focus |
| 1 | Ash Cloud | B | 25 | 3 | front row of foes | Blinded 1 turn, Con save ends it |
| 2 | Endure | B | 20 | 3 | self | Resistance to all damage until your next turn |
| 3 | Burn the Fields | A | 30 | 3 | 1 row | 2d6 fire now and 1d6 at the start of each of their turns, 3 turns |
| 4 | Doomward Born | P | | | | Resistance to fire; advantage on saves against Hollowing and necrotic |
| 5 | Last Harvest | A | 60 | 1/fight | foe + neighbours | Weapon dice × 3 + 3d6 fire; heal half the damage you do |
| 10 | Nothing Left to Lose | P | | | | Below half health, +2 to hit and +1d6 damage |

#### Ironvein Bulwark (`bulwark`) · Brannock · taught at camp

The best defender in the game. Heavy armour, shields, hammers and axes.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Shield Bash | A | — | — | 1 foe, front | 1d6⁺ + Str and push to the back row. +10 Focus |
| 1 | Cover | R | 15 | 1 | 1 ally | Take a hit meant for them |
| 2 | Hold | B | 25 | 3 | your back row | Foes can't target your back row until your next turn |
| 3 | Stone Skin | B | 25 | 4 | self | Resistance to slashing, piercing and bludgeoning, 2 turns |
| 4 | Forty-One Names | P | | | | +1 AC for each ally who has gone Downed this fight, up to +3 |
| 5 | Nobody Left Behind | A | 60 | 1/fight | all allies | Every Downed ally gets up on a quarter health; you take Cover for all of them until your next turn |
| 10 | Staying Behind | P | | | | Once a fight, drop to 1 hit point instead of 0 |

#### Ember Mender (`ember-mender`) · Mira · taught at camp

Healer who cauterises. Light armour, staffs, censers.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Cinder | A | — | — | 1 foe | 1d8⁺ fire. +10 Focus |
| 1 | Cauterise | A | 25 | 1 | 1 ally | Heal 2d6⁺ + Int; ends Bleeding and Poisoned. Gets a Downed ally up |
| 2 | Read the Wound | B | 15 | 2 | 1 foe | See its resistances and next action; your party has +2 to hit it this round |
| 3 | Warm Hands | B | 25 | 3 | your row | Heal 1d8 + Int each |
| 4 | Index of Remedies | P | | | | Potions you use heal 50% more |
| 5 | Rekindle | A | 60 | 1/fight | all allies | Heal 4d8 each and +2 to hit for 2 turns |
| 10 | Notes in the Margin | P | | | | Your heals on someone below a quarter health are doubled |

#### Lanerunner (`lanerunner`) · Kael · taught at camp

Thief. Light armour, daggers, twin blades.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Twin Cuts | A | — | — | 1 foe, front | Two hits of weapon dice; Sneak Attack (as the Shadowstep's) on one. +10 Focus |
| 1 | Pick Pocket | B | 15 | 1/foe | 1 foe, front | Take gold (a fifth of the foe's loot) or a potion it carries |
| 2 | Rooftops | B | 20 | 2 | self | Move to any row; the next attack against you misses |
| 3 | Low Blow | A | 25 | 2 | 1 foe, any row | Weapon dice + 2d6; Con save or it loses its bonus action |
| 4 | Lane Rules | P | | | | Advantage on attacks against foes who attacked an ally last turn |
| 5 | Everyone's Pocket | A | 60 | 1/fight | all foes | Pick Pocket every foe, then a Twin Cuts on the richest |
| 10 | Name on the Door | P | | | | +1 to every roll for each ally still standing |

#### Wayfarer (`wayfarer`) · Pedlar Mags · on the road (random encounter)

Jack of all trades. Light armour, any simple weapon.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Walking Stick | A | — | — | 1 foe, front | 1d6⁺ + Str or Dex. +10 Focus |
| 1 | Throw Anything | A | 15 | 1 | 1 foe | Throw an item from the bag for its effect, at double strength |
| 2 | Duchess Kicks | B | 25 | 3 | 1 foe, front | 2d6 bludgeoning, push to the back row. (She's off-screen, but she's very much involved) |
| 3 | Rummage | B | 20 | 3 | self | Draw a random potion |
| 4 | Haggle | P | | | | Shops are a fifth cheaper |
| 5 | Lucky Stone | A | 60 | 1/fight | all allies | Each ally's next roll is a natural 20 |
| 10 | Seen It All | P | | | | +2 to every save; a quarter less damage from everything |

### 3.2 Act 2

#### Gilded Knight (`gilded-knight`) · Sir Corwin (or Davin in Act 3) · the Gilded Chapterhouse

Sun paladin. Heavy armour, shields, longswords.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Morning Strike | A | — | — | 1 foe, front | Weapon dice + Str + 1d4 radiant. +10 Focus |
| 1 | Sunburst | B | 25 | 2 | 1 foe | 2d8⁺ radiant; vampires and undead are Blinded 1 turn |
| 2 | Vigil | B | 20 | 3 | 1 ally | They gain your AC bonus from your shield until your next turn |
| 3 | Call the Order | B | 35 | 1/fight | — | A Gilded knight joins your side for the fight |
| 4 | Where the Dark Gathers | P | | | | +2 to hit and +1d6 against undead and vampires |
| 5 | Gilded Dawn | A | 60 | 1/fight | all foes | 6d8 radiant, Con save for half; vampires take it with disadvantage and can't heal for 2 turns |
| 10 | Sorry Somewhere Useful | P | | | | Your heals and shields on others are 25% stronger |

#### Hemomancer (`hemomancer`) · Valencia · taught at camp

Blood mage. Light armour, daggers. Some skills cost hit points as well as Focus.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Blood Lash | A | — | — | 1 foe, any row | 1d10⁺ necrotic; heal 2. +10 Focus |
| 1 | Drain | A | 25 | 2 | 1 foe | 2d8⁺ necrotic; heal what you deal |
| 2 | Blood Shield | B | 20 + 5 HP | 3 | 1 ally | Temporary hit points 2d8 + level |
| 3 | Given Freely | B | 10 HP | 3 | 1 ally | Heal them 2d10 + Cha. (You can't drop yourself below 1) |
| 4 | The Old Enemy | P | | | | In daylight (outdoors, before `eclipse-stage` 3), −2 to hit; at night or underground, +2 |
| 5 | Crimson Tide | A | 60 | 1/fight | all foes | 4d10 necrotic, Con save for half; every ally heals a quarter of the total |
| 10 | Forty Years of Manners | P | | | | Charmed and Frightened have no effect on you |

Valencia joins as a Hemomancer, rank 4. Its daylight passive is her one in `05-script-act2.md`, now a passive any Hemomancer has.

#### Hivekeeper (`hivekeeper`) · Sister Orla · Saint Lumen's Abbey

Healer with a swarm. Light armour, staffs.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Swarm | A | — | — | 1 foe | 1d6⁺ piercing, and 1 more at the start of its next turn. +10 Focus |
| 1 | Honey Salve | A | 20 | 1 | 1 ally | Heal 1d8⁺ + Wis, and 2 more at the start of each of their turns for 3 turns |
| 2 | Smoke Pot | B | 20 | 3 | 1 row | Foes there have disadvantage on attacks for 1 turn |
| 3 | Angry Hive | A | 30 | 3 | 1 row | 2d6⁺ piercing to each, and Poisoned on a failed Con save |
| 4 | Thirty Summers | P | | | | Your healing over time can't be cleansed and ticks twice on Downed allies |
| 5 | The Whole Hive | A | 60 | 1/fight | all foes, all allies | Foes: 3d8 piercing. Allies: Honey Salve |
| 10 | They Know Me | P | | | | Beasts and swarms won't target you unless you attacked them |

#### Glasswright (`glasswright`) · Lady Isadora's journal · found in the Moonlit Conservatory

Illusionist of light. No armour, wands. The only class learned from a book: whoever reads the journal at camp learns it.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Prism Ray | A | — | — | 1 foe | 1d8⁺ radiant; a second ray at half to a random foe. +10 Focus |
| 1 | Mirror Image | B | 25 | 4 | self | Three images: each attack against you has a one-in-two chance to hit an image instead, until all three are gone |
| 2 | Refract | R | 20 | 2 | a ranged attack or spell aimed at an ally | It hits a random foe instead |
| 3 | Glasshouse | A | 30 | 3 | 1 row | Dex save or Blinded 1 turn; 2d6 radiant either way |
| 4 | Night-Flowers | P | | | | Your skills do +2 in dark places |
| 5 | Given in Love | A | 60 | 1/fight | all allies | Every ally's next hit does +4d6 radiant and heals them half of it |
| 10 | Choose It Yourself | P | | | | Immune to Charmed; once a fight, cancel one foe's control effect on an ally |

#### Lamplighter (`lamplighter`) · Mother Anselle · Saint Lumen's Abbey

Protector-healer. Medium armour, maces, lanterns.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Lantern Swing | A | — | — | 1 foe, front | 1d6⁺ + Wis radiant. +10 Focus |
| 1 | Sanctuary | B | 20 | 3 | 1 ally | Foes must pass a Wis save to target them, 2 turns |
| 2 | Vespers | A | 25 | 2 | your back row | Heal 1d8⁺ + Wis each |
| 3 | Reveal | B | 15 | 2 | all foes | Ends invisibility and Mirror Images; the next attack on each has advantage |
| 4 | Everyone Who Knocks | P | | | | The first time an ally would be Downed each fight, they stay on 1 instead |
| 5 | The Bell | A | 60 | 1/fight | all allies | Heal 3d8, end every condition |
| 10 | Bees Guard the Honey | P | | | | Allies under Sanctuary heal 1d6 when attacked |

### 3.3 Act 3

#### Crownsworn (`crownsworn`) · Elara · the resistance camp

Commander and duellist. Medium armour, longswords, rapiers.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Riposte Strike | A | — | — | 1 foe, front | Weapon dice + Dex; +1 AC until your next turn. +10 Focus |
| 1 | Command | B | 25 | 2 | 1 ally | They take an action now, out of turn |
| 2 | Told Rudely | B | 15 | 3 | 1 foe | It's Marked and Taunted (must target you) for 1 turn |
| 3 | Rally | A | 30 | 3 | all allies | Heal 1d8⁺ each; Downed allies get up on 1 |
| 4 | No Procedure | P | | | | +2 initiative for the party; you always act in the first round |
| 5 | My Father's Sword | A | 60 | 1/fight | 1 foe | Weapon dice × 4 + 4d8 radiant; every ally gets a free Strike on it |
| 10 | Somebody Allowed to Say No | P | | | | Once a fight, cancel a foe's ultimate |

### 3.4 After Act 3

#### Hourwarden (`hourwarden`) · Archmage Thessaly · the Sunspire ruins

Time mage. No armour, staffs. Unlocked after the coronation (`a3-c5-06`), for Act 4: it's listed here so its trainer scene can be written with Act 3's ending, and so the systems are built for it. Its skills: Rewind (an ally's hit points go back to what they were a few seconds ago), Haste (an ally acts faster), Stop (a foe stops), Echo Strike (your last skill again, at half), and Ultimate, Bleed the Clock (every foe stops). The kit below is provisional, so the real-time systems have it to build against; its ranks and numbers are settled with Act 4.

| Rank | Skill | Kind | Focus | CD | Target | Effect |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Second Hand | A | — | — | 1 foe | 1d8⁺ force from the staff's head, the swing a beat behind itself |
| 1 | Rewind | B | 25 | 3 | 1 ally | Their hit points go back to what they were 6 s ago, if that's more |
| 2 | Haste | B | 25 | 3 | 1 ally | Haste +30% for 9 s |
| 3 | Stop | A | 30 | 3 | 1 foe | Wis save or Frozen 3 s |
| 4 | Echo Strike | P | | | | A skill you use has a one-in-five chance to happen again at half strength |
| 5 | Bleed the Clock | A | 70 | 1/fight | all foes | Wis save or Frozen 4 s; those who save are Slowed 6 s |
| 10 | Stolen Minute | P | | | | Your cooldowns run 10% faster |

---

## 4. Where classes come from

### 4.1 The trainers table

| Class | Who teaches | Where | From | Needs | Cost |
| --- | --- | --- | --- | --- | --- |
| The eight base classes | Master Imra Vell | The Proving Hall, Questeria | A1-C1 | — | 50 gold each |
| Watchblade | Captain Hale | The Watch House | after A1-C3 | `a1-c3` | 150 gold and a trial |
| Netcaster | Old Tomas | Saltwind Docks | after A1-C1 | `a1-c1-01` | 100 gold |
| Deckhand | Captain Odelle | The *Gull's Wager* (docked until Act 2) | after A1-C1 | `a1-c1-01` | 120 gold |
| Lodge Ranger | Ranger Tamsin | The Rangers' Lodge | after A1-C2 | `a1-c3` | 150 gold |
| Guild Battlemage | Archmage Thessaly | The Arcanum Spire | after A1-C7-02 | `a1-c7-02` | 300 gold |
| Ashwalker | Brenna | Ashfall | after A1-C7-05 | `a1-c7-05`, `!a3-c2-04` or `ally-ashfall` | a trial |
| Ironvein Bulwark | Brannock | camp | after Forty Letters | `brannock-letters-done`, `affinity-brannock>=40` | free |
| Ember Mender | Mira | camp | after the Ember Index | `mira-index-done`, `affinity-mira>=40` | free |
| Lanerunner | Kael | camp | after A Name on a Door | `kael-gannet-done`, `affinity-kael>=40` | free |
| Wayfarer | Pedlar Mags | `enc-mags` | Act 1 on | — | 400 gold |
| Gilded Knight | Sir Corwin / Davin | The Gilded Chapterhouse | after A2-C6, or SQ3-Gilded | `corwin-saved` or `sq3-gilded` | a vigil (trial) |
| Hemomancer | Valencia | camp | after `valencia-talk-2` | `affinity-valencia>=40` | free |
| Hivekeeper | Sister Orla | Saint Lumen's | after The Willing | `valencia-orla-saved` | free |
| Glasswright | Isadora's journal | read at camp | after A2-C3-03 | `isadora-journal` | free |
| Lamplighter | Mother Anselle | Saint Lumen's | after A2-C2-01 | `a2-c2-01` | 200 gold |
| Crownsworn | Elara | the resistance camp | after A3-C3-01 | `affinity-elara>=30` | free |
| Hourwarden | Thessaly | the Sunspire ruins | after A3-C5-06 | `a3-c5-06` | — |

Each class is learned **per person**: a trainer teaches whoever you choose in the party, and the price is per person. Companions can learn any class you can, and switch the same way.

Missing a class is never a dead end except for the four that depend on a choice going well (Hivekeeper needs Orla alive; Ironvein, Ember Mender and Lanerunner need the companion close enough). That's on purpose: helping people is how you get their best.

### 4.2 The trainer screen

`train <trainer-id>` is a new effect: it opens the **Class Trainer** screen for that trainer, the way `shop` opens a shop. It shows the trainer's classes; for each one, its role, its seven skills (the locked ones greyed with the rank that opens them), its cost, and for each party member whether they know it. A class whose `Needs` aren't met shows the need in plain words ("Deliver Brannock's letters"), from a `NeedText` field in the trainer's catalog entry, never a flag id. Learning one puts it in that person's Classes tab at rank 1.

### 4.3 Trials

A trial is a short fight that teaches the class's idea. It's fought with the class equipped at rank 1 by whoever's learning it, alone or with the party as the trial says. Losing a trial costs nothing; you can try again straight away. Each gives 60 CP when won.

| Trial | Class | Fight | Shape |
| --- | --- | --- | --- |
| `trial-watch` | Watchblade | Two Watch sergeants in the Watch House yard, nonlethal | You alone. Teaches Hold the Line and Arrest |
| `trial-ash` | Ashwalker | Three Hollowed in the Ashfall ash-pits | You and Brenna (an ally). Teaches Ash Cloud |
| `trial-vigil` | Gilded Knight | The chapterhouse at night: two wights out of the crypt | You alone. Teaches Sunburst |

### 4.4 As built (Act 1)

The game has `TrainerCatalog`, the `train` and `cp` effects, the Class Trainer screen (which is also the Classes page, on **K**) and `trial-watch`. The scenes are hand-written in `Dialogue/Scripts/Trainers.cs` from §5's lines, each as a first scene and a repeat of its last node. Where the design's place or person isn't in the game yet, the teacher is somewhere near that is, and these stand in until the later chapters land:

- Hale teaches on the Harbourside, where he stands after the Red Gulls; his sergeants' "yard" is the boardwalk. Its lost-fight line is `trial-watch-lost`. The trial is fought alone (`EncounterDefinition.Alone`) and worth 60 CP as a fight of `EncounterKind.Trial`, so `trial-watch-after` carries no `cp +60`.
- Tamsin teaches at her place in the Lantern Market. Tomas needs his first talk (`met-tomas`) as well as `a1-c1-01`.
- The Guild Battlemage comes from Ilsa on the Sunspire steps, with the Archmage's leave, after the vault (`train-ilsa`, needs `a1-c4-02` and `met-ilsa`; the trainer id is still `thessaly`).
- Pedlar Mags stands at the Fork on the old road (`mags-road`), with a small shop, `mags`, until random encounters come.
- Brannock, Mira and Kael teach once they've joined and had their first talk (`brannock-talk-1-done`, `mira-talk-1-done`, `kael-talk-1-done`): their quests and 40 affinity aren't reachable in Act 1 yet. Their repeat asks before it opens the screen.
- Not yet taught: the Ashwalker (Brenna, Ashfall, `trial-ash`), Imra Vell's base classes (the Proving Hall), and the Act 2 and 3 classes.

New flags, all set by those scripts: `trainer-hale-met`, `trainer-tomas-met`, `trainer-odelle-met`, `trainer-tamsin-met`, `trainer-ilsa-met`, `trainer-mags-met`, `brannock-teach-done`, `mira-teach-done`, `kael-teach-done`, and `trial-watch-done` (the trial's Victory).

---

## 5. The trainer scenes

Every trainer and teacher has a scene, marked `trainer` in its header. The first time, the whole scene plays and its last node opens the trainer screen. After that, talking to them plays only the last node (the compiler records it as the script's `RepeatFrom`). Written to `02-writing-guide.md`.

### 5.1 The Proving Hall

#### script train-imra · map `proving-hall` · with `imra-vell` · marker event · trainer

```
! place imra-vell at hall-floor · hold imra-vell hand_front practice-sword
IMRA VELL: The Proving Hall. Fifty gold a discipline, and I teach the same eight to everyone. Lords, dockhands, the occasional duck.
IMRA VELL: Pick one. If it doesn't suit you, come back and pick another. Nobody ever learned a sword by thinking about it.  ~ train imra-vell
```

### 5.2 Act 1 teachers

#### script train-hale · map `watch-house` · with `hale` · needs `a1-c3` · marker event · trainer

```
! place hale at desk · hold hale hand_front curfew-roster
HALE: You want to learn the Watch's way. Most people learn it from the wrong end.
HALE: Hundred and fifty for the training, and you'll go two rounds in the yard with my sergeants. They won't hold back. They don't know how.
?
  1. When do we start?  ~ train hale  → end
  2. Another time.  → end
```

The trainer screen starts `trial-watch` when the class is bought. Its after script:

#### script trial-watch-after

```
HALE: Not bad. You put Brisk on his back, and he's going to tell everyone it was the cobbles.  ~ cp +60
```

#### script train-tomas · map `docks` · with `tomas` · needs `a1-c1-01` · marker event · trainer

```
! place tomas at net-rack · anim tomas mend
TOMAS: Nets. My father's knots, and his father's. Most of it's knowing where a fish wants to go and getting there first.
TOMAS: Works on people too. Mostly. A hundred and I'll show you how to throw one without wearing it.  ~ train tomas
```

#### script train-odelle · map `docks` · with `odelle` · needs `a1-c1-01` · unless `act2-done` · marker event · trainer

```
! place odelle at gangway · anim odelle lean
ODELLE: My crew fight the way the sea taught them. Dirty, fast, and nobody falls overboard.
ODELLE: Hundred and twenty. And if you call for the *Wager*'s guns in a fight, you'd better be standing on dry land and well back.  ~ train odelle
```

Odelle sails at the start of Act 2. After that, Deckhand is taught by her bosun, Ruck, at the same berth, with the line `RUCK: Captain left me the teaching. Same price. Less swearing, I'm afraid.`

#### script train-tamsin · map `rangers-lodge` · with `tamsin` · needs `a1-c3` · marker event · trainer

```
! place tamsin at map-table · place lodge-hawk on tamsin shoulder
TAMSIN: The Lodge trains wardens. Bow, hawk, and a count of everything you can see. Sera says you're not hopeless.
{if with:sera} SERA: I said not entirely.
TAMSIN: The hawk's your own. She'll pick you, not the other way round. A hundred and fifty to the Lodge.  ~ train tamsin
```

#### script train-thessaly · map `arcanum-spire` · with `thessaly` · needs `a1-c7-02` · marker event · trainer

```
! place thessaly at lectern
THESSALY: The Guild doesn't teach outsiders. The Guild also doesn't usually let outsiders into the late stacks, and here you are.
THESSALY: Three hundred. You'll learn to stand still while everything's on fire, which is most of it.  ~ train thessaly
```

#### script train-brenna · map `ashfall` · with `brenna` · needs `a1-c7-05` · marker event · trainer

```
! place brenna at ash-pit-edge · show hollowed ×3 at ash-pit
BRENNA: Ashwalkers fight the way Doomward lived. In the smoke. Glad of it.
BRENNA: No gold. Go down in the pit with me and three of them, and come up again.
?
  1. Let's go.  ~ train brenna  → end
  2. Not today.  → end
```

#### script trial-ash-after

```
BRENNA: You came up. Most do, the second time.  ~ cp +60
```

### 5.3 The companions

Each sets its class as learnable for the whole party, at no cost, by opening the trainer screen with `train <companion>`.

#### script brannock-teach · with `brannock` · needs `brannock-letters-done`, `affinity-brannock>=40` · marker event · trainer

```
! place brannock at camp-edge · hold brannock arm_back brannock-shield
BRANNOCK: You've been watching me. With the shield. You think I don't notice.
BRANNOCK: Fine. Stand here. Feet under your shoulders. Now don't move for an hour.  ~ train brannock
```

#### script mira-teach · with `mira` · needs `mira-index-done`, `affinity-mira>=40` · marker event · trainer

```
! place mira at fire · hold mira hand_front notes
MIRA: The Index was a book about taking people apart. Half of it, it turns out, is how to put them back together.
MIRA: I've copied that half out. Don't read the margins. The margins are me arguing with myself.  ~ train mira
```

#### script kael-teach · with `kael` · needs `kael-gannet-done`, `affinity-kael>=40` · marker event · trainer

```
! place kael at cart · anim kael flip-coin
KAEL: Lesson one. That was your coin. Lesson two, you get it back by asking nicely, and I'll explain the rest.
KAEL: Free. Don't make that face. I'm only teaching you so I've got someone to blame.  ~ train kael
```

#### script valencia-teach · with `valencia` · needs `valencia-talk-2-done`, `affinity-valencia>=40` · marker event · trainer

```
! tint night · place valencia at camp-edge
VALENCIA: Blood magic isn't taking. Everyone thinks it is. It's spending, and the first thing you spend is your own.
VALENCIA: I'll teach you on two conditions. You never use it on someone who didn't offer. And you tell me when you're tired.  ~ train valencia
```

#### script elara-teach · with `elara` · needs `a3-c3-01`, `affinity-elara>=30` · marker event · trainer

```
! place elara at stump-table · hold elara hand_back leon-sword
ELARA: My father's fencing master taught me the court style. I've since found out it's mostly about looking good.
ELARA: The rest of it I learned in this forest. I'll teach you both. Then you can choose which one you're ashamed of.  ~ train elara
```

### 5.4 Act 2 teachers

#### script train-anselle · map `saint-lumen` · with `anselle` · needs `a2-c2-01` · marker event · trainer

```
! place anselle at chapel-door · hold anselle hand_front lantern · light anselle lantern on
ANSELLE: We take in anyone who knocks. Some of them knock with swords, so the sisters learned to answer the door properly.
ANSELLE: Two hundred to the abbey roof fund. It leaks over the hives, and the bees take it personally.  ~ train anselle
```

#### script train-orla · map `saint-lumen` · with `orla` · needs `valencia-orla-saved` · marker event · trainer

```
! place orla at hives · hold orla hand_front smoke-pot · light orla smoke-pot on
ORLA: You got me out of a cell. I've nothing to give you but bees, so you're getting bees.
ORLA: Don't flap. They hate flapping. Nobody likes being flapped at.  ~ train orla
```

#### script train-isadora · camp · needs `isadora-journal` · marker event · plays when you rest with the journal unread

```
! anim you read · hold you hand_front isadora-journal
NARRATOR: Most of Isadora's journal is about night-flowers. The rest is about light: how to bend it, how to hold it, how to hide in it.
NARRATOR: Someone could learn a great deal from it in a few evenings by the fire.  ~ train isadora
```

#### script train-corwin · map `gilded-chapterhouse` · needs `a2-c6-04` · marker event · trainer

```
{if corwin-saved} ! place corwin at chapter-altar
{if corwin-saved} CORWIN: The Order teaches anyone who'll keep a vigil. One night in the crypt, no lamp. If you're still here at dawn, you're one of us.  ~ train corwin  → end
{if sq3-gilded} ! place davin at chapter-altar · hold davin hand_front corwin-sword
{if sq3-gilded} DAVIN: Sir Corwin would have done this properly. I'm going to try. One night in the crypt, and no lamp.  ~ train corwin  → end
NARRATOR: The chapterhouse doors are barred. Nobody answers.
```

With neither `corwin-saved` nor `sq3-gilded`, the scene only says the doors are barred, and the marker doesn't show (the marker's condition is the same `AnyOf`).

#### script trial-vigil-after

```
{if corwin-saved} CORWIN: Dawn. You're one of us. My condolences.  ~ cp +60  → end
DAVIN: Dawn. You stayed. That's all he ever asked anyone.  ~ cp +60
```

### 5.5 On the road

The Wayfarer is taught by Pedlar Mags, as the second option in her road scene (`08-random-encounters.md`, `enc-mags`).

---

## 6. Companions and classes

| Companion | Joins as | Rank on joining | Their own teaching |
| --- | --- | --- | --- |
| {sb} | Their creation class | 1 | None. {sb} learns from trainers like you |
| Sera | Wildcaller | 3 | (none; the Lodge Ranger is Tamsin's) |
| Mira | Lightbearer | 3 | Ember Mender |
| Kael | Shadowstep | 3 | Lanerunner |
| Brannock | Warden | 4 | Ironvein Bulwark |
| Valencia | Hemomancer | 4 | Hemomancer |
| Elara (Act 3 guest, then party) | Crownsworn | 5 | Crownsworn |

A companion fights best in their own class, and some story fights expect it: in a scripted fight where a companion's class matters (Sera's Entangle at the crystal, Brannock's Cover on the stairs), the fight uses their joining class whatever they've equipped, and says so on the fight's start card.

## 7. Scripts and conditions

- `class:x` in a script means the equipped class. `knows:x` (new condition `KnowsClass`) means they have it at any rank. The existing `class:bard` checks stay as they are.
- `cp +n` (new effect `ClassPoints`) adds to the equipped class.
- `train <trainer>` (new effect `Train`) opens the trainer screen.
- New tables: `ClassCatalog` gets the sixteen advanced classes and Hourwarden; `TrainerCatalog` (trainer id, classes, price, needs, need text, trial fight); `SkillCatalog` replaces `AbilityCatalog`'s per-class kits with the tables above. `ResourceCatalog`'s spell slots and per-rest resources go; Focus and cooldowns replace them (`11-combat.md` §3). Second Wind, Lay on Hands and the rest stay as skills.
- New cast: `imra-vell` (Master Imra Vell, a Stoneborn woman in her sixties with a broken nose and a teacher's patience; generic pool body, unique head and a sleeveless practice jerkin), `ruck` (Odelle's bosun), `lodge-hawk` (a creature, `03-art-overhaul.md` §9 flier rig).
- New map: `proving-hall`, an AQW-style room in the Lantern Market (`12-rooms.md` §6).

## 8. Tuned numbers

Every kit plays in real time as §2's and §3's tables read through `11-combat.md` §4.2 and §4.3 (A on
the GCD, B off it, R armed for 4 s, 1/fight as a 45 s cooldown ready at the start, a turn as 3 s),
then tuned by the simulator (README "Tuning"). The tuning read CD 1 to 4 as 3, 6, 9 and 12 s, a turn
each, rather than the first pass's 6, 8, 12 and 16, so a full bar has a skill to press every two or three
seconds; it kept heals at 6 s; and it moved a few skills' costs, cooldowns, dice and durations where a
class came out weak or overbearing. §8.1 has every number as the engine has it. The tables in §2 and
§3 were written for the turn-based screen, which is gone. Where a table says something only turns could
say, the engine reads it so:

| Skill | In real time |
| --- | --- |
| Riposte (B) | Armed like a reaction: for 4 s, the next melee attack that misses you is answered with a Strike |
| Smoke Step | A 60 px dash away from the nearest foe; attacks on you have disadvantage for 6 s |
| Poisoned Edge | Your next hit within 9 s Poisons: 1d4 poison every 3 s for 9 s |
| Cunning | Move a quarter faster, and 5% haste (initiative and Shift are gone) |
| Shadow Dance | Three blows, each on a random foe (they can repeat), each a step behind it with Sneak Attack |
| Sneak Attack | +2d6⁺ (a die more at levels 5 and 9) when an ally hit the target in the last 3 s, or it's Marked, Prone or down, or you have advantage; once every 3 s |
| Shield | For 4 s, the next attack on you meets +5 AC, which lasts 3 s |
| Arcane Recovery | +10 Focus every 3 s |
| Empowered | Once every 3 s, a spell's damage adds Int |
| Divine Smite | Your next hit within 6 s does +2d8 radiant (+1d8 against undead and fiends) |
| Raise Shield | +2 AC for 3 s, and every foe must attack you for 3 s |
| Aura of Protection | Allies within 60 px add your Cha to saves |
| Thorn Whip | Reach 42 px; a hit pulls the foe to your reach |
| Entangle, Burning Hands | Every foe within 48 px of the target |
| Moonbeam | A column 24 px wide from you through the target, 2d10 now and every 3 s for 9 s |
| Thunderwave | Every foe within 60 px in front of you; a failed save knocks them 40 px back |
| Wild Shape: Bear | 12 s; Claws 2d6⁺ as its auto, Maul (6 s cooldown) the foe and every foe within 36 px |
| Hex | 30 s, concentration |
| Inspiration | Lasts 15 s or until their next attack or save |
| Rank 7's Focus | +5 Focus every 3 s |

The advanced classes and the Hourwarden (`Combat/SkillCatalog.ActOne.cs` and `.ActTwo.cs`) are read
the same way, with these where a table says something only turns, rows or a menu could say:

| Skill | In real time |
| --- | --- |
| Cudgel Blow | "Already hit this round" is a foe one of your side hit in the last 3 s; the knockdown is the usual 1.5 s |
| Hold the Line | Every foe within 60 px in front of you must attack you for 3 s |
| Arrest | Restrained 6 s, a Str save every 3 s to end it; in a brawl or a nonlethal fight a foe at a quarter health or less leaves the fight |
| Whistle for the Watch, Call the Order | A Watchman (`watchman`) or a knight of the Order (`gilded-order-knight`) runs in on your side for the rest of the fight, played by the party AI |
| Shield Wall | Half damage for 6 s, not 3: a 45 s ultimate that lasted one swing did nothing |
| Gaff | Reach 42 px |
| Haul In | Hauls a foe up to 220 px away to your reach, and knocks it down |
| Weather Eye | The party starts every fight with 10 more Focus (initiative is gone) |
| High Tide | The party's next attacks in 9 s have advantage |
| Knots Hold | Restrained you put on lasts 3 s longer |
| Swing Across | Swings to a foe up to 220 px away and lands behind it for the blow; the swap with an ally is gone, since nobody stands in a row to swap with |
| Broadside | Outdoors (`BattleRules.Outdoors`) every foe; indoors Grapeshot hits every foe within 60 px of you |
| Captain's Share, Pick Pocket, Everyone's Pocket | The fight reports them (`Battle.GoldBonusPct`, `Battle.Stolen`, a percentage of each foe's loot) and the result panel pays them; Pick Pocket's "or a potion it carries" isn't modelled |
| Hunter's Mark | 30 s, concentration |
| Hawk Strike | Foes take no reactions in real time, so a hit stops whatever the foe is winding up instead |
| Count the Ground | Nobody catches the party unready: everyone's first swing of a fight comes at once |
| Force Bolt | A foe in melee with you is pushed 40 px back |
| Counterspell | Armed 4 s: the next cast or wind-up a foe starts within 220 px fails, or the one under way when it's armed |
| Chain Lightning | Jumps to 2 more foes, each the nearest to the last within 100 px |
| Spire Lance | A 1 s cast, then a line 24 px wide from you through the target |
| Ash Cloud | Con save as it lands, not at the end of the turn |
| Doomward Born | Advantage on saves against necrotic (the Hollowing's saves are the story's) |
| Shield Bash | A hit knocks the foe 40 px back |
| Cover | Armed 4 s on one ally: the next attack on them comes at you |
| Hold | For 3 s foes can't pick anyone of yours further from them than you |
| Nobody Left Behind | The Downed get up on a quarter health; for 3 s every attack on an ally comes at you |
| Read the Wound | +2 to hit it for 3 s from everyone; its frame shows its resistances and what it's winding up |
| Warm Hands | Allies within 60 px of you, you included |
| Twin Cuts | Two blows in one swing, Sneak Attack on one |
| Rooftops | A 60 px dash clear; the next attack on you in 6 s misses |
| Low Blow | Steps behind a foe up to 100 px away; "loses its bonus action" is Winded: 30% slower for 3 s |
| Lane Rules | Advantage on a foe whose target is one of your allies |
| Name on the Door | +1 to attacks and saves for each ally standing |
| Throw Anything | Throws the bag's best thing for throwing (an Alchemist's Fire) at double dice and uses it up; with nothing, 2d6 bludgeoning. Potions aren't thrown |
| Duchess Kicks | 2d6 bludgeoning and 40 px back |
| Rummage | One of three draughts at random, drunk at once: 2d4 + 2 healing, 30 Focus, or 20% haste for 9 s. Nothing leaves the bag |
| Haggle | Data for the shops (`PricePct`, −20) |
| Lucky Stone | Each ally's next attack roll or save in 30 s is a natural 20 |
| Vigil | +2 AC for 3 s (a shield's) |
| Sunburst, Where the Dark Gathers, Gilded Dawn | "Vampires and undead" are the foes flagged undead |
| The Old Enemy | Daylight is a fight outdoors and not dark (`BattleRules.Outdoors`, `Dark`); the screen sets them, and `eclipse-stage` with them |
| Blood Shield, Given Freely | The hit points are paid when the skill starts; Given Freely never takes you below 1 |
| Swarm | The 1 more lands 3 s later |
| Thirty Summers | Your healing over time can't be cleansed, and ticks double on the Downed (and gets them up) |
| They Know Me | Beasts won't pick you as a target until you've hurt them |
| Prism Ray | The second ray is 1d4⁺ at another foe, at random |
| Mirror Image | No time limit: three images, each attack on you an even chance to strike one, until all three are struck |
| Refract | Armed 4 s: the next ranged attack or spell at you or an ally goes at a random foe |
| Night-Flowers | +2 to your hits in a dark fight (`BattleRules.Dark`) |
| Given in Love | Each ally's next hit in 15 s |
| Choose It Yourself | Once a fight, the first control a foe puts on anyone of yours (Stunned, Frozen, Restrained, knocked down, Charmed, Frightened, Blinded) is shaken off at once |
| Sanctuary | Each foe saves once against each Sanctuary; one that fails can't pick them as its target for the 6 s |
| Vespers | You and every ally further from the foes than you |
| Reveal | Every foe: its beneficial auras (images, wards) gone, dragged out of hiding where it stands, and Marked for 6 s |
| Everyone Who Knocks | Once a fight, for the first of your side who'd be Downed |
| Bees Guard the Honey | Allies under your Sanctuary heal 1d6 each time they're attacked |
| Riposte Strike | +1 AC for 3 s |
| Command | The ally's GCD ends now, and the next action skill they use starts no cooldown |
| No Procedure | The party starts with 10 more Focus, and your first swing comes at once |
| My Father's Sword | Every ally within reach of the foe gets a free Strike on it |
| Somebody Allowed to Say No | Foes have no ultimates: once a fight, the first big move a foe winds up (a wind-up of 1 s or more) is stopped |
| Second Hand | A bolt from the staff's head, at range |
| Rewind | Hit points as they were 6 s ago, if that's more |
| Echo Strike | 0.4 s after the skill, at half strength |

The foes' side of the first pass (their real-time hit points and damage) is in EnemyCatalog and
the README's "Tuning".

### 8.1 The real-time numbers

Printed from the catalog by `--simulate numbers` (README "The simulator"), so these tables are the
engine's own: run it again after changing a row and paste its output here. For each class: its Focus
model and what fills it (everyone also gets 1 Focus a second, and a fight starts on the difficulty's
40, 60 or 30, Tempo on 80), and its auto's swing before haste with the weapon it starts with (light
and finesse weapons 1.8 s, heavy and two-handed 2.4, crossbows 2.6, the rest 2.0). For each skill: its
kind (A on the 1.5 s GCD, B off it with a 0.5 s lockout, R armed for 4 s), the rank it opens at, its
Focus (and hit points), its cooldown before haste (GCD for an A with none of its own), its cast time or
wind-up, when its blows land in its clip (from `clips.json`'s `hit` and `release` events; a blow that
flies lands after its flight), its reach in world pixels (weapon, 30 melee, 42 reach, 100 short, 220
long, the room or yourself), its area (§4.3's shapes), and what it does (its dice with ⁺ for those
that rise at levels 5 and 9, "casting" for the casting ability's modifier, an aura's name with how
long it lasts). Passives say what they do.

| Focus model | Fills Focus (everyone also gets 1 a second) |
| --- | --- |
| Momentum | +8 a hit, +14 a crit |
| Opportunist | +8 a hit, +16 a crit, +12 a dodge |
| Bulwark | +4 a hit, +6 when you're hit, +10 a block |
| Wellspring | +5 a second |
| Devotion | +3 a second, +4 a heal you land |
| Wild | +3 a second, +2 a tick of your damage or healing over time |
| Pact | +2 a second, +2 a hit, +8 a hit on your cursed target |
| Tempo | +6 a hit |
| Blood | +4 a second |

#### Swordhand (`fighter`)

Momentum: +8 a hit, +14 a crit. The auto swings every 2 s with a longsword (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Strike | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon |
| Cleave | A | 1 | 20 | 3 s |  | 0.28 s | 30 | Neighbours | weapon |
| Second Wind | B | 2 | 20 | 16 s |  | 0.20 s | self |  | heal 1d10 + level |
| Riposte | R | 3 | 20 | 9 s |  | 0.20 s | self |  | strike |
| Action Surge | B, ultimate | 5 | 60 | 45 s |  | 0.48 s | self |  | reset on you |
| Fighting Style | passive | 4 | | | | | | | +2 to hit with melee. |
| Indomitable | passive | 10 | | | | | | | Once a fight, reroll a failed save. |

#### Shadowstep (`rogue`)

Opportunist: +8 a hit, +16 a crit, +12 a dodge. The auto swings every 1.8 s with a shortsword (one-hand), before haste. Threat ×0.6.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Strike | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon |
| Backstab | A | 1 | 15 | 3 s |  | 0.25 s | 100 |  | teleport; weapon ×2 |
| Smoke Step | B | 2 | 15 | 9 s |  | 0.18 s | self |  | dash 60 px; Smoke Step 6 s on you |
| Poisoned Edge | B | 3 | 20 | 9 s |  | 0.25 s | self |  | rider on you |
| Shadow Dance | A, ultimate | 5 | 60 | 45 s |  | 0.25, 0.52, 0.82 s (3 blows) | room | RandomFoes ×3 | teleport; weapon |
| Cunning | passive | 4 | | | | | | | Move a quarter faster, and 5% haste. |
| Evasion | passive | 10 | | | | | | | Area skills do half to you, and none on a made save. You take a fifth less from everything. |

#### Lightbearer (`cleric`)

Devotion: +3 a second, +4 a heal you land. The auto swings every 2 s with a mace (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sacred Flame | auto | 1 |  |  |  | 0.27 s | 220 |  | 1d8⁺ radiant (Dex save) |
| Cure Wounds | A | 1 | 30 | 6 s |  | 0.25 s | 100 |  | heal 1d8⁺ + casting |
| Bless | B | 2 | 25 | 12 s |  | 0.30 s | 220 | Allies ×3 | Blessed 9 s |
| Guiding Bolt | A | 3 | 30 | 6 s |  | 0.35 s | 220 |  | 4d6 radiant; Marked 6 s |
| Dawnlight | A, ultimate | 5 | 60 | 45 s | cast 1 s | 0.68 s | room | AllFoes | 3d10 radiant (Con save, half); heal 2d6 |
| Disciple of Life | passive | 4 | | | | | | | Your heals heal 3 more. |
| Blessed Healer | passive | 10 | | | | | | | When you heal someone else, you heal 1d6. |

#### Arcanist (`wizard`)

Wellspring: +5 a second. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Fire Bolt | auto | 1 |  |  |  | 0.27 s | 220 |  | 1d10⁺ fire |
| Magic Missile | A | 1 | 20 | 3 s |  | 0.22, 0.50, 0.62 s (3 blows) | 220 | Spread ×3 | 1d4+2 force |
| Burning Hands | A | 2 | 20 | 6 s |  | 0.28 s | 100 | Row | 3d6 fire (Dex save, half) |
| Shield | R | 3 | 20 | 6 s |  | 0.20 s | self |  | Shield 3 s on you |
| Fireball | A, ultimate | 5 | 70 | 45 s | cast 1.2 s | 0.75 s | room | AllFoes | 8d6 fire (Dex save, half) |
| Arcane Recovery | passive | 4 | | | | | | | +10 Focus every 3 s. |
| Empowered | passive | 10 | | | | | | | Once every 3 s, add Int to a spell's damage. |

#### Warden (`paladin`)

Bulwark: +4 a hit, +6 when you're hit, +10 a block. The auto swings every 2 s with a longsword (one-hand), before haste. Threat ×2.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Strike | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon |
| Divine Smite | B | 1 | 25 | 3 s |  | 0.23 s | self |  | rider on you |
| Lay on Hands | A | 2 | 20 | GCD |  | 0.28 s | 100 |  | heal from a pool of 5 × level; cleanse |
| Raise Shield | B | 3 | 20 | 9 s |  | 0.20 s | self |  | Shield Raised 3 s on you; taunt |
| Unbroken Oath | A, ultimate | 5 | 60 | 45 s |  | 0.57 s | room | AllAllies | shield 2d10 + level; Oathbound 9 s |
| Aura of Protection | passive | 4 | | | | | | | Allies within 60 px add your Cha to saves. |
| Radiant Strikes | passive | 10 | | | | | | | Melee hits do +1d8 radiant. |

#### Wildcaller (`druid`)

Wild: +3 a second, +2 a tick of your damage or healing over time. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Thorn Whip | auto | 1 |  |  |  | 0.27 s | 42 |  | 1d6⁺ piercing; pull |
| Entangle | A | 1 | 30 | 9 s |  | 0.35 s | 220 | Row | Restrained 6 s |
| Healing Word | B | 2 | 20 | 6 s |  | 0.18 s | 220 |  | heal 1d4⁺ + casting |
| Moonbeam | A | 3 | 30 | 9 s |  | 0.32 s | 220 | Line | 2d10 radiant; Moonbeam 9 s (2d10 every 3 s) |
| Wild Shape: Bear | A, ultimate | 5 | 60 | 45 s |  | 0.60 s | self |  | transform on you; shield 3 × level + 10 on you |
| Natural Recovery | passive | 4 | | | | | | | After a fight, the party heals 10%. |
| Nature's Ward | passive | 10 | | | | | | | Immune to Poisoned. |

#### Hexblade (`warlock`)

Pact: +2 a second, +2 a hit, +8 a hit on your cursed target. The auto swings every 1.8 s with a shortsword (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Eldritch Blast | auto | 1 |  |  |  | 0.27 s | 220 |  | 1d10 force |
| Hex | B | 1 | 15 |  |  | 0.20 s | 220 |  | Hexed 30 s |
| Hellish Rebuke | R | 2 | 20 | 6 s |  | 0.13 s | self |  | 2d10 fire (Dex save, half) |
| Armour of Shadows | B | 3 | 20 | 12 s |  | 0.20 s | self |  | shield 1d8 + Cha + level on you |
| Void Maw | A, ultimate | 5 | 60 | 45 s |  | 0.72 s | room | AllFoes | Void Maw 6 s (2d6 every 3 s) |
| Agonising Blast | passive | 4 | | | | | | | Add Cha to your spells' damage. |
| Devil's Sight | passive | 10 | | | | | | | Ignore Blinded and darkness. |

#### Skald (`bard`)

Tempo: +6 a hit, and starts every fight on 80. The auto swings every 1.8 s with a rapier (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Vicious Mockery | auto | 1 |  |  |  | 0.20 s | 220 |  | 1d4⁺ psychic (Wis save); Mocked 6 s |
| Inspiration | B | 1 | 20 | 3 s |  | 0.27 s | 220 |  | Inspired 15 s |
| Healing Word | B | 2 | 20 | 6 s |  | 0.18 s | 220 |  | heal 1d4⁺ + casting |
| Thunderwave | A | 3 | 30 | 6 s |  | 0.28 s | self | Front | 2d8 thunder (Con save, half); knockback 40 px |
| Battle Hymn | A, ultimate | 5 | 60 | 45 s |  | 0.48 s | room | AllAllies | Battle Hymn 9 s |
| Song of Rest | passive | 4 | | | | | | | After a fight, everyone heals your level. |
| Countercharm | passive | 10 | | | | | | | Allies have advantage on saves against Frightened and Charmed. |

#### Watchblade (`watchblade`)

Momentum: +8 a hit, +14 a crit. The auto swings every 2 s with a longsword (one-hand), before haste. Threat ×2.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Cudgel Blow | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon; Knocked Down 1.5 s |
| Hold the Line | B | 1 | 20 | 9 s |  | 0.20 s | self | Front | Hold the Line 3 s on you; taunt |
| Arrest | A | 2 | 25 | 9 s |  | 0.15 s | 30 |  | Restrained 6 s; takeout |
| Whistle for the Watch | B | 3 | 30 | 45 s |  | 0.40 s | self |  | summon on you |
| Shield Wall | A, ultimate | 5 | 60 | 45 s |  | 0.37 s | room | AllAllies | Shield Wall 6 s |
| Twenty Years on the Beat | passive | 4 | | | | | | | +2 to saves (and advantage on Insight in conversations). |
| Keeper of the Peace | passive | 10 | | | | | | | Foes you've Restrained or knocked down take +1d6 from your side's hits. |

#### Netcaster (`netcaster`)

Wild: +3 a second, +2 a tick of your damage or healing over time. The auto swings every 2 s with a spear (polearm), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Gaff | auto | 1 |  |  |  | 0.15 s | 42 |  | 1d6⁺ piercing |
| Cast the Net | A | 1 | 25 | 9 s |  | 0.28 s | 220 | Row | Netted 6 s |
| Mend | B | 2 | 20 | 6 s |  | 0.25 s | 220 |  | heal 1d6⁺ + casting; cleanse |
| Haul In | A | 3 | 25 | 6 s |  | 0.23, 0.37 s | 220 |  | pull; Knocked Down 1.5 s |
| High Tide | A, ultimate | 5 | 60 | 45 s |  | 0.58 s | room | AllFoes | 3d8 cold; Knocked Down 1.5 s; High Tide 9 s |
| Weather Eye | passive | 4 | | | | | | | The party starts every fight with 10 more Focus. |
| Knots Hold | passive | 10 | | | | | | | Restrained you put on lasts 3 s longer. |

#### Deckhand (`deckhand`)

Momentum: +8 a hit, +14 a crit. The auto swings every 1.8 s with a scimitar (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Cutlass | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon |
| Belaying Pin | B | 1 | 20 | 9 s |  | 0.20 s | 30 |  | Stunned 3 s |
| Rum Ration | B | 2 | 20 | 9 s |  | 0.25 s | 100 |  | heal 2d4⁺; Rum Ration 15 s |
| Swing Across | A | 3 | 30 | 6 s |  | 0.40 s | 220 |  | teleport; weapon |
| Broadside | A, ultimate | 5 | 60 | 45 s |  | 0.63, 0.78, 0.93 s | room | AllFoes | 4d10 fire (Dex save, half); 3d8 piercing |
| Sea Legs | passive | 4 | | | | | | | Can't be knocked down; +1 AC. |
| Captain's Share | passive | 10 | | | | | | | +20% gold from fights. |

#### Lodge Ranger (`lodge-ranger`)

Opportunist: +8 a hit, +16 a crit, +12 a dodge. The auto swings every 2.4 s with a longbow (bow), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Shot | auto | 1 |  |  |  | 0.35 s | weapon |  | weapon |
| Hunter's Mark | B | 1 | 10 |  |  | 0.20 s | 220 |  | Hunter's Mark 30 s |
| Hawk Strike | B | 2 |  | 3 s |  | 0.27 s | 220 |  | 2d6⁺ piercing; interrupt |
| Volley | A | 3 | 30 | 9 s |  | 0.30, 0.47, 0.63 s | 220 | Row | weapon (Dex save, half) |
| Rain of Arrows | A, ultimate | 5 | 60 | 45 s |  | 0.70 s | room | AllFoes | 4d8 piercing (Dex save, half) |
| Count the Ground | passive | 4 | | | | | | | Nobody catches the party unready: everyone's first swing of a fight comes at once. |
| Old Growth | passive | 10 | | | | | | | +2 to hit Marked foes. |

#### Guild Battlemage (`battlemage`)

Wellspring: +5 a second. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Force Bolt | auto | 1 |  |  |  | 0.23 s | 220 |  | 2d6⁺ force; knockback 40 px |
| Ward | B | 1 | 30 | 12 s |  | 0.25 s | 220 |  | shield 1d6 + casting + level |
| Counterspell | R | 2 | 30 | 9 s |  | 0.13 s | self |  | interrupt |
| Chain Lightning | A | 3 | 35 | 9 s |  | 0.28 s | 220 | Chain ×2 | 3d8 lightning |
| Spire Lance | A, ultimate | 5 | 70 | 45 s | cast 1 s | 0.55 s | 220 | Line | 10d6 force |
| Spire Training | passive | 4 | | | | | | | Damage can't break your concentration. |
| Archmage's Patience | passive | 10 | | | | | | | Your first skill each fight costs no Focus. |

#### Ashwalker (`ashwalker`)

Momentum: +8 a hit, +14 a crit. The auto swings every 2.4 s with a greatsword (two-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Ember Edge | auto | 1 |  |  |  | 0.23 s | weapon |  | weapon; 1d4 fire |
| Ash Cloud | B | 1 | 25 | 9 s |  | 0.27 s | self | Front | Blinded 3 s |
| Endure | B | 2 | 20 | 9 s |  | 0.20 s | self |  | Endure 3 s on you |
| Burn the Fields | A | 3 | 30 | 9 s |  | 0.33 s | 100 | Row | 2d6 fire; Burning 9 s (1d6 every 3 s) |
| Last Harvest | A, ultimate | 5 | 60 | 45 s |  | 0.28, 0.48, 0.77 s | 30 | Neighbours | weapon ×3; 3d6 fire |
| Doomward Born | passive | 4 | | | | | | | Resistance to fire; advantage on saves against necrotic. |
| Nothing Left to Lose | passive | 10 | | | | | | | Below half health, +2 to hit and +1d6 damage. |

#### Ironvein Bulwark (`bulwark`)

Bulwark: +4 a hit, +6 when you're hit, +10 a block. The auto swings every 2 s with a warhammer (one-hand), before haste. Threat ×2.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Shield Bash | auto | 1 |  |  |  | 0.18 s | 30 |  | 1d10⁺ + Str bludgeoning; knockback 40 px |
| Cover | R | 1 | 15 | 3 s |  | 0.07 s | 220 |  |  |
| Hold | B | 2 | 25 | 9 s |  | 0.20 s | self | AlliesBehind | Hold 3 s |
| Stone Skin | B | 3 | 25 | 12 s |  | 0.20 s | self |  | Stone Skin 6 s on you |
| Nobody Left Behind | A, ultimate | 5 | 60 | 45 s |  | 0.48 s | room | AllAllies | heal 25% of most HP; Covered 3 s |
| Forty-One Names | passive | 4 | | | | | | | +1 AC for each ally who has gone Downed this fight, up to +3. |
| Staying Behind | passive | 10 | | | | | | | Once a fight, drop to 1 hit point instead of 0. |

#### Ember Mender (`ember-mender`)

Devotion: +3 a second, +4 a heal you land. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Cinder | auto | 1 |  |  |  | 0.23 s | 220 |  | 1d8⁺ fire |
| Cauterise | A | 1 | 30 | 6 s |  | 0.28 s | 100 |  | heal 2d4⁺ + casting; cleanse |
| Read the Wound | B | 2 | 15 | 6 s |  | 0.20 s | 220 |  | Read 3 s |
| Warm Hands | B | 3 | 25 | 9 s |  | 0.25 s | self | AlliesNear | heal 1d8 + casting |
| Rekindle | A, ultimate | 5 | 60 | 45 s |  | 0.65 s | room | AllAllies | heal 4d8; Rekindled 6 s |
| Index of Remedies | passive | 4 | | | | | | | Potions you drink heal 50% more. |
| Notes in the Margin | passive | 10 | | | | | | | Your heals on someone below a quarter of their hit points are doubled. |

#### Lanerunner (`lanerunner`)

Opportunist: +8 a hit, +16 a crit, +12 a dodge. The auto swings every 1.8 s with a dagger (dagger), before haste. Threat ×0.9.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Twin Cuts | auto | 1 |  |  |  | 0.12 s (2 blows) | weapon |  | weapon |
| Pick Pocket | B | 1 | 15 |  |  | 0.15 s | 30 |  | gold |
| Rooftops | B | 2 | 10 | 6 s |  | 0.35 s | self |  | dash 60 px; Rooftops 6 s on you |
| Low Blow | A | 3 | 25 | 6 s |  | 0.25 s | 100 |  | teleport; weapon; Winded 3 s |
| Everyone's Pocket | A, ultimate | 5 | 60 | 45 s |  | 0.43, 0.62 s (2 blows) | room |  | gold; teleport; weapon |
| Lane Rules | passive | 4 | | | | | | | Advantage on attacks against a foe that's attacking one of your allies. |
| Name on the Door | passive | 10 | | | | | | | +1 to every attack and save for each ally still standing. |

#### Wayfarer (`wayfarer`)

Tempo: +6 a hit, and starts every fight on 80. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Walking Stick | auto | 1 |  |  |  | 0.18 s | 30 |  | 1d8⁺ + casting bludgeoning |
| Throw Anything | A | 1 | 15 | 3 s |  | 0.23 s | 100 |  | throw |
| Duchess Kicks | B | 2 | 20 | 6 s |  | 0.57 s | 30 |  | 2d6 bludgeoning; knockback 40 px |
| Rummage | B | 3 | 20 | 9 s |  | 0.52 s | self |  | oneof on you |
| Lucky Stone | A, ultimate | 5 | 60 | 45 s |  | 0.38 s | room | AllAllies | Lucky Stone 30 s |
| Haggle | passive | 4 | | | | | | | Shops are a fifth cheaper. |
| Seen It All | passive | 10 | | | | | | | +2 to every save, and a quarter less damage from everything. |

#### Gilded Knight (`gilded-knight`)

Bulwark: +4 a hit, +6 when you're hit, +10 a block. The auto swings every 2 s with a longsword (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Morning Strike | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon; 1d4 radiant |
| Sunburst | B | 1 | 20 | 6 s |  | 0.30 s | 220 |  | 2d8⁺ radiant; Blinded 3 s |
| Vigil | B | 2 | 20 | 9 s |  | 0.20 s | 100 |  | Vigil 3 s |
| Call the Order | B | 3 | 35 | 45 s |  | 0.33 s | self |  | summon on you |
| Gilded Dawn | A, ultimate | 5 | 60 | 45 s |  | 0.55 s | room | AllFoes | 6d8 radiant (Con save, half); Sunscorched 6 s |
| Where the Dark Gathers | passive | 4 | | | | | | | +2 to hit and +1d6 against undead and vampires. |
| Sorry Somewhere Useful | passive | 10 | | | | | | | Your heals and shields on others are 25% stronger. |

#### Hemomancer (`hemomancer`)

Blood: +4 a second. The auto swings every 1.8 s with a dagger (dagger), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Blood Lash | auto | 1 |  |  |  | 0.27 s | 220 |  | 1d10⁺ necrotic; heal 1 |
| Drain | A | 1 | 30 | 6 s |  | 0.27 s | 220 |  | 2d8⁺ necrotic |
| Blood Shield | B | 2 | 20 + 5 HP | 12 s |  | 0.25 s | 220 |  | shield 2d6 + level |
| Given Freely | B | 3 |  + 10 HP | 9 s |  | 0.32 s | 100 |  | heal 2d10 + casting |
| Crimson Tide | A, ultimate | 5 | 60 | 45 s |  | 0.68 s | room | AllFoes | 4d10 necrotic (Con save, half) |
| The Old Enemy | passive | 4 | | | | | | | In daylight, -2 to hit; at night or underground, +2. |
| Forty Years of Manners | passive | 10 | | | | | | | Charmed and Frightened have no effect on you. |

#### Hivekeeper (`hivekeeper`)

Devotion: +3 a second, +4 a heal you land. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Swarm | auto | 1 |  |  |  | 0.23 s | 220 |  | 1d6⁺ piercing; Swarming 3 s (1 every 3 s) |
| Honey Salve | A | 1 | 30 | 6 s |  | 0.25 s | 100 |  | heal 1d8⁺ + casting; Honey Salve 9 s (heal 2 every 3 s) |
| Smoke Pot | B | 2 | 20 | 9 s |  | 0.25 s | 220 | Row | Smoked 3 s |
| Angry Hive | A | 3 | 30 | 9 s |  | 0.27 s | 220 | Row | 2d6⁺ piercing; Poisoned 6 s |
| The Whole Hive | A, ultimate | 5 | 60 | 45 s |  | 0.62 s | room | AllFoes | 3d8 piercing; heal 1d8⁺ + casting; Honey Salve 9 s (heal 2 every 3 s) |
| Thirty Summers | passive | 4 | | | | | | | Your healing over time can't be cleansed, and ticks twice as much on the Downed (and gets them up). |
| They Know Me | passive | 10 | | | | | | | Beasts and swarms won't pick you out unless you've hurt them. |

#### Glasswright (`glasswright`)

Wellspring: +5 a second. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Prism Ray | auto | 1 |  |  |  | 0.27, 0.58 s | 220 |  | 1d8⁺ radiant; 1d4⁺ radiant |
| Mirror Image | B | 1 | 20 | 9 s |  | 0.28 s | self |  | Mirror Image, 3 uses on you |
| Refract | R | 2 | 20 | 6 s |  | 0.12 s | self |  |  |
| Glasshouse | A | 3 | 30 | 9 s |  | 0.32 s | 220 | Row | Blinded 3 s; 2d6 radiant |
| Given in Love | A, ultimate | 5 | 60 | 45 s |  | 0.55 s | room | AllAllies | rider |
| Night-Flowers | passive | 4 | | | | | | | Your hits do +2 in dark places. |
| Choose It Yourself | passive | 10 | | | | | | | Immune to Charmed; once a fight, the first control a foe puts on an ally (a stun, a freeze, a hold, a knockdown...) is shaken off at once. |

#### Lamplighter (`lamplighter`)

Devotion: +3 a second, +4 a heal you land. The auto swings every 2 s with a mace (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Lantern Swing | auto | 1 |  |  |  | 0.18 s | 30 |  | 1d6⁺ + casting radiant |
| Sanctuary | B | 1 | 20 | 9 s |  | 0.30 s | 220 |  | Sanctuary 6 s |
| Vespers | A | 2 | 20 | 6 s |  | 0.37 s | self | AlliesBehind | heal 1d8⁺ + casting |
| Reveal | B | 3 | 15 | 6 s |  | 0.20 s | room | AllFoes | dispel; Marked 6 s |
| The Bell | A, ultimate | 5 | 60 | 45 s |  | 0.30 s | room | AllAllies | heal 3d8; cleanse |
| Everyone Who Knocks | passive | 4 | | | | | | | The first time anyone of yours would be Downed each fight, they stay on 1 hit point instead. |
| Bees Guard the Honey | passive | 10 | | | | | | | Allies under your Sanctuary heal 1d6 whenever they're attacked. |

#### Crownsworn (`crownsworn`)

Momentum: +8 a hit, +14 a crit. The auto swings every 1.8 s with a rapier (one-hand), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Riposte Strike | auto | 1 |  |  |  | 0.18 s | weapon |  | weapon; On Guard 3 s on you |
| Command | B | 1 | 15 | 6 s |  | 0.20 s | 220 |  | reset |
| Told Rudely | B | 2 | 15 | 9 s |  | 0.20 s | 220 |  | taunt; Marked 3 s |
| Rally | A | 3 | 30 | 9 s |  | 0.33 s | room | AllAllies | heal 1d8⁺; heal 1 |
| My Father's Sword | A, ultimate | 5 | 60 | 45 s |  | 0.30, 0.50, 0.70, 1.00 s | 30 |  | weapon ×4; 4d8 radiant; strike |
| No Procedure | passive | 4 | | | | | | | The party starts every fight with 10 more Focus, and your first swing comes at once. |
| Somebody Allowed to Say No | passive | 10 | | | | | | | Once a fight, the first big move a foe winds up (a wind-up of 1 s or more) is stopped before it lands. |

#### Hourwarden (`hourwarden`)

Wellspring: +5 a second. The auto swings every 2 s with a quarterstaff (staff), before haste.

| Skill | Kind | Rank | Focus | Cooldown | Cast / wind-up | Blows land | Reach | Area | Does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Second Hand | auto | 1 |  |  |  | 0.35 s | 220 |  | 1d10⁺ force |
| Rewind | B | 1 | 25 | 9 s |  | 0.40 s | 220 |  | rewind |
| Haste | B | 2 | 25 | 9 s |  | 0.20 s | 220 |  | Haste 9 s |
| Stop | A | 3 | 30 | 9 s |  | 0.28 s | 220 |  | Stopped 3 s |
| Bleed the Clock | A, ultimate | 5 | 70 | 45 s |  | 0.72 s | room | AllFoes | Stopped 4 s; Slowed 6 s |
| Echo Strike | passive | 4 | | | | | | | A skill you use has a one-in-five chance to happen again at half strength, 0.4 s after. |
| Stolen Minute | passive | 10 | | | | | | | Your cooldowns run 10% faster. |

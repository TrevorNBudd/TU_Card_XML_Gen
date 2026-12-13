# TU_Card_XML_Gen

Takes a plain-text **update file** and writes it into the Tyrant Unleashed card XMLs for you. One update file can mix two kinds of card:

- **Buffs**: new stats and skills for *existing* cards, written into every fusion tier and every upgrade level, with stats scaled down automatically.
- **New cards**: complete new cards (every level, ids, fusion recipes and pictures), built the same way as CardBuilder.ps1. See [New cards](#new-cards).

Current version: **1.9.0**. Requires the .NET 8 runtime.

- [Setup](#setup)
- [Update file format](#update-file-format)
- [Examples](#examples)
- [Skill syntax](#skill-syntax)
- [Triggers](#triggers)
- [Shortcuts](#shortcuts)
- [How scaling works](#how-scaling-works)
- [Skill order](#skill-order)
- [Mass nerf poison](#mass-nerf-poison)
- [Gotchas](#gotchas)
- [New cards](#new-cards)
- [Review page](#review-page)
- [Cooldown (c), targets (n) and set 4750](#cooldown-c-targets-n-and-set-4750)
- [Moving a chain's base set (BASESET)](#moving-a-chains-base-set-baseset)
- [Changes in 1.9.0](#changes-in-190)
- [Changes in 1.8.0](#changes-in-180)
- [Changes in 1.7.0](#changes-in-170)
- [Changes in 1.6.0](#changes-in-160)

## Setup

Edit `config.xml`, then run the exe.

### Folders

The **main folder** is the folder `config.xml` is in (the tool looks in the folder you run it from, then next to the exe). Under it:

```text
config.xml
data\       your update files (default update file: data\updatefile.txt)
results\    one folder per run, named by date and time (results\2026-10-23-11-10-05),
            with review.html and a copy of every changed or new card
logs\       everything the tool prints, one file per day (2026-10-23.log);
            later runs on the same day are added to the end
```

The folders are made for you. Their names and places are set under `<Folders>`; a relative path there (or in `PathToCardXMLs` and `PathToUpdateFile`) starts at the main folder.

**Cleanup:** at the start of every run, anything directly inside `data`, `results` and `logs` that hasn't changed for `<CleanupMonths>` months (default 3) is **deleted**, and the console and log list what was removed. `0` turns it off. The update file in use and today's log are always kept. A folder that is or holds the game data (`PathToCardXMLs`, or any `cards_section` file), the main folder, or a folder above it is never cleaned.

### Settings

| Setting | Meaning |
|---|---|
| `<Operation>` | `standard` applies the update file. `massnerfpoison` multiplies Poison on every card by a factor. |
| `<PathToCardXMLs>` | Folder holding the game XMLs. It must contain `cards_section_1.xml`, `cards_section_2.xml`, … (numbered from 1 with no gaps), `skills_set.xml` and `fusion_recipes_cj2.xml`. |
| `<PathToUpdateFile>` | Your update file (standard operation only). Default `data\updatefile.txt`; a full path also works. |
| `<Folders>` | `Data` (`data`), `Results` (`results`), `Logs` (`logs`), `CleanupMonths` (`3`). See [Folders](#folders). |
| `<AutoStats>` | `PercentAcrossTier` (default 15) and `PercentBetweenTiers` (default 5), used by autostats scaling. See [scaling](#how-scaling-works). |
| `<Scaling>` | `<Mode>`: `autostats` (default) or `tiered`. `<Tiered>`: `FusionLevel0` (default `50..60`), `FusionLevel1` (`60..80`), `FusionLevel2` (`80..100`), `Summoned` (`50..100`). See [scaling](#how-scaling-works). |
| `<ReorderSkills>` | `true` (default) puts every card's skills into COMDEV's standard order; `false` keeps the order you typed. See [Skill order](#skill-order). |
| `<NewCards>` | `SetId` (default `2500`), `SectionFile` (default `cards_section_21.xml`), `Label` (default: update file name + month). See [New cards](#new-cards). |
| `<OpenReviewPage>` | `true` (default) opens `review.html` in the browser after each run; `false` only writes it. See [Review page](#review-page). |
| `<MassNerfPoisonConfig><Factor>` | Default `.4` (massnerfpoison only). |

> **The card XMLs are changed in place.** The tool overwrites the `cards_section_N.xml` files that contain a changed card, and new cards add to `fusion_recipes_cj2.xml`. If anything goes wrong, reset the XMLs by downloading them again in TUO.

Each run's results folder (`results\<date-time>`) holds one small XML per updated or new card (`<card name>.xml`), `review.html`, and for new cards `new_cards_recipes.xml` and `new_cards_summary.txt`. Handy for review and for the update you send to Kongregate.

At the end the console lists any cards that **failed to update** and any **warnings**. Read it, then check the [review page](#review-page) that opens in your browser.

## Update file format

This section and the ones up to [Gotchas](#gotchas) are about **buffs** (changing existing cards). New cards use CardBuilder's format; see [New cards](#new-cards).

Each card is a block of lines:

| Line | Content |
|---|---|
| 1 | Card name |
| 2 | Rarity / faction. Required as a placeholder, but **ignored** by the tool. |
| 3 | Stats |
| 4+ | Skills, one per line |

**Between cards** put one or more blank lines and/or `---` lines. Any mix of blank, `---` and comment lines between two cards counts as a single gap.

**`---`** (three or more dashes) means *the next card is summoned by the card before it*. The tool checks this and prints a `WARNING` if the card before the `---` doesn't have a Summon for the card after it. Both cards are still updated either way.

**Comments** start with `//` and run to the end of the line. They can be on their own line or after anything else. A comment line inside a card doesn't split the card.

**`// SCALE:` comments** change the scaling for every card that follows, e.g. `// SCALE: 50..60, 60..80, 80..100`, `// SCALE: 50..100` or `// SCALE: DEFAULT`. See [SCALE comments](#scale-comments).

Windows (CRLF) and Unix (LF) line endings both work.

Spaces and tabs at the start or end of any line are ignored, so a line holding only spaces counts as blank. Spaces around the `/` in stats are fine too (`10 / 20 / 1`).

### Card name (line 1)

- Must match the in-game name **exactly**, including capitalisation and spacing.
- Names aren't always unique (many NPC cards share a name with a player card). Give such a card as `Name[id]`, with the id of any of its levels, e.g. `Lucent Rider[5402]`. A name that matches more than one card fails, and the console lists the cards and their ids.
- Use the name of the **highest fusion tier** you want changed. The tool walks the fusion recipes backwards and updates every lower tier for you. Commanders are followed through their ascension recipes too (Neocyte Fusion Core, Neocyte Core, Altar).
- The old `Name1|Name2|Name3` pipe syntax is gone.

### Stats (line 3)

These are the **max** stats. See [scaling](#how-scaling-works) for how lower levels and tiers are worked out.

| Format | Used for | Example |
|---|---|---|
| `attack/health/delay` | Assaults | `60/200/4` |
| `health/delay` | Structures, commanders | `800/2`, `1200/-` |
| `<health>HP` | Commanders | `1200HP` (same as `1200/-`) |

- Use `-` for delay to leave the existing delay alone: `60/200/-`.
- Delay is only written to cards that already have one, and attack only to cards that already have one, so commanders won't suddenly grow an attack stat.

### Skills (line 4+)

- The skills you list **replace all existing skills** on the card, on every tier and level. List every skill the card should have, not just the changed ones.
- Skills are put into COMDEV's standard order for you (see [Skill order](#skill-order)); the console shows the change.
- Values are the max values. Lower levels and tiers scale down.
- **Nothing is case-sensitive**: skill names, `all`, `every`, factions and triggers can be written in any case (`RALLY ALL rt 100 On Attacked` is fine).
- A word the tool doesn't recognise (e.g. a misspelt skill) makes that card **fail** with a message naming the word, rather than writing bad XML.

## Examples

Some card names below are made up.

**Assaults, plus a summon pair**

```text
// Righteous rework, Oct 2026
Pure Benediction            // top tier; lower tiers are found automatically
Legendary Righteous
60/200/4
Evade 20
Rally all Righteous 100 attacked
Mortar all 60

Utopia Prayer
Mythic Righteous
20/200/3
On Play: Jam all every 4
Bravery 50
Refresh 60

Hive Mother
Epic Xeno
50/100/2
Summon Hive Drone play
---
Hive Drone                  // summoned by Hive Mother
Epic Xeno
10/20/1
Strike 5
```

**Commander** (health only, no attack, no delay)

```text
Malika Ascended
Legendary Imperial
1200HP
Heal all Imperial 50
Enrage 2 Xeno 30 death
```

**Structure** (health/delay, no attack)

```text
Bulwark Tower
Epic Raider
800/2
Armor 30
Counter 20
```

## Skill syntax

`<value>` is the skill amount, `<n>` the number of targets, `<cd>` the cooldown ("every" turns), `<faction>` one of Imperial, Raider, Bloodthirsty, Xeno, Righteous, Progenitor. `[ ]` means optional.

| Skills | Syntax | Examples |
|---|---|---|
| Wall, Rush | *(no parameters)* | `Wall` |
| Armor, Counter, Pierce, Poison, Leech, Evade, Berserk, Corrosive, Inhibit, Valor, Legion, Payback, Avenge, Refresh, Venom, Mend, Swipe, Rupture, Allegiance, Drain, Stasis, Revenge, Coalition, Sabotage, Barrier, Subdue, Tribute, Bravery, Absorb, Disease, Mark, Fortify, Hunt, Scavenge | `<skill> <value>` | `Armor 40` |
| Flurry, Mimic | `<skill> [<value>] [every <cd>]` | `Flurry 2 every 4`, `Flurry every 6`, `Mimic 50` |
| Strike, Weaken, Siege, Mortar, Enfeeble, Sunder | `<skill> [all \| <n>] <value>` | `Strike all 50`, `Weaken 30`, `Sunder 3 11` (3 targets) |
| Heal, Rally, Protect | `<skill> [all] [<faction>] <value>` | `Rally all Righteous 100`, `Heal 20` |
| Jam | `Jam <n or all>` / `Jam every <cd>` / `Jam <n or all> every <cd>` | `Jam 2`, `Jam every 4`, `Jam all every 5` |
| Overload | `Overload <n or all> [<faction>]` | `Overload all`, `Overload 2 Xeno` |
| Enrage, Entrap | `<skill> <value>` / `<skill> <all, n or faction> <value>` / `<skill> <all or n> <faction> <value>` | `Enrage 30`, `Enrage Xeno 30`, `Entrap 2 Raider 40` |
| Enhance | `Enhance [<n or all>] <skill> <value>` | `Enhance Armor 20`, `Enhance all Counter 15` |
| Evolve | `Evolve [<n or all>] <skill> [to] <skill>` | `Evolve Armor to Counter`, `Evolve all Armor into Counter`, `Evolve 2 Armor Counter` |
| Summon | `Summon <card name>` or `Summon <card name>[id]` | `Summon Hive Drone play`, `Summon Vaporwing[48992] attacked` |

Notes:

- **`Jam 4` means 4 targets, not a cooldown.** Use `Jam every 4` for the cooldown.
- **Summon** looks the card up by name (any case); a name shared by several cards needs `[id]`. Lower tiers and levels of the summoner get a lower upgrade level of the summoned card; the top gets the max.

## Triggers

A trigger can go at the **end or the start** of a skill line, in any case:

| End | Start |
|---|---|
| `Jam all every 4 play` | `On Play: Jam all every 4` |
| `Rally all RT 100 OnAttacked` | `on attacked Rally all RT 100` |
| `Enrage 2 Xeno 30 On Death` | `Death: Enrage 2 Xeno 30` |

Recognised words are `play`, `attacked` and `death`, optionally preceded by `On` or `On ` and optionally followed by a colon.

`Summon Angel of Death` summons *Angel of Death* (with no trigger) if that card exists, rather than treating "Death" as a trigger.

## Shortcuts

| Shortcut | Means |
|---|---|
| `XN` | Xeno |
| `Imp` | Imperial |
| `RD` | Raider |
| `BT` | Bloodthirsty |
| `RT` | Righteous |
| `Prog` | Progenitor |
| `Zerk` | Berserk |

Use the skill names you see in game (Armor, Mortar, …). They're converted to their XML ids (`armored`, `besiege`, …) using `skills_set.xml`. Typing the XML id works too.

## How scaling works

The values you type are the **max** values. Lower levels and lower fusion tiers get a percentage of them. There are two ways to work out that percentage, chosen by `<Scaling><Mode>` in `config.xml` and by [SCALE comments](#scale-comments) in the update file.

For both:

- Applies to attack, health, skill values and target counts (`n`).
- **A max of 0 stays 0** at every level (e.g. 0 attack, `Rally 0`).
- Anything else is rounded (see below), with a minimum of 1.
- **Not** scaled: delay, cooldowns, factions, `all`, and the skills chosen for Enhance/Evolve.
- The console prints which scaling each card used.
- If you need exact values at specific levels, run the tool, then hand-edit those levels in the output.

### Autostats (the original behaviour)

Counted down from the top tier using `<AutoStats>`. With the defaults (15 across, 5 between), for a card with three fusion tiers:

| Tier | Max level | Level 1 |
|---|---|---|
| 3 | 100% | 85% |
| 2 | 80% | 65% |
| 1 | 60% | 45% |

Results round **down**.

### Tiered

Used when `<Mode>` is `tiered`, or after any SCALE comment other than `DEFAULT`. Each fusion level has its own range: level 1 of the tier gets the first number, the tier's max level gets the second, and the levels between are spread evenly.

| Card | Default range (% of max) |
|---|---|
| Fusion level 0 (base card) | 50 – 60 |
| Fusion level 1 | 60 – 80 |
| Fusion level 2 | 80 – 100 |
| Summoned card (every tier) | 50 – 100 |

- Each card uses the range for **its own fusion level**, read from the top card's `<fusion_level>` (none = 0) and counting down the chain. So a lone Fusion 2 card such as Revenant gets 80–100, and a normal three-card chain gets 0, 1, 2.
- **Four-stage commanders** (Epic, Legendary, Fusion 1, Fusion 2, e.g. Malika / Malika / Vengeful Malika / Insurgent Malika): the last three stages are scaled and the **first stage is left unchanged** (the console says so). To scale it too, give four ranges (`FusionLevel0` .. `FusionLevel3` in `config.xml`, or four in `// SCALE:`): the first is then for that extra lowest stage, and the last three stay fusion levels 0, 1, 2.
- A **summoned card** is one that comes right after a `---` in the update file, or one in set 9500.
- Results round to the **nearest** whole number (halves round up).

Example: Pure Benediction with 200 health and 3 levels per tier.

| Card | Level 1 | Level 2 | Level 3 |
|---|---|---|---|
| Benediction | 100 | 110 | 120 |
| Holy Benediction | 120 | 140 | 160 |
| Pure Benediction | 160 | 180 | 200 |

### SCALE comments

A comment starting with `SCALE:` changes the scaling for every card that starts after it, until the next SCALE comment. If it's on a card's name line, that card is included. Not case-sensitive; `%` signs are optional.

| Comment | Effect |
|---|---|
| `// SCALE: 50..60, 60..80, 80..100` | Tiered. Fusion levels 0, 1, 2 use these ranges; summoned cards keep the `Summoned` range from `config.xml`. |
| `// SCALE: 50..100` | Tiered. One range for every card, summoned cards included. |
| `// SCALE: 50..60, 60..80, 80..100, SUMMON 50..100` | Tiered, and also sets the summoned-card range. |
| `// SCALE: DEFAULT` | Back to whatever `config.xml` says. |

A SCALE comment the tool can't read stops the whole run **before anything is changed**, and says which line is wrong.

## Skill order

Every card's skills (buffs and new cards) are written in COMDEV's standard order, the one CardBuilder uses: on-play skills first, then flying, evade, revenge/payback, tribute, absorb, barrier, stasis, armored, wall, allegiance, avenge, scavenge, subdue, on-attacked skills, counter, corrosive, poison, inhibit, sabotage, disease, bravery/valor, summon, evolve, enhance, overload, rush, fortify/mend, heal, protect, entrap, rally, enrage, enfeeble, strike, jam, sunder/weaken, besiege, mimic, legion, coalition, venom, pierce, hunt, drain, leech, berserk, mark, flurry, refresh, and on-death skills last. Skills the table doesn't know go at the end. When the order changes, the console says so:

```
  Skills reordered: stasis, legion, enrage (on attacked)  ->  stasis, enrage (on attacked), legion
```

To keep the order you typed for some cards, put a directive above them. It applies to every card after it, until the next one:

| Comment | Cards below it |
|---|---|
| `// REORDER: TRUE` | skills put into standard order |
| `// REORDER: FALSE` | skills kept in the order typed (the console still says what the standard order would be) |
| `// REORDER: AUTO` | back to `<ReorderSkills>` in config.xml (default: reorder) |

`REORDERSKILLS` works the same as `REORDER`, `// REORDER` on its own means `TRUE`, and brackets are allowed (`// [REORDER: FALSE]`).

## Cooldown (c), targets (n) and set 4750

These apply to buffs. Skill values (`x`), attack and health are scaled as described above; `c` and `n` are not.

**Cooldown `c`** (Jam and Flurry, "every c"). `c` = 1 is the same as no `c`.
- If the update's `c` is the same as the card's current `c` (at the top card's max level), every level keeps the `c` it has now. The exception is a `c` that is the same on every level of the chain: it gets the countdown below.
- If it's different, it counts down evenly over the whole chain, from `c`+4 at the base card's level 1 to the new `c` at the top card's max level, so no level or fusion is worse than the one before. `every 2` on a three-card chain gives 6 6 6 5 5 5 | 5 4 4 4 4 3 | 3 3 3 2 2 2; on a single 6-level card, 6 5 4 4 3 2.

**Targets `n`** (Jam, Overload, Enrage, Evolve, ...). `n` = 1 is the same as no `n`.
- If the update's `n` (or `all`) is the same as the card's current one, every level keeps what it has now.
- If it's different, the "n-3" ladder is used. Counting cards from the top of the chain, the top card has `n`-1 on its levels and `n` on its last two levels, the card below `n`-2 and `n`-1, and so on, never below 1. `all` counts as 5, so 5 and up become `all`:

| Update | Base card | Fusion 1 | Fusion 2 |
|---|---|---|---|
| `Jam 2` | 1 1 1 1 1 1 | 1 1 1 1 1 1 | 1 1 1 1 2 2 |
| `Jam 3` | 1 1 1 1 1 1 | 1 1 1 1 2 2 | 2 2 2 2 3 3 |
| `Jam 4` | 1 1 1 1 2 2 | 2 2 2 2 3 3 | 3 3 3 3 4 4 |
| `Jam all` (was a number) | 2 2 2 2 3 3 | 3 3 3 3 4 4 | 4 4 4 4 all all |

  Switching between one target and `all` is a change too, so `Rally` → `Rally all` gets the ladder (2 2 2 2 3 3 / 3 3 3 3 4 4 / 4 4 4 4 all all), and `Strike all` → `Strike` gives one target on every level. A skill new to the card counts as changed.

The console says which rule each skill got, e.g. `jam: c 3 -> 2, c+4 rule` or `jam: n unchanged (2), each level keeps its current n`.

**Set 4750** is retired: a buffed card in set 4750 is moved to set 4500 (the console says so), unless `// SET: 4750` is above it in the update file.

## Moving a chain's base set (BASESET)

To move the fusion level 0 card of a chain to another set (e.g. between sets 4500 and 4750), name any card in the chain and the new set. Either form works, anywhere in the update file:

```
// BASESET: Ikadri Rex, 4500
// BASESET: Colossal Monstrosity, 4750

Vizier's Gaze // BASESET: 4500
Exicon Vanisher // BASESET: 4750
Roadrunner[34139] // BASESET: 4500
```

- Names aren't always unique, so a card can be given as `Name[id]`, with the id of any of its levels. The id must belong to a card with that name.
- If a name without an id matches several cards, nothing is changed for that line, and the console lists each card and its base card so you can pick one:
  ```
  Failed BASESET Malika: 2 cards are named "Malika" (line 3). Add the id, e.g. "Malika[1007]". The cards and their base cards:
    Malika[1007]:  Malika[1007]
    Malika[26494]:  Malika[1007]
  ```

- Only the base card's `<set>` changes; nothing else on any card is touched.
- These lines are never part of a card, so they can sit next to each other or between cards.
- They are applied after the buffs, so `// BASESET: ..., 4750` wins over a buff's automatic 4750 → 4500, and a chain can be buffed and moved in the same run.
- The console lists each one, e.g. `Ikadri Rex: base card Ikadri [12345] set 4750 -> 4500.`, or says the card is already in that set.
- A name that can't be found, or a chain whose lowest card isn't fusion level 0 (e.g. a Base Fusion made from several cards; name the fusion level 0 card then), is listed with the failed cards.

## Mission cards (MISSION)

For campaign or mission enemies made by buffing existing cards (usually set 6000 NPC cards), tuned with MissionBuilder:

```
// MISSION: CAP 5
Goreus
Xeno Vindicator
27/50/4
Summon Pherian OnPlay
Armor 21
Subdue 21

// MISSION: CAP 6 STEP 0.5        // a 10-level card
Delphi of the Pantheon
Righteous Mythic Structure
161/0
...

// MISSION: OFF                   // back to normal buffs
```

- The values typed are the tuned **6-level design**, the numbers in MissionBuilder's `tuned_prototype.txt` (its level 6), not the capped values.
- `CAP n` is the highest mission level the card is used at. It becomes the card's top game level, and each game level below is `STEP` mission levels lower (default 1). So a 6-level card with `CAP 5` has game levels 1..6 = mission levels 0..5, and the campaign uses game level = mission level + 1.
- Every level is built with **CardBuilder's mission rules** at its mission level L, so the game cards match what MissionTuner and the campaign sim tested:
  - attack, health and skill values: typed × (0.5 + 0.5 (L − 1) / 5), rounded **up** (0 stays 0, never below 1);
  - `n` and `all` stay as typed on every level (no n-3 ladder), except Jam `n`, which rises from 1 at L1 to the typed `n` at L6;
  - Jam `c`: typed `c` + (6 − L) (`every 1` means no `c`, as in CardBuilder); Flurry `c`: typed `c` + 4 at L1 down to the typed `c` at L6; Flurry `x` stays as typed;
  - **Summon** of another MISSION card in the same run picks that card's level at the same mission level, or its top level if that is lower (a card stepped down on Hard has a lower cap than its summoner);
  - line 2's rarity word (Common … Mythic) is written to the card. Line 2 is ignored for normal buffs.
- Mission levels below the lowest one used carry on down the same line (they're there only because the card has 6 levels).
- Single cards only: a card in a fusion chain fails.
- A card whose levels must have **different skills** (e.g. the links of a summon chain such as Scrapformer or Kalihmah's Artery) can't be written as a buff; write its XML by hand.

## Mass nerf poison

Set `<Operation>massnerfpoison</Operation>`. Every card whose max level has Poison gets Poison multiplied by `<Factor>` on every level, rounded **up**. The update file isn't used. The XMLs are changed in place, as above.

## Gotchas

- Line 2 must exist even though it's ignored; skipping it makes the tool read your first skill as stats.
- Card names (line 1) are matched exactly. A name shared by several cards fails until you add `[id]`. A typo fails the card with *"Can't find a card named …"*, and suggests the right name if only the capitals are wrong.
- A card that fails is left exactly as it was in the XMLs, along with every fusion tier the tool found for it. Fix the update file and run that card again.
- A card can only be updated once per run. If a later card shares fusion tiers with an earlier one (e.g. Pure Benediction, then Holy Benediction), the later one fails without changing anything. Do them in separate runs.
- `Jam 4` is four targets, not "every 4".

## New cards

New cards are built the way **CardBuilder.ps1** (player mode) builds them: same input format, same level curves, ids, recipes and pictures. The output was checked against CardBuilder on the same input. PowerShell isn't needed.

### New or buff?

A block is a **new card** if it has a `Picture:`, `Replace Picture:`, `Upgrades:`, `Set:` or `Fusion Recipe:` line (every new card needs `Picture:`). Anything else is a buff. To say it outright for the cards that follow:

| Comment | Effect |
|---|---|
| `// NEW: TRUE` | the cards below are new cards |
| `// BUFF: TRUE` | the cards below are buffs |
| `// NEW: AUTO` | back to deciding from each card's lines |

`// NEW` and `// BUFF` on their own work too. New cards are built before the buffs, so a buff or a summon in the same file can refer to a new card.

### The card block

```text
Nexor's Eye                      // name, or "A / B / C" for a fusing chain
Xeno Vindicator                  // Faction Rarity [Structure] [Fusion0|1|2]
17/30/2                          // attack/health/cost   (Structure: health/cost)
Evade 5                          // skills, in any order
Avenge 17
Leech 22
Upgrades: 5                      // optional, default 5 (= 6 levels). Chain: 3 / 5 / 0
Set: 9500                        // optional, this card's set
Fusion Recipe: Card A[12345], Card B[23456]     // optional
Picture: tick_lv3:137            // REQUIRED: file[:bundle]
Replace Picture: Old Card[4321]: other_lv1:99   // optional, repeatable
```

- Factions: Imperial, Raider, Bloodthirsty, Xeno, Righteous, Progenitor. Rarities: Epic, Legendary, Vindicator, Mythic.
- `Commander` or `Dominion` on line 2 builds a Structure, with a warning that it needs editing by hand (COMDEV doesn't create player Commanders or Dominions).
- Order: skills and `Upgrades:`/`Set:` first, then `Fusion Recipe:`, then `Picture:`, then `Replace Picture:` lines. Nothing else may follow `Picture:`.
- `// SET: n` between cards sets the set for the new cards after it. Otherwise the set is `<NewCards><SetId>` (2500), or the card's own `Set:` line.
- Comments, blank lines, `---`, spaces and capitals work as for buffs.

### Numbers are the ceiling

The attack, health and skill numbers are for the card's highest tier at max level. Every level gets a share of them, rounded **up** (0 stays 0). Cost is never scaled.

| Card | Level 1 .. max level |
|---|---|
| Fusion 2, or a card with a `Fusion Recipe:` | 80% .. 100% |
| Fusion 1 | 60% .. 80% |
| Fusion 0 | 50% .. 60% |
| Standalone / summoned (no recipe, no `FusionN`) | 50% .. 100% |

A chain `A / B / C` is tiers 0, 1 and 2 (two names = tiers 1 and 2), and each later card gets a recipe of 2x the previous card's max-level id. A one-level card (`Upgrades: 0`) gets the curve's first value (e.g. 50% for a standalone card). `// SCALE:` comments only affect buffs.

### Skills on new cards

Mostly the same as [buffs](#skill-syntax), with CardBuilder's rules:

- Most skills: `<Skill> [n | all] [faction] <value>`, e.g. `Sunder 3 15` (3 targets), `Protect all Righteous 25`. Only mend/fortify, heal, protect, entrap, rally, enrage, evolve, enhance, overload and rush can carry a faction.
- `Jam [n | all] [every c]`: c counts **down** from c+4 at level 1 to c at max; n counts **up** from 1 to n. In a chain, c runs over the whole chain and n uses the n-3 ladder, as for buffs (e.g. `Jam 3 every 2`: c 666555 544443 333222, n 111111 111122 222233; `Jam all`: n 222233 333344 4444,all,all). `Flurry [x] [every c]`: x stays the same at every level.
- `Enhance [n | all] <skill> <value>`, `Overload [n | all] [faction]`, `Evolve [n] <skill> [to] <skill>` (no `all` on new cards).
- `Summon <card name>`: a card in this file or an existing card. Level N of a single card summons level N; over a chain the summoned card's levels are spread evenly.
- `Wall`, `Flying`: no value. Triggers can be written as for [buffs](#triggers).
- Skills are put in COMDEV's standard order for you (the console says so), unless `// REORDER: FALSE` applies. See [Skill order](#skill-order).
- A card is **not** built if it has a skill twice (Mortar and Besiege are the same skill; Siege is a different one), or both of Payback/Revenge, Valor/Bravery, Mend/Fortify, Weaken/Sunder, Poison/Venom, Siege/Mortar, Pierce/Rupture or Swipe/Drain.

### Ids, recipes and pictures

- Ids come from the "Lowest ID available" header in `cards_section_21.xml` (`<NewCards><SectionFile>`). Each card takes `Upgrades`+1 ids in a row from the Assault or Structure pool, and the header is moved on.
- The new cards are added at the end of that section file, between `<!-- label -->` and `<!-- End of label -->` comments.
- Recipes are added to `fusion_recipes_cj2.xml` the same way; the rest of that file is left exactly as it was.
- `Fusion Recipe:` resources must be **max-level** ids. You get a warning when an id is a base id, isn't found, or mixes the Base Fusion and Chain families.
- `Replace Picture:` changes the base picture (and bundle, with a DOUBLE CHECK warning) of that existing card. To find free pictures and the `Replace Picture:` lines to go with them, run CardBuilder's `GetAvailablePictures.ps1`.

### Safety checks

Because the XMLs are changed in place:

- A new card whose name already exists is **not built**, so running the same update file twice can't add the cards twice. (To start over, re-download the XMLs.)
- If any id it would use is already taken, **no new cards are built**: the header is out of date.
- A `Summon` of a card that isn't in the file or the game data fails the card, instead of writing `card_id="PENDING"`.
- A card that fails takes no ids, and the cards after it still build.

Not supported: mission cards (CardBuilder `-UseMissionSet`), real Commanders and Dominions, and finding pictures (use `GetAvailablePictures.ps1`).

## Review page

After every run the tool writes `review.html` into that run's results folder and opens it in your browser (turn that off with `<OpenReviewPage>false</OpenReviewPage>`). It's the Card XML Viewer showing only the cards this run **changed** or **created**, each compared with the same card from before the run.

A card that breaks a rule gets a ⚠ next to its name, and the cell at fault (a level's HP, a skill, the cost, an id) gets one too. **Hover over a ⚠ to see why.** Amber is worth a look; red is almost certainly wrong.

| Check | Flags |
|---|---|
| Skill count | Not 3 skills at max level (a heads-up only: some cards have more or fewer) |
| Ids and levels | Level ids not one per level in a row; levels out of order; a missing id |
| Values by level | Attack, HP, or a skill's x or n **drops** between levels, or one level sticks out (a big jump then a dip); a cooldown (c) going **up** |
| Cost | Outside 0–4 |
| Compared with before the run | A skill the card had is gone, and which new skill seems to have replaced it (same slot, or the next new skill when the number of skills didn't change), or *nothing new took its place* (catches a skill left out of the update file by mistake); cost changed (from and to); upgrade levels lost; name changed |
| Skills | A level that lists its skills but leaves one out; the same skill twice; two skills that never go on one card (Payback/Revenge, Valor/Bravery, Mend/Fortify, Weaken/Sunder, Poison/Venom, Siege/Mortar, Pierce/Rupture or Swipe/Drain); a faction on a skill that can't carry one; `all` and `n` together; a Summon with no real card id; skills not in COMDEV's standard order on any level (with the order they should be in) |
| Card kind | Id range says Structure but the card has attack, or Commander but it has attack or cost; no picture; no health at level 1 |
| Fusion recipes | A resource that isn't the max-level id; a 2x-fused card whose level 1 is weaker than the max level of the card it's fused from |

Filters at the top: **Only cards with warnings** and **Only changed cards**.

### The viewer on its own

`CardXmlViewer.html` (next to the exe) is the same page for any XML files:

1. **Open XML File(s)**: for example a `cards_section` file after an update.
2. **Compare with before…**: the same file from before the update (for example a fresh TUO download you kept). Changed cards get a CHANGED badge, lost skills or levels are flagged, and **Only changed cards** shows just those.

This works for files changed by any tool, including older versions of this one.

## Changes in 1.9.0

- **`// MISSION: CAP n`**: buffs for mission and campaign enemies, built with CardBuilder's mission rules and capped at the highest level used. See [Mission cards](#mission-cards-mission).
- **`Name[id]` for buffs and Summons**: a buff or Summon whose name matches several cards now fails with the list of ids, instead of silently using the first one.
- `Sunder 3 11` (and Strike, Weaken, Siege, Mortar, Enfeeble): a number before the value is the number of targets (`n`).

- **Cooldown and targets on buffs**: an unchanged `c` or `n` keeps the card's own per-level values; a changed `c` uses the `c`+4 rule and a changed `n` the n-3 ladder. Before, the typed `c` was copied to every level and `n` was scaled like a skill value. See [Cooldown (c), targets (n) and set 4750](#cooldown-c-targets-n-and-set-4750).
- New-card chains: Jam/Flurry `c` now runs over the whole chain and Jam `n` uses the n-3 ladder, instead of restarting on each card, so no level or fusion is worse than the one before.
- **`// BASESET:`** moves the fusion level 0 card of a named card's chain to another set. See [Moving a chain's base set](#moving-a-chains-base-set-baseset).
- **`all="1"` or nothing:** the tool never writes `all="0"`, and removes every `all="0"` it finds in the card files it saves (the console gives the count). Other game tools read any `all` as `all="1"`.
- **Set 4750 → 4500** on buffed cards, unless `// SET: 4750` applies.
- New cards keep `Siege` as Siege; it used to be turned into Mortar (Besiege), a different skill.
- Skills that never go on one card now also include Poison/Venom, Siege/Mortar, Pierce/Rupture and Swipe/Drain (new cards and the review page).

## Changes in 1.8.0

- **Review page**: `review.html` opens after every run with the changed and new cards, their before versions and rule checks. `<OpenReviewPage>` turns the automatic opening off.
- The Card XML Viewer is included as `CardXmlViewer.html`, with the same checks and a **Compare with before…** button.
- **Tiered scaling fix**: each card uses the range for its own fusion level (from the top card's `<fusion_level>`), so lone Fusion 2 cards (e.g. Revenant) get 80–100 instead of 50–60, and Base Fusion pairs (e.g. Stag Beetle → Forsaken Beetle) get 60–80 / 80–100. Four-stage commanders leave their first stage unchanged unless four ranges are given.
- Standard folders under the main folder: `data` (update files), `results` (one folder per run) and `logs` (one log per day, runs appended). Set in `<Folders>`.
- **Cleanup**: data, results and logs older than `<CleanupMonths>` (3) months are deleted at the start of each run.
- **Skill order**: skills are put into COMDEV's standard order on buffs too (new cards already were). `<ReorderSkills>` and `// REORDER: TRUE | FALSE | AUTO` (or `REORDERSKILLS`) control it.
- Review checks: a gone skill says what replaced it, cost changes show from and to, and the skill-order check covers every level and says what the order should be.
- `config.xml` is found in the current folder or next to the exe; relative paths in it start at its folder. "Press any key" no longer crashes when the input is redirected.

## Changes in 1.7.0

- **New cards**: complete player cards built in the same run as buffs, ported from CardBuilder.ps1 and checked against it.
- `// NEW: TRUE`, `// BUFF: TRUE`, `// NEW: AUTO` and `// SET: n` comments.
- Differences from CardBuilder: `Upgrades: 0` on a single card makes one level (CardBuilder makes 6), and names with `&` or `<` are written as valid XML.

## Changes in 1.6.0

- Comments: `//` to end of line.
- Cards can be separated by any number of blank, comment and `---` lines.
- `---` marks a summoned card, with a warning if the card before doesn't summon it.
- Skills, factions, keywords and triggers are no longer case-sensitive.
- Triggers can be written at the start or end of a skill line.
- Evolve works (it couldn't be parsed before); `to`/`into` are optional.
- Commander health can be written as `1200HP`.
- Unknown skills or words fail the card with a clear message, instead of writing bad XML or silently dropping a trigger.
- Fixed `Prog` turning `Progenitor` into `Progenitorenitor`.
- Summon card names containing a skill name (e.g. "… Mortar …") now work.
- Windows and Unix line endings both work in the update file.
- New **tiered scaling** option (`config.xml` `<Scaling>`), with per-fusion-level and summoned-card ranges.
- `// SCALE:` comments change the scaling for the cards that follow.
- A max value of 0 stays 0 at every level (it used to become 1).
- A card that shares fusion tiers with an earlier card in the same run now fails cleanly; before, the shared tiers were left half-changed.
- **A card that fails is no longer left half-changed.** Before, a failed card could lose all its upgrade levels and get new stats with old skills, and that was saved if any other card in the same `cards_section` file was updated.
- A card name that isn't found now fails and is listed, instead of being silently skipped (this happened with trailing spaces on the name line).
- Skill lines that can't be read now say which line.
- The summary counts cards as well as files ("15 cards updated in 10 files"); before, "10 updated" was the number of files.

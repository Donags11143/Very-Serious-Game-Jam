# Game Design Document (GDD)

> Compiled from team chat logs, the shared basic-info notes, and the team's sketches/Milanote board. Items still marked **TBD**, **(optional)**, or **(?)** were undecided or speculative in the source material and are flagged as such — nothing here has been invented beyond what the team provided.

**Game Jam Theme:** Spin to Win

---

## 1. Basic Info

| Field | Detail |
|---|---|
| Game Name | TBD |
| Genre | Resource Management |
| Players | Single Player |
| Art Style | Animal Crossing "blobbiness"; animal characters (hamsters) with some 2D elements |
| Music Style | Undertale |
| Sound Style | TBD |
| Camera | Third person, **fixed** |
| Platform | PC |
| Engine | Unity |
| Language | C# |

**Setting:** A little laundry shop. Money is laundered (cleaned) here — washing machines, a cash machine, laundry pile, magazines, and potted plants appear in the layout sketches.

---

## 2. Core Concept & Loop

You have **7 days to pay off your debt**. You run a laundry shop as a front, take in dirty money, clean it, and manage your suspicion level so you don't get caught.

**Three resources to manage:**

- **Dirty Money**
- **Clean Money**
- **Suspicion (Sus)**

**Resource flow:**

- Dirty money → raises suspicion
- Dirty money → (clean) → Clean money
- Clean money → lowers suspicion
- Clean money → spent on upgrades

---

## 3. Gameplay Structure

### Day Cycle
- 7 days total to pay off the debt.
- Doing legitimate tasks (mopping / cleaning / laundry) lowers suspicion.
- You earn money from different things throughout the day.
- **Dirty money raises suspicion at the beginning of the day.**
- Dirty money drop-off happens at the **start of the night cycle**.

### Night Cycle
- Cleaning money.
- Money-cleaning **mini-games** — the amount of money washed is determined by how well you perform in the games.

### Clock
- 24-hour clock system.
- Add AM/PM as well if it isn't too hard. *(discussed, conditional)*

---

## 4. Mechanics

### Ways to Get More Money
- **Giving dirty money as change (?)** → +clean money, **++sus** *(marked with a question mark in source — undecided)*
- **Run the shop** → +clean money, −sus
- **People come in and ask you to wash money** → +dirty money, +sus
- **Cleaning the lump sum of dirty money given at night** → ++dirty money converts to ++clean money

### Ways to Lower Sus
- Bribe cops
- Run the store (do regular tasks)

### Events
- High suspicion causes events to happen more often.
- More dirty money → more criminals in the shop → ++sus

---

## 5. Easter Egg / Secret (Tentative)

Discussed but not confirmed:
- The cash machine / laundry can contain a sock (socks are "valuable").
- Click it four times to enter "sock mode" where **socks become the currency**.
- Socks as collectibles (?) — possibly collect a whole outfit, needed for some secret thing. *(team agreed it was a fun idea but left it as "maybe")*

---

## 6. Environment & Levels

Quick level sketches from the board:
- **Laundry** (laundromat interior — rows of washing machines)
- **Car Wash**

**Laundry shop layout (from sketch):** rows of washing machines, a cash machine, a laundry pile, magazines, potted plants, and seating — with an "object of interaction" being the washing machines themselves.

---

## 7. UI & Screen Flow

### HUD (in-gameplay)
- Three resource displays: **Dirty**, **Clean**, **Sus**
- **Day counter**
- **Debt counter**
- All HUD elements read from **GameManager**.
- Also planned: a menu and something to track money.

### Screen Flow (Prototype)
> Note from the board: this screen-flow prototype can start early.

- **Splash** (team logo) → **Title Menu**
- **Accounts Menu** *(optional — player's name)* ↔ Title Menu
- **Title Menu** → Credits / Settings / **Levels Menu**
- **Levels Menu** → **Gameplay**
- **Gameplay** ↔ **Pause Menu** (Save / Exit) → Quick Settings, or back to Title Menu
- **Gameplay** → **Win / Game Over** → **End Screen (?)**

---

## 8. Camera

- Top-down view with a **fixed** camera, in the style of Animal Crossing.
- The camera stays still — at most it turns, zooms in, or moves slightly.
- It does **not** follow the player everywhere — only if the player moves to the front of the shop or further from the camera's position (camera follows horizontally in that case).
- Implemented with **Cinemachine** (part of the player-movement system).
- Camera scope/scene size is not the top priority and depends on how big the scene ends up being.

---

## 9. Team Systems & Ownership

The project is split into **5 systems**, each on its own pre-made branch:

| System | Owner | Notes |
|---|---|---|
| Player Movement | Mnzagd | Includes the Cinemachine camera |
| Day–Night Cycle | Aquablue | 24h clock; AM/PM if feasible |
| Shop Interactions | — | |
| Minigames | TBD | Donags will take it if no other programmer does; not a priority to start yet |
| UI (+ Audio) | purple | UI plus all music and sound effects in the same branch |

- **Donags** is coordinating: maintains **GameManager**, reviews and merges PRs.
- **jorotyn** is still picking a system.

---

## 10. Workflow & Conventions

- Each person works on **their own system, on their own branch**.
- **Everything reads from GameManager** — if you need a new method, ask Donags to add it.
- **No one touches another person's folders or branch.**
- Build what you need in the **prefabs folder**.
- There's a **test scene** to test your work — **rename it to your system** to avoid merge conflicts.
- **Do not work on `main`.**
- **Merge daily** to keep things smooth.
- Push your branch and **open a Pull Request**; Donags reviews and merges.
- **Naming conventions:** PascalCase for scripts/classes, camelCase for variables.

---

## 11. Prototype Task List (from board)

- [ ] Make prototype design doc
- [ ] Make basic level
- [ ] NPCs
- [ ] Abilities
- [ ] Text
- [ ] Things
- [ ] UI

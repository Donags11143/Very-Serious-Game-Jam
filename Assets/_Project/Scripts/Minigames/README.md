# Chemical Cleaning Minigame

The first laundering minigame. The player drags a dirty cash bill through three chemical zones in the
order **Chem 1 → Chem 2 → Chem 3** to clean it. It plugs into the existing shop seam
`WashingStationInteractable → LaunderingMinigameLauncher` and never touches the shared input system —
all interaction is Unity UI pointer/drag events.

## Scripts (`Assets/_Project/Scripts/Minigames/`)

| Script | Responsibility |
| --- | --- |
| `ChemicalType` | Enum for the three chemicals (`Chem1=1, Chem2=2, Chem3=3`; values map to the bill stage they satisfy). |
| `ChemicalCleaningMinigameLauncher` | `Shop.LaunderingMinigameLauncher` subclass. Shows the panel, starts a session, then hides the panel and relays the result to the player. Assign this to `WashingStationInteractable.minigameLauncher`. |
| `ChemicalCleaningMinigameController` | Owns session state: money chunking, current bill/stage, success/fail resolution, summary. |
| `DraggableCashBill` | The draggable bill (`IBeginDragHandler`/`IDragHandler`/`IEndDragHandler`). Follows the mouse and shows its stage via colour + label. |
| `ChemicalDropZone` | A chemical container (`IPointerEnterHandler`/`IPointerExitHandler`). Reports the bill entering, once per entry. |
| `ChemicalCleaningResult` | Immutable session summary (bills cleaned/failed, money laundered, suspicion added). |

## How it works

* The bill sets `CanvasGroup.blocksRaycasts = false` while dragged, so the zones underneath receive the
  pointer-enter events.
* A zone fires **once per entry** (a pointer-exit is required before it can fire again), which stops a
  stationary bill from re-triggering every frame.
* The correct next chemical advances the bill (and cleans it on the third). Any other chemical botches it.
* After a bill resolves (cleaned or ruined), input is locked until the player releases and starts a fresh
  drag — a held drag cannot carry over into the next bill. Releasing mid-sequence leaves the bill where it
  was dropped (the start position is only restored when a new bill begins).
* On a cleaned bill the controller calls `GameManager.Instance.WashMoney(amount)`; on a botched bill it
  calls `GameManager.Instance.AddSuspicion(suspicionPerFailedBill)`. `GameManager` is never modified. A
  botched bill's cash is **not destroyed** — only suspicion is added, so the dirty money stays in the pool
  and can be attempted again on a later visit. (To instead consume failed cash you would need a new
  dirty-money-removing method on `GameManager`; that is deliberately not done — see the change notes.)
* While the minigame is open the triggering player is frozen (movement + interaction disabled, toggleable
  via `freezePlayerWhileOpen` on the launcher). A **Leave** button abandons the session early, crediting
  whatever was cleaned so far and returning control to the shop.

## Money chunking (controller tunables)

* `maxBillValue` (default 100), `maxBillsPerSession` (default 8, 0 = unlimited), `suspicionPerFailedBill` (default 5).
* Dirty money is split into as many `maxBillValue` bills as possible plus a remainder bill; no bill exceeds
  the max and the total never exceeds the dirty money available. e.g. 250 → 100/100/50, 105 → 100/5, 80 → 80.
* At most `maxBillsPerSession` bills are produced per visit so a big pile of dirty money can't spawn an
  endless session. Any money beyond the cap simply stays dirty and is re-chunked the next time the player
  uses the station (or set the cap to 0 to process everything in one go). The **Leave** button still exits early.
* `randomizeChemicalPositions` (default on): the three zones swap among their original slot positions for
  each new bill, so the player must read the labels rather than memorise the layout. Shuffling slots (rather
  than free placement) keeps the zones non-overlapping and on-screen. Turn it off to keep a fixed layout.

## Prefab & scene wiring

A ready-made prefab lives at **`Assets/_Project/Prefabs/Minigames/ChemicalCleaningMinigame.prefab`**. It is
already wired into `Assets/_Project/Scenes/Test/TestMinigamesScene.unity` (instance under the `Canvas`,
hidden by default; all washing stations point their `minigameLauncher` at its launcher).

To add it to another scene:

1. Drag the prefab under a **Screen Space – Overlay** `Canvas`. Leave the root **inactive** (it shows itself).
2. Ensure the scene has an **EventSystem** with an **`InputSystemUIInputModule`** (this project is new
   Input System only — a legacy `StandaloneInputModule` will throw at runtime).
3. On each `WashingStationInteractable`, set **`minigameLauncher`** to the prefab instance's
   `ChemicalCleaningMinigameLauncher`.

The minigame does not pause the player; if that is desired later, disable the player's controller in
`StartLaundering`/`HandleSessionFinished` rather than changing shared input code.

---

# Painting Bills Minigame

The second laundering minigame. A dirty bill appears with several stains on it; the player holds the left
mouse button and drags the **brush** over each stain to paint it clean. Cleaning **every** stain before the
per-bill **timer** runs out launders that bill via `GameManager.WashMoney`; running out of time botches it and
calls `GameManager.AddSuspicion` (the bill's cash is not destroyed — it stays dirty for another attempt). Like the chemical minigame it plugs into `WashingStationInteractable →
LaunderingMinigameLauncher` and never touches the shared input system — the brush reads the pointer through
the new Input System's `Mouse.current`, and overlap is resolved with `RectTransformUtility`.

## Scripts (`Assets/_Project/Scripts/Minigames/`)

| Script | Responsibility |
| --- | --- |
| `PaintingBillsMinigameLauncher` | `Shop.LaunderingMinigameLauncher` subclass. Shows the panel, freezes the player, starts a session, then hides the panel and relays the result. Assign this to `WashingStationInteractable.minigameLauncher`. |
| `PaintingBillsMinigameController` | Owns session state: money chunking, current bill, per-bill timer, the active-stain registry, success/fail resolution, summary. Resolves brush strokes against the stains. |
| `PaintableBill` | The bill. Groups its `PaintableDirtyPatch` stains, exposes them, and shows the bill state (Dirty / Clean! / Botched!) via colour + label. The one bill object is reused for every chunk. |
| `PaintableDirtyPatch` | One stain. Tracks `cleanProgress` over `cleanDuration`; fades/recolours/shrinks as it cleans. Provides `ContainsScreenPoint` and `AddCleanProgress`. No session logic, no input. |
| `PaintingBrush` | The cursor. Follows the mouse and, while the left button is held and the controller is accepting paint, reports a stroke each frame. Reads `Mouse.current`, not the shared input asset. |
| `PaintingBillsResult` | Immutable session summary (bills cleaned/failed, money laundered, suspicion added). |

## How it works

* The **brush** (`PaintingBrush`) reads `Mouse.current` each frame, follows the cursor with
  `ScreenPointToWorldPointInRectangle` (render-mode agnostic), and while the left button is held forwards a
  stroke to the controller. It never raycasts, so painting works regardless of which UI sits on top — its
  Image has `raycastTarget` off.
* `PaintingBillsMinigameController.ApplyPaintAt` walks the active stains **back-to-front**, and for each one
  the cursor is over (`RectTransformUtility.RectangleContainsScreenPoint`) it adds progress. A stain that hits
  100% reports `NotifyPatchCleaned`; back-to-front iteration lets a stain remove itself mid-stroke safely.
* Each stain cleans over `cleanDuration` (default **1.2s** of brushing), lerping colour + alpha (and
  optionally shrinking) so it visibly fades out.
* **Failure condition: a per-bill timer** (`secondsPerBill`, default **12s**), counted down in `Update` on
  unscaled time. If it hits zero before every stain is clean the bill is ruined.
* On a cleaned bill the controller calls `GameManager.Instance.WashMoney(amount)`; on a botched bill it calls
  `GameManager.Instance.AddSuspicion(suspicionPerFailedBill)`. `GameManager` is never modified. A botched
  bill's cash is **not destroyed** — the dirty money stays in the pool and can be attempted again later.
* After a bill resolves, painting is locked and the next bill appears after `betweenBillsDelay`. When all
  chunks are done a summary is shown (auto-closes after `autoCloseDelay`, or use **Close**). A **Leave** button
  abandons the session early, crediting whatever was cleaned. While open the triggering player is frozen
  (toggle via `freezePlayerWhileOpen`).

## Money chunking (controller tunables)

* `maxBillValue` (default 100), `maxBillsPerSession` (default 8, 0 = unlimited), `suspicionPerFailedBill` (default 5), `secondsPerBill` (default 12).
* Dirty money is split into as many `maxBillValue` bills as possible plus a remainder bill — identical rule to
  the chemical minigame (250 → 100/100/50, 105 → 100/5, 80 → 80). No bill exceeds the max and the total never
  exceeds the dirty money available. At most `maxBillsPerSession` bills run per visit (the rest stays dirty for
  next time); the **Leave** button still exits early.

## Prefab & scene wiring

A ready-made prefab lives at **`Assets/_Project/Prefabs/Minigames/PaintingBillsMinigame.prefab`** (root holds
the launcher + controller, hidden by default; contains a play area with the bill, 5 stains, the brush, status
/ timer / stain / bill-info text, a Leave button, and a summary panel with a Close button). It is wired into
`Assets/_Project/Scenes/Test/TestMinigamesScene.unity`: an instance lives under the `Canvas` (hidden), and
**`WashingStation (9)`** points its `minigameLauncher` at it (the other 13 stations stay on the chemical
minigame). To playtest: enter Play, walk to `WashingStation (9)`, press **E**, then hold the left mouse button
and drag over the stains.

To add it to another scene:

1. Drag the prefab under a **Screen Space – Overlay** `Canvas`. Leave the root **inactive** (it shows itself).
2. Ensure the scene has an **EventSystem** with an **`InputSystemUIInputModule`** (needed for the Leave/Close
   buttons; the brush itself uses `Mouse.current` directly). A legacy `StandaloneInputModule` throws at runtime.
3. On a `WashingStationInteractable`, set **`minigameLauncher`** to the prefab instance's
   `PaintingBillsMinigameLauncher`.

---

# Printing Press Minigame

The third laundering minigame. A dirty bill appears at a start position next to a **printing-press bed** with
a highlighted **target zone**. The player **drags** the bill onto the bed, aligns it inside the target, and
**spins the crank** to stamp it. A bill placed within the alignment tolerance prints clean and launders its
chunk via `GameManager.WashMoney`; a misaligned bill — or one whose per-bill **timer** runs out — is botched and
calls `GameManager.AddSuspicion` (the bill's cash is not destroyed — it stays dirty for another attempt). Like
the other two it plugs into `WashingStationInteractable →
LaunderingMinigameLauncher` and never touches the shared input system — dragging uses Unity UI's
`IBeginDragHandler`/`IDragHandler`/`IEndDragHandler`, and the press is driven by a crank the player spins with
the same drag events.

## Scripts (`Assets/_Project/Scripts/Minigames/`)

| Script | Responsibility |
| --- | --- |
| `PrintingPressMinigameLauncher` | `Shop.LaunderingMinigameLauncher` subclass. Shows the panel, freezes the player, starts a session, then hides the panel and relays the result. Assign this to `WashingStationInteractable.minigameLauncher`. |
| `PrintingPressMinigameController` | Owns session state: money chunking, current bill, per-bill timer, alignment grading, success/fail resolution, summary. The crank calls `TryPressCurrentBill`. |
| `PressDraggableBill` | The draggable bill (`IBeginDragHandler`/`IDragHandler`/`IEndDragHandler`). Follows the mouse, stays where released, resets on a new bill, and shows Dirty / Printed! / Botched! via colour + label. The controller toggles its interactable state; it owns no session logic. |
| `PrintingPressTargetZone` | The alignment target on the press bed. Reports the screen-space centre-to-centre distance to a bill (and whether the bill centre is inside the zone) and flashes green/red on result. No session logic. |
| `PrintingPressCrank` | The press control. The player drags around its axle to spin it; a connected handle follows the pointer and every full revolution (in either direction) asks the controller to grade the placed bill. Spin is only accepted while a bill is in play and resets per bill. No alignment or session logic. |
| `PrintingPressResult` | Immutable session summary (bills printed/failed, money laundered, suspicion added). |

## How it works

* The **bill** (`PressDraggableBill`) follows the pointer via `anchoredPosition += delta / canvas.scaleFactor`
  and is left where released. `SetInteractable(false)` (called by the controller when a bill resolves) blocks
  grabbing the spent bill until the next one begins. It never decides outcomes.
* When the player completes a full turn of the **crank**, the controller asks the **target zone** for the
  screen-pixel distance between the bill's centre and the zone's centre (`RectTransformUtility.WorldToScreenPoint`,
  render-mode agnostic). `distance <= alignmentTolerance` prints the bill clean (`<= perfectTolerance` reads
  "Perfect print!"); anything further is a misprint. An optional `requireCenterInsideZone` also gates on the
  bill's centre sitting inside the zone rectangle. The crank tracks **net** rotation, so jiggling back and forth
  cancels out — an actual revolution is required. `degreesPerPress` (default **360**) tunes how far one turn is.
* **Failure conditions:** a misaligned press, and an optional per-bill **timer** (`secondsPerBill`, default
  **10s**, counted down on unscaled time; set it to 0 or less to disable).
* On a printed bill the controller calls `GameManager.Instance.WashMoney(amount)`; on a botched bill it calls
  `GameManager.Instance.AddSuspicion(suspicionPerFailedBill)`. `GameManager` is never modified. A botched
  bill's cash is **not destroyed** — the dirty money stays in the pool and can be attempted again later.
* After a bill resolves, input is locked and the next bill appears after `betweenBillsDelay`. When all chunks
  are done a summary is shown (auto-closes after `autoCloseDelay`, or use **Close**). A **Leave** button
  abandons the session early, crediting whatever was printed. While open the triggering player is frozen
  (toggle via `freezePlayerWhileOpen`).

## Money chunking & alignment (controller tunables)

* `maxBillValue` (default 100), `maxBillsPerSession` (default 8, 0 = unlimited), `suspicionPerFailedBill` (default 5), `secondsPerBill` (default 10).
* Dirty money is split into as many `maxBillValue` bills as possible plus a remainder bill — identical rule to
  the other two minigames (250 → 100/100/50, 105 → 100/5, 80 → 80). No bill exceeds the max and the total never
  exceeds the dirty money available. At most `maxBillsPerSession` bills run per visit (the rest stays dirty for
  next time); the **Leave** button still exits early.
* `alignmentTolerance` (default **40**px) and `perfectTolerance` (default **12**px) grade the placement;
  `requireCenterInsideZone` (default off) optionally also requires the bill centre to be inside the zone.

## Prefab & scene wiring

A ready-made prefab lives at **`Assets/_Project/Prefabs/Minigames/PrintingPressMinigame.prefab`** (root holds
the launcher + controller, hidden by default; contains a play area with the bill, press bed, target zone, the
SPIN crank, a Leave button, status / bill-info / timer / alignment text, and a summary panel with a Close
button). It is wired into `Assets/_Project/Scenes/Test/TestMinigamesScene.unity`: an instance lives under the
`Canvas` (hidden), and **`WashingStation (10)`** points its `minigameLauncher` at it (chemical and painting keep
their own stations). To playtest: enter Play, walk to `WashingStation (10)`, press **E**, drag the bill onto the
target zone, then drag in a circle around the **SPIN** crank to turn it a full revolution.

To add it to another scene:

1. Drag the prefab under a **Screen Space – Overlay** `Canvas`. Leave the root **inactive** (it shows itself).
2. Ensure the scene has an **EventSystem** with an **`InputSystemUIInputModule`** (needed for the bill drag, the
   crank spin and the Leave/Close buttons; this project is new Input System only — a legacy
   `StandaloneInputModule` throws).
3. On a `WashingStationInteractable`, set **`minigameLauncher`** to the prefab instance's
   `PrintingPressMinigameLauncher`.

---

# Fishing Rhythm Minigame

The fourth laundering minigame. A rhythm-style "fishing" round: a fixed sequence of **8 notes** scrolls by, each
tagged **Fast / Normal / Slow**, and the player presses a button on each note as a ring fills to its target
moment. Each press is graded **Perfect / Good / Okay / Miss** by how close it lands; the round's **final accuracy**
scales how much of an allocated pot of dirty money is washed via `GameManager.WashMoney`, and missed notes add
suspicion via `GameManager.AddSuspicion`. Like the other three it plugs into `WashingStationInteractable →
LaunderingMinigameLauncher` and never touches the shared input system — the controller reads `Keyboard.current`
and `Mouse.current` directly through the new Input System.

## Scripts (`Assets/_Project/Scripts/Minigames/`)

| Script | Responsibility |
| --- | --- |
| `FishingRhythmMinigameLauncher` | `Shop.LaunderingMinigameLauncher` subclass. Shows the panel, freezes the player, starts a session, then hides the panel and relays the result. Assign this to `WashingStationInteractable.minigameLauncher`. |
| `FishingRhythmMinigameController` | Owns the whole session: money pot allocation, sequence parsing, the per-note timing/scoring loop, input reading, accuracy→money conversion, the cosmetic fish, the summary and cancel/close. Designed as a single focused controller — the prompt is one reused visual, so no per-note component is needed. |
| `NoteSpeed` | Enum `Fast / Normal / Slow`. A note's speed sets the gap before the next prompt (quarter / half / full note feel). |
| `FishVariant` | Cosmetic data hook: the `FishRarity` enum (`Common/Uncommon/Rare/Legendary`) plus a serializable variant (name, sprite, tint) so the design sketch's fish can be surfaced on the summary. Flavour only — never affects money. |
| `FishingRhythmResult` | Immutable session summary (notes hit/missed, accuracy, money laundered, suspicion added, fish rarity/name). |

## How it works

* On `BeginSession` the controller allocates a **pot** = `min(dirtyMoneyAvailable, maxMoneyPerSession)` (or all of
  it when the cap is 0), then builds the note list by parsing the chosen **sequence string** and repeating it for
  `cycles`.
* A coroutine plays the sequence on **unscaled time**: a short start countdown, then each note in turn. For a note
  the ring fills `0 → 1` over `approachTime`; the **target moment** is when it is full. The controller reads input
  each frame and resolves the note on the first press, or marks a **Miss** once the late edge passes with no press.
* Grading is by absolute distance from the target: `≤ perfectThreshold` = **Perfect**, `≤ goodThreshold` = **Good**,
  `≤ hitWindow` = **Okay**, otherwise **Miss** (this also covers presses that are too early or too late). Each tier
  awards a configurable score; a Miss adds `suspicionPerMiss` immediately (consistent with the other games botching a
  bill) and the cash stays dirty.
* After the note resolves, the controller waits the **gap** for that note's speed (`fastGap` / `normalGap` /
  `slowGap`) before the next prompt — this is what gives the round its rhythm.
* **Input** comes straight from the new Input System: **Space** (`Keyboard.current.spaceKey`) and **left mouse
  click** (`Mouse.current.leftButton`). Clicks over interactive UI (the Leave button) are ignored via
  `EventSystem.IsPointerOverGameObject`, so a Leave click never doubles as a note hit — keep play-area images'
  *Raycast Target* off for this to read cleanly. Both inputs are individually toggleable.
* When the sequence ends, `final accuracy = totalScore / (noteCount × perfectScore)`. The controller washes
  `round(pot × accuracy)` through `GameManager.WashMoney` (which already clamps to the dirty money actually
  available; the delta is read back as the true amount laundered). A cosmetic **fish rarity** is derived from the
  accuracy thresholds and shown on the summary. `GameManager` is never modified.
* A **Leave** button abandons the round early; it still credits the accuracy earned so far (washing the
  corresponding share) and shows the summary. The summary auto-closes after `autoCloseDelay` (or use **Close**),
  then control returns to the shop — it can never get stuck open. While open the triggering player is frozen
  (toggle via `freezePlayerWhileOpen`).

## Designer-friendly sequences & tunables (controller)

* **Sequence:** `noteSequences` is a list of strings in the design's own notation, e.g. `N, F, S, F, N, F, S, F`
  (case-insensitive; commas/spaces ignored; unknown tokens are skipped with a warning). The six example sequences
  from the brief ship as the default. `randomizeSequence` (default on) picks one at random per visit; turn it off to
  always use the first. An empty/invalid list falls back to 8 Normal notes so the player is never trapped.
* **Cycles:** `cycles` (default **1**) repeats the chosen sequence; set to **2** for the "2 cycles of 8 notes" design.
* **Timing:** `approachTime` (ring fill lead, default 0.9s), `fastGap` 0.25 / `normalGap` 0.5 / `slowGap` 1.0
  (1 : 2 : 4 quarter/half/full-note feel), `startDelay` 1.2s.
* **Hit windows:** `hitWindow` (outer/Okay, default 0.22s), `goodThreshold` 0.13s, `perfectThreshold` 0.06s.
* **Scoring:** `perfectScore` 1 / `goodScore` 0.7 / `okayScore` 0.4 (`perfectScore` is also the per-note max used
  for accuracy).
* **Money & suspicion:** `maxMoneyPerSession` (default **500**, 0 = whole dirty pile; any money beyond the cap stays
  dirty for the next visit), `addSuspicionForMisses` (default on) and `suspicionPerMiss` (default 2).
* **Fish (cosmetic):** optional `fishVariants` array plus `legendaryAccuracy` 0.95 / `rareAccuracy` 0.8 /
  `uncommonAccuracy` 0.55 thresholds. Leave the array empty to just show the rarity name.

## Prefab & scene wiring

A ready-made prefab lives at **`Assets/_Project/Prefabs/Minigames/FishingRhythmMinigame.prefab`** (root holds the
launcher + controller, hidden by default; contains a play area with title / progress / status text, a radial-fill
**NoteRing** — built-in *Knob* sprite, *Filled / Radial 360* — over a darker RingTrack, a big **PromptText**, and a
**Leave** button; plus a summary panel with a title, an optional fish image/label, the summary text and a **Close**
button). It is wired into `Assets/_Project/Scenes/Test/TestMinigamesScene.unity`: an instance lives under the
`Canvas` (hidden), and **`WashingStation (11)`** points its `minigameLauncher` at it (chemical, painting and
printing keep their own stations). The backdrop and play-area images have **Raycast Target off** on purpose, so a
left-click anywhere counts as a note hit while clicks on the Leave/Close buttons do not. To playtest: enter Play,
walk to `WashingStation (11)`, press **E**, then tap **Space** (or click in the play area) as the ring fills on
each note.

To add it to another scene:

1. Drag the prefab under a **Screen Space – Overlay** `Canvas`. Leave the root **inactive** (it shows itself).
2. Ensure the scene has an **EventSystem** with an **`InputSystemUIInputModule`** (the Leave/Close buttons need it;
   the hit-detection itself reads `Keyboard.current`/`Mouse.current` directly). A legacy `StandaloneInputModule`
   throws at runtime.
3. On a `WashingStationInteractable`, set **`minigameLauncher`** to the prefab instance's
   `FishingRhythmMinigameLauncher`.

To build the panel from scratch instead, the controller's serialized fields map one-to-one to the hierarchy above
(`playArea`, `summaryPanel`, `summaryText`, `noteRing`, `promptText`, `progressText`, `statusText`, `closeButton`,
`quitButton`, plus optional `fishImage` / `fishLabel`); keep **Raycast Target off** on every non-button image, and
give the `noteRing` Image a sprite with Type *Filled* / *Radial 360* so the fill is visible.

# SPT-FreeSpace Manual Test Matrix

Current target: SPT **4.1.x** / EFT **0.16.9.40743**, FreeSpace **1.2.1**.
Automated baseline: SPT **4.1.6**. All A–H checks remain pending for the
migrated package; earlier 4.0 evidence does not validate this version.

Priority restart checklist: A1–A9 (load/tags/input), F1/F9 (repeated stash
scrolling), D2–D7 (nested windows), E1–E7 (ownership including raid inventory),
B7–B13/C8–C9/F7–F8 (live settings), then G6–G7 with a matching Foldables
release. Run G1/G2/G5 separately with matching 4.1 UI Fixes, MoreCheckmarks,
and Fika versions, recording the actual versions rather than reusing old ones.

For the 1.2.0 corner option, also prioritize A10–A14 and F10 in both
`TopLeft` and `TopRight`. Automated placement tests do not validate live native
glyph bounds, indicator visibility, or UI-scale transformations.

Return the successful `SPT-FreeSpace 1.2.1 loaded for SPT ... / EFT
0.16.9.40743` and `Resolved item-view bind hook` log lines, any FreeSpace
warnings/errors, and the failed matrix IDs with screenshots if applicable.

For the 1.1.1 startup fix, first verify these load lines after a full restart.
The 1.1.0 runtime log showed a truncated-version rejection that disabled all
overlays. Then check containers in stash, hideout inventory, and nested windows
before assessing any remaining rendering issue. Automated 1.1.1 validation:
clean build and 50/50 tests; live rendering remains pending.

## Test setup

Record:

```text
SPT version:
EFT build:
SPT-FreeSpace version:
Display mode:
Counter corner:
Fika version:
UI Fixes version:
MoreCheckmarks version:
Other item-UI mods:
Profile used:
```

Enable debug logging only while diagnosing.

Use at least:

- one single-grid container;
- one multi-grid container, such as a rig with multiple grids;
- one container inside another container;
- three levels of nesting if the current item rules permit it;
- ordinary items with known cell footprints;
- one rotated non-square item;
- one tagged container;
- trader and flea screens.

## A. Loading and basic UI

| ID | Action | Expected |
|---|---|---|
| A1 | Launch SPT and reach the main menu | Plugin logs one successful load line; no patch-resolution error |
| A2 | Open stash | Eligible player-owned container tiles show one overlay each |
| A3 | Inspect ordinary non-container items | No overlay |
| A4 | Close and reopen stash five times | No duplicate overlay objects or duplicated text |
| A5 | Change UI scale/resolution if available in both corner modes | Overlay remains inside the tile along the selected edge without overlapping native text/indicators |
| A6 | Hover, click, drag, and context-click a container | Input behavior is unchanged |
| A7 | View an untagged container | Counter uses the top-left inset |
| A8 | Add a one-line or wrapped tag to the same container | Counter moves immediately below the visible tag without overlap |
| A9 | Compare the counter to native item text | Counter is visibly about 2 points smaller than the previous 12-point build and remains legible |
| A10 | Change `Counter corner` to `TopRight` and back while containers remain visible | Existing counters switch edges on the next refresh, without reopening the screen or duplicating text |
| A11 | Use `TopRight` on containers with short/long native item names, inscriptions, and visible corner indicators | Counter moves below intersecting elements with a gap; names and indicators are unchanged and legible |
| A12 | Add, wrap, edit, and remove a tag in both corner modes | Counter avoids the actual visible tag strip; removal restores the first clear position along the selected edge |
| A13 | Inspect small/rotated tiles with multiple stacked text/indicator rows | Counter stays inside the tile and avoids all intersecting elements; hides rather than overlapping if there is no room |
| A14 | Remove an obstruction or enlarge a tile after A13 | Counter returns automatically within the refresh interval without rebinding |

## B. Basic arithmetic

| ID | Setup/action | Expected |
|---|---|---|
| B1 | In default `UsedTotal` mode, empty a known `N`-cell container | `0/N` |
| B2 | Add an item occupying 1 cell | `1/N` |
| B3 | Add a non-square item occupying 6 cells | Used rises by exactly 6 |
| B4 | Rotate the 6-cell item | Count remains unchanged |
| B5 | Fill all cells | `N/N` |
| B6 | Remove all items | Returns to `0/N` within the configured interval |
| B7 | Change Display mode to `AvailableTotal` while the empty container remains visible | Existing overlay changes to `N/N` within the configured interval |
| B8 | Add an item occupying 1 cell in `AvailableTotal` mode | `(N-1)/N` |
| B9 | Enable `Fullness color scale`, then view an empty container | Counter is green |
| B10 | Fill the same container to approximately 50% | Counter passes through yellow at the midpoint |
| B11 | Fill the same container completely | Counter is red |
| B12 | Switch between `UsedTotal` and `AvailableTotal` without changing contents | Number changes mode; color does not change |
| B13 | Disable `Fullness color scale` | Counter returns to white within the configured interval |

## C. Recursive semantics

Use `AvailableTotal` for C1–C7 so the displayed numerator can be compared
directly with the recursive available-capacity formula.

| ID | Setup/action | Expected |
|---|---|---|
| C1 | With `Count nested containers as used space` enabled, put an empty child container inside an empty parent | Parent total includes all parent and child grid cells; used includes the child's parent-grid footprint |
| C2 | Put ordinary items in the child | Parent and child available counts both decrease correctly |
| C3 | Add a grandchild container | Parent, child, and grandchild show their own recursive totals |
| C4 | Move an item from parent into child | Parent aggregate available remains unchanged when footprint is equal and placement succeeds |
| C5 | Move the child container to another parent | Old parent, new parent, and child update |
| C6 | Remove the child from the hierarchy | Parent total drops by the child's net contribution and releases its parent footprint |
| C7 | Use two sibling child containers | Both contributions are included exactly once |
| C8 | Disable `Count nested containers as used space` while the hierarchy remains visible | Total drops by the sum of nested-container footprints; available is unchanged and used decreases by the same amount |
| C9 | Re-enable the setting | Default footprint-counted total and used values return within the configured interval |

For C8, verify the disabled/original formula manually:

```text
parent total grid cells
- child footprint in parent
+ child recursive total
```

## D. Multi-grid and opened windows

| ID | Action | Expected |
|---|---|---|
| D1 | View a multi-grid container tile | Total is the sum of all direct grid dimensions, adjusted for nested containers |
| D2 | Open the container | Nested container tiles inside show overlays |
| D3 | Open a nested child in a second window | Both windows remain correct |
| D4 | Open three container windows | No missing or duplicate overlays |
| D5 | Sort an opened container | Values remain correct after sorting |
| D6 | Close windows in different orders | No stale references, exceptions, or orphan UI |
| D7 | In a standalone container window, inspect an untagged and tagged nested container in both corner modes | Both show their own values at the selected edge, avoiding native text/indicators |

## E. Ownership filtering

| ID | Screen/item | Expected |
|---|---|---|
| E1 | Player stash side of trader screen | Player containers show |
| E2 | Trader stock side | Trader containers do not show |
| E3 | Flea offer list | Offer containers do not show |
| E4 | Player item-selection side for flea/trader | Player-owned containers show only if rendered as ordinary player inventory tiles |
| E5 | Mail/reward preview | Non-player preview containers do not show |
| E6 | In-raid local inventory | Local player containers show if in-raid support is reached through the same verified path |
| E7 | Loot container/corpse UI | World/corpse-owned containers do not show unless they are already transferred to the player |

## F. View pooling and live updates

| ID | Action | Expected |
|---|---|---|
| F1 | Scroll a long stash so item views are reused | No stale value from a previously displayed item |
| F2 | Move an item repeatedly between two containers | Both values update within interval plus one frame |
| F3 | Quick-move items | Values update |
| F4 | Use auto-sort | Values update without duplicates |
| F5 | Use a compatible auto-deposit/quick-move mod | Values update without needing a dedicated operation patch |
| F6 | Open/close inventory rapidly | No `MissingReferenceException`, `NullReferenceException`, or growing registry |
| F7 | Disable plugin setting | Existing overlays hide promptly |
| F8 | Re-enable plugin setting | Existing eligible overlays return without reopening the screen |
| F9 | Scroll tagged and untagged containers out of view and back repeatedly | Every visible eligible container regains its counter within the configured refresh interval |
| F10 | Switch corners, then scroll/rotate/move tagged and named containers through pooled views | New and reused views keep the selected corner and recompute collision bounds without stale offsets |

## G. Compatibility

| ID | Setup | Expected |
|---|---|---|
| G1 | UI Fixes enabled | Both mods function |
| G2 | MoreCheckmarks enabled | Checkmarks/tooltips and capacity overlays function |
| G3 | Tagged container | Tag and free-space text remain legible |
| G4 | Value/tooltip mod enabled | No tooltip/input regression |
| G5 | Fika client enabled | No network/session error; feature remains local |
| G6 | Fold an empty Foldables backpack/vest that is inside another container | Folded tile hides its counter; parent retains the folded item's footprint but excludes its internal capacity |
| G7 | Unfold the same item without reopening the screen | Its counter returns and the parent total includes its recursive capacity within the configured interval |

## H. Performance and logs

| ID | Action | Expected |
|---|---|---|
| H1 | Open a densely populated stash | No perceptible recurring hitch |
| H2 | Leave stash open for five minutes | No log spam and no steadily rising memory/registry count |
| H3 | Enable debug timing temporarily | One refresh statistic at the documented cadence, not per item/per frame |
| H4 | Return to main menu and reopen stash | Registry recovers cleanly |
| H5 | Exit game | No shutdown exception from destroyed UI objects |

## Release evidence to capture

- clean Release build output;
- unit-test summary;
- screenshot of a parent and opened nested child;
- screenshot showing trader stock without overlays;
- relevant BepInEx log excerpt;
- release ZIP file listing;
- SHA-256.

## 4.1 migration automated evidence (2026-09-18)

- Release build against SPT 4.1.6 / EFT 40743: 0 warnings, 0 errors.
- Tests: 49/49 passed (28 prior regressions and 21 version-policy cases).
- Target metadata: exact ten-parameter hook and named postfix arguments,
  TMP font getters, tag-field types, and plugin/dependency versions verified.
- Release ZIP: one DLL only; SHA-256 recorded in `STATUS.md` and the sidecar.
- Not deployed; no live A–H result or optional-mod compatibility result claimed.

## Historical 4.0 implementation evidence (2026-08-15)

Completed without launching EFT:

- exact installed 40087 ABI/signature mapping and target-resolution guard;
- 28/28 build-version, recursive formula, cycle, depth, memoization, rotation, multi-grid,
  sibling, malformed-state, folded-child, display-mode, and fullness-color unit
  tests, including both nested-container footprint policies;
- clean Release solution build with 0 warnings and 0 errors;
- client-only dependency and source scan: no server project, route, network,
  profile, or inventory-mutation implementation;
- static coexistence inspection with installed UI Fixes `5.3.11`,
  MoreCheckmarks `2.2.0`, Fika `2.3.9`, and official Foldables `1.0.3`
  source commit `6a954353f396eee8830a5112181b1bbc5a20d609`;
- one-file ZIP layout and SHA-256 verification.

All checks in sections A through H exercise live Unity/EFT behavior and remain
manual. No runtime result is claimed until those checks are performed against
the packaged DLL.

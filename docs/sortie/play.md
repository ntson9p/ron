# Farwater · Carrier operations

Extract the whole Windows archive and run Farwater.exe in the Farwater folder. The new build opens Port Azure. Press 1 or 2 to visit the historical towns. Press 3 to return to Port Azure.

## Watch a sortie

Press **K** to restart the flight sequence at the carrier. Press **J** during takeoff to track the fighter. Watch for the landing gear to retract, the airborne intercept, flares, ground strikes and the return to the wires. Press **B** for a stable view of the deck during recovery. The complete cycle lasts 40 seconds. A second fighter starts halfway through, so the next launch is never more than 20 seconds away.

| Control | Action |
| --- | --- |
| B | Frame the carrier. Press again for the overview |
| J | Follow a fighter. Press again to switch aircraft |
| K | Restart carrier operations from the first launch |
| Click a jet, the carrier or a SAM | Open its 3D model |
| Left and right arrows in model view | Cycle through carrier, F-22A, Su-30SME and launcher |
| Drag and scroll in model view | Orbit and zoom |
| Space | Pause or resume the simulation |
| Home | Restore the full port view |
| Esc | Leave a panel, inspection or follow mode |
| F2 | Hide or show the interface |
| P | Show FPS |
| M | Toggle audio |
| F11 | Toggle fullscreen |
| H | Help |

## Graphics

Press **G** or click **Graphics**. Click any row to toggle it. Click outside the panel or press Esc to dismiss it. The game remembers choices on this computer in Godot's user data folder under harbor-lens.cfg. The graphics panel leaves the scene running for live comparison. Use Space first to compare a paused frame.

| Effect | What to look for |
| --- | --- |
| Water reflections | Look below the lighthouse, the docks and ship hulls |
| Ship ripples | Watch the stern of a moving ship, then order it to anchor |
| Sun on waves | Small bright glints moving over the surface |
| Depth of field | Soft foreground and background, with focus following the jet in J mode |
| Daylight contrast | Brighter midtones and cooler shadows |
| Highlight bloom | Light spreading around bright flames and surfaces |
| Vignette | Subtle darkening at the frame edges |
| Sunset lighting | A warm color treatment with blue shadows |
| 2× anti-aliasing | Smoother building edges, masts and aircraft |
| Carrier battle | Show or hide the modern carrier, aircraft and SAM sites |

**E** alternates between Economy and Full detail. Economy keeps ship ripples and disables the costlier effects. The battle switch is independent. Full detail restores daylight, with sunset off. Switching the battle on restarts the flight sequence.

## City controls

Use WASD or middle drag to pan when zoomed in. Scroll to zoom at the pointer. Hold Alt for site names. C frames the City Center. F frames the flagship. Double-click a ship or building to inspect it. U upgrades the selected building and N commissions a ship. Right-click open water to order a selected vessel to sail there. T resumes trade. R resets the current city. The simulation runs in memory for this session.

The aircraft fly a repeating, choreographed demonstration. Both carrier fighters operate as a team against inbound aircraft. Flight events leave the city economy intact. City layouts are fixed. You can still run earlier scenarios using `Farwater.exe -- --quay` or `Farwater.exe -- --breakwater`.

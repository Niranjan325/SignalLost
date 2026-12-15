# Signal Lost | Kestrel 07

## Run on Mac

Extract the ZIP. Add the SignalLost directory in Unity Hub using Unity 6000.5.8f1. Open Assets/SignalLost.unity and press Play. Unity generates the rooms when Play starts. Double-click the Game tab to enlarge it. Select Guided or Challenge when everyone is ready.

Click in the Game view. Hold W to move forward, S to back up, A and D to strafe. Releasing the keys stops movement. Right-drag to look around. Q faces west (oxygen), E faces east (food), and Space faces the consoles. R restarts. Left-click controls from close range.

Select a mode, then press Q or E and hold W through the lit door. When the room name appears at the bottom, release W and press Space. To return, face the opposite direction and walk back through the door. Keep near the center of the aisle to clear the door frame. A destination button points the camera toward the passage. Walk the rest of the way using W. On a headset, use the buttons for instant travel. Both wings save partial progress. Seal an active leak before leaving. Oxygen begins at 75%. The clock starts when you choose a mode. Oxygen falls by 0.25 percentage points per second in Engineering and 1.5 per second during a leak. The station deadline is 600 seconds.

## Oxygen emergency in both modes

When you enter Life Support, hold the mouse button or controller trigger over HOLD TO SEAL. Keep aiming until closure reaches 100%. Releasing early lets the valve spring back. The alarm and jet fade as the valve closes. The gauge stays steady until all pumps run, then refills by four percentage points per second. The animation uses procedural mist sprites, a rotating valve, a moving collar, positional noise and a pulsing cabin light. The oxygen values are game mechanics.

## Challenge mode

Use headphones. Select Challenge, complete the two supply wings in either order and select Power. Listen for the relay. Press Q to look left or E to look right, or use right-drag. In a headset, turn your head. Hold the left mouse button or right controller trigger on the flashing relay continuously for 1.25 seconds. Releasing early resets the progress bar. A direction hint appears on the center screen after eight seconds. The desktop camera centers automatically after the repair. Use Space to center at any time.

After aligning the antenna in Challenge, watch the four red flashes on the keypad and listen to their tones. Repeat the digits in order when playback ends. Show Again repeats them for free. A wrong key costs 25 points and restarts playback. Then tune the radio and decode the separate launch PIN.

Follow the valve, pump, radio, and keypad clues for this run. Each PIN digit equals the displayed digit minus one. The map above the timer marks the current room with >. OK means restored and LOCK means not yet reached. R returns to the mode selector.

## Guided rehearsal route

1. Food Lab on the right. Click each tray to water it, select grow light 2 above the trays, then click each ripe fruit. Three green packs will appear in the hub. Challenge mode shows the light number for that run.
2. Life support. Watch the vapor jet from the left tank. Hold the central HOLD TO SEAL button for two seconds. The red alert clears, the oxygen reading stabilizes and the valve stops moving. Click intake three times and vent once. If you overshoot, keep clicking to cycle from 4 to 0. Press pumps 2, 3, 1. Check that oxygen is rising, then return to the hub.
3. Power. Click the orange cell then the cyan socket. On the right panel, click the left X then the right X, followed by left O then right O. Raise A and C on the center panel and select Comms. Hold W to walk east past the Food Lab through the newly opened door. Press Space at the Comms desk. B must stay down.
4. Communications. Click the dish three times to reach 45 degrees. Hold the right arrow until you reach 108 MHz. Correct with left arrow or drag the dial. Keep the reading within 0.5 MHz for 0.65 seconds. The clue 853 minus one per digit gives 742. Enter 742 on the keypad and click Launch. Click Replay after the score appears.

A wrong cable, incorrect route submission, wrong pump or rejected PIN costs 25 points. A successful launch earns 500 points plus twice the remaining oxygen percentage and half the remaining seconds, rounded down separately. A failed run earns 100 points per completed supply wing plus the same resource bonuses.

## Flight report

At launch or failure, the flight recorder shows elapsed time and mistakes per room. The game stores your highest successful score separately for Guided and Challenge on this device. Failed runs and automatic rehearsals cannot set a record.

## Four presentation parts

1. Environment and input. Show the live system map and how the spatial relay alarm changes direction when the listener turns. Diagnostics.cs builds the two service panels and their progress indicators. Station.cs constructs the rooms. SignalLost.cs casts a ray from the camera or right controller to a BoxCollider.
2. Electrical logic. Show the cell following the pointer and snapping to the socket. Mission.cs tracks two completed connections and three switches using bit flags. A and C together give binary 101.
3. Life support. Demonstrate the valve settings and intentionally press a wrong pump. Explain how Tick uses elapsed seconds to drain oxygen and how completing cooling reverses that change.
4. Communications and escape. Explain the frequency tolerance and continuous lock. Show the decoded keypad, Rigidbody launch, exhaust effects and score.

## Checks and build

Use Signal Lost > Check mission to run the logic tests in Unity. To run the camera and collider rehearsal, create an empty file named Rehearse in the project root before pressing Play. The check consumes the marker, follows the solution with camera rays and resets to standby. Exit Play mode and select Signal Lost > Build Mac app for Build/SignalLost.app.

## Headsets

The supplied configuration targets the desktop demo. A headset deployment requires its platform build support, a compatible XR provider and controller profile, and hardware validation. Enable the provider at startup, keep both input backends enabled if using OpenXR and center on the floor origin facing positive Z. The XR path uses head tracking, right trigger selection, instant room transitions and thumbstick tuning. Check height and pointer alignment on the actual headset.

# Underfoot | Final build handoff

Dylan playtested The Hollow Oak Awakening on `feature/hollow-oak-awakening` at `7632bdc`. This handoff records the playtest decisions and the scope for the next implementation session. The changes below were implemented in the final Windows build. See [the verification notes](AWAKENING_NOTES.md) and [current demo guide](DEMO_GUIDE.md).

## Final build changes

1. **Oak path.** At tiny size, the trail has a visible gap between the Old Oak sign and the entrance. Close the gap and make the route from the sign, around the root near the door and up to the entrance immediately readable from the tiny player's camera. A first-time player should be able to follow the trail without missing the entrance.
2. **Jump.** Give the player more airtime and a small, gentle landing emphasis. Tune the feel at both human and tiny sizes while keeping the walk into the shrinking hollow easy to take.
3. **Old Oak sign.** Redesign the wooden sign to feel more whimsical. Give it hand-painted lettering distinct from the interface typeface. Keep it legible from the tiny player's approach.
4. **Awakening.** Use the first two runestone landings to build anticipation through music and lighting. When the final stone settles, deliver a dramatic musical payoff and a big glowing light moment as the oak comes back to life. Tie the feedback closely to the player's magic so each action feels consequential and the finale feels like something the player caused.
5. **Pip and the wanderer.** Give both characters a visual overhaul on par with the woodland refresh. Bring their silhouettes, materials and details into the map's warm, whimsical storybook style. Review both characters during play and in the close fireside shot.
6. **Fireside and ending.** Once the wanderer reaches the hearth and sits, have Pip join them and sit by the fire. Move to a close view that frames the fire and both characters. Give the player time to linger in the shot before a simple ending screen comes in. Use a line like “Thank you for looking at things from a different perspective.” The team can tune the timing, transition and final wording.
7. **Windows launch.** Launch fullscreen by default. In the earlier play session, the executable opened at a saved window size of 798 × 447. Verify that the new build opens fullscreen on a fresh launch and with the old small-window preference present. The current player supports Alt+Enter. The specific fullscreen mode and window preference behavior are delegated implementation decisions.

## Creative freedom and team

Carry forward the creative freedom from the previous build. Dylan gives the team full freedom to choose the extent and details of the redesign within this Unity handoff. Prioritize visual quality, atmosphere and satisfying interaction. The team can change models, materials, composition, lighting, sound, routes, dialogue, interface and supporting interactions. Use suitable external assets where they improve the result and record their sources and licenses. Keep the welcoming, whimsical woodland and the premise of a scale-changing wanderer who discovers the hollow oak and restores its magic. Make ordinary art and implementation decisions independently and record consequential choices in the completion report.

Use multiple specialist sub-agents reporting to one lead. Assign clear file ownership and coordinate work in waves as needed. The lead owns creative direction, the shared scene and serialized assets, scene generation, final integration, verification and delivery. Assign one independent, read-only visual-style reviewer in addition to the implementation specialists. Use the prompt in [AGENTS.md](AGENTS.md) and provide fresh runtime evidence from both scales, the oak approach, the awakening and the fireside close-up. The lead should address material findings and recheck the integrated build.

## Where to resume

Open `Assets/Underfoot/Scenes/UnderfootDemo.unity` in Unity 6000.6.4f1. See [the current guide](DEMO_GUIDE.md) and [the previous walkthrough](Evidence/Underfoot.mp4) for the starting point.

### Implementation and verification notes

- Start with `UnderfootPlayer.Jump` and `Walk`. Check takeoff, airtime, forward travel and landing at human and tiny sizes. Walk into the shrinking hollow through the normal route.
- Check the ground ribbon in `UnderfootArtBuilder.PathAndFerns`, the mushrooms and sign in `UnderfootHollowOakBuilder`, and directions in `UnderfootGuide` together. The sign currently uses `LegacyRuntime.ttf`. Walk from the sign to the door at tiny size using the visible trail. The previous automated walks followed waypoints, so they could miss gaps in the trail's presentation.
- Coordinate `UnderfootRiver`, `UnderfootSoundscape` and the lights. Check the first two landings and the final awakening during play. Listen live and verify that the payoff still reads with sound muted and reduced effects enabled.
- The current `UnderfootDemo` marks the journey `Finished` and calls `gnome.Welcome()` when the player enters the home after restoration. Use the hearth as the cue for the fireside sequence. Test the close-up and ending with and without earlier Pip dialogue. Check keyboard navigation and reset during the ending, then replay and verify that Pip returns to his starting place.
- Keep scene changes reproducible through the builders. Verify the saved scene and the Windows player, and capture a new walkthrough once the build is ready.

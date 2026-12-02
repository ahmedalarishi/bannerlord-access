## Round 89: the first 1.5.7 session read, the board game from the seat, the clan's silent Space, and the 1.5.x approach review (2026-11-24, 797 tests, deployed; awaiting field test)

The user's first session on the round-88 build carried zero warnings and zero errors; every Harmony patch applied. **Confirmed in it**: party roles through the candidate popup (Space opens, Enter assigns, Escape cancels; the user asked whether Enter and Escape are intended: they are the game's own Done and Cancel), a travel event's outcome tree with its chances, trait rows with their effects, the round-66 case of a map incident arriving together with a village menu (the event kept the keys, the menu slotted beneath it), and the round-66 prisoner line "Prisoners cannot upgrade."

**The user's reports, root-caused**:
1. **Space on their own party said nothing.** The game shows no Change Leader button for the main party (`ClanPartyItemWithPartyVM`: visible for member parties and caravans only, decompile-verified v1.5.7), and no Talk button for yourself (`IsTalkVisible` = in your party and not the main hero). Since 1.5.7 the Family list includes the player, inserted first. NEW GENERIC MECHANIC: **`ListSource.ActivationRefusalAt`**: why Space does nothing on an enabled row. It is spoken at once, with no activation click, and nothing runs. The clan source answers "No action here." for rows without a button (headers, money rows, supporters, the main party, yourself) and the game's own hint for a disabled button (`TalkHint`, `ChangeLeaderHint`, `SendMembersHint`). TDD'd.
2. **Ctrl+Period on the Mounted Ransacker opened nothing.** The game's own data hides it: `is_hidden_encyclopedia="true"` in `Modules/SandBox/ModuleData/bandits.xml` (one other looters-culture troop carries it too). The page's `IsValidEncyclopediaItem` refuses, and the sighted card's right-click opens nothing either. Whether a troop can be recruited plays no part (the Sea Raider Chief, Sea Raider Warrior and Vlandian Footman pages opened); our "No encyclopedia page for this entry." was right.
3. **The board game never started.** The log shows four sits in the board game seat, each ended by F, with the host reading "walking" throughout. Decompile, v1.5.7:
   - Standing, the host's only line is the intro, "take a seat and we'll start" (`BoardGameCampaignBehavior`, close_window).
   - Seated in the `gambler_player` chair, the host offers "That looks good, let's play!", then a side, then "Great, let's begin!", whose consequence starts the game at the conversation's end.
   - `MissionMainAgentInteractionComponent.FocusStateCheckTick` stands a seated player up on F UNLESS the interactable focus is an Agent and the used point is a `StandingPoint` with `PlayerStopsUsingWhenInteractsWithOther == false` (`AnimationPoint`, so chairs). Then F talks from the seat.
   - Our round-87 rule handed nothing to the game while the player was seated, so every F stood the user up.

   **Fixed**: seated in such a seat, a ring choice that is a person is handed to the game's F, which talks from the seat (`InteractionFocusPatches.SeatAllowsTalking` mirrors the game's test). Any other choice leaves F to the game's stand-up. A lapsed choice and a refused talk are explained, and the lapse message now precedes the stand-up grace, so it belongs to the same press. PLAYING.md gives the three steps.
4. **Statuses read "walking" for seated people.** SandBox's `WalkingBehavior` is the generic "wander between usable spots and use them" behavior and stays active while the character sits or works at a spot; our behavior-first rule read the seated host as "walking". New pure `AgentActivityWords.DescribeState` (TDD): for `WalkingBehavior`, `IdleAgentBehavior` and no behavior, the body decides — sitting, busy at an object, walking only while moving faster than 0.3 m/s (`Agent.Velocity`), else no status. Specific behaviors keep their words; unworded ones fall back to the body.
5. **"Game Host, walking is no longer in reach."** `NearbyInteractable` gained a separate `Status`. Its `DisplayName` is used for the browsing line, the bare `Name` everywhere else.
6. **"Too far to talk to, 2 meters" with a two-meter limit.** The distance now keeps one decimal below ten meters ("2.3 meters").

**Log oddities found and fixed**:
- **Double colons.** Game labels that already end in a colon were joined with our own ": " ("Culture:: Khuzait"; the 1.4.8 log had it too). New pure helper **`Services.LabelValue`**:
  - `Join` puts exactly one colon between label and value; with an empty value the label stands alone, without its colon.
  - `Tidy` removes the space before a colon.

  Applied to encyclopedia pair, stat and history rows, the clan finance rows ("Total Expenses : -188"), and the character sheet's stats rows.
- **The character sheet.**
  - 1.5.7's `CharacterStats` rows put whole texts in the definition with an empty value (`GetHeroClanRoleText`, "Governor of X"), so it read "Surgeon: "; now "Surgeon".
  - The skill details' governing attribute read "VIG" (`SkillVM.AttributesText` holds abbreviations). It now reads "Governed by Vigor", from `Skill.Attributes[].Name` (`KnownScreens.DescribeGoverningAttributes`, tested). This extends the round-44 full-name exception to this row; raised with the user.
- **The save line.** `SavedGameVM` builds "Level : {PLAYER_LEVEL}" and "Day : {DAY}" itself, so our "level " prefix doubled it ("level Level : 2"). It now reads "Level: 2, Day: 1" (`KnownScreens.ComposeSaveLine`, tested).
- **Clan member rows.** 1.5.7 sets `LocationText = CurrentActionText`, so rows read "In your party, In your party"; a repeated detail now reads once.
- **"Nothing focused"** cut off a map event's description (a Space press that arrived with the event). `ActivationResult.NothingToActivate` makes that answer speak at Normal priority.
- **Tutorial hints.** The game hides a hint on every screen change and shows it again on return: "Overburdened" spoke 7 times, the encyclopedia's search hint 8. NEW DESCRIPTOR OPTION **`OverlayQuietOnRepeat`** (validated as overlay-only): the overlay stays quiet when it composes the text it last spoke; a different text speaks and becomes the new last one; Ctrl+O always reads. Set on the `TutorialVM` registration.
- **Doors read a bare "Center".** A location's door name is its own name (`location_complex_templates.xml`; `LocationComplexTemplate` passes the name as the door name), shown under the prompt's "Door" line. Now "Center, door" (`SceneObjectWords.DescribeDoor`, tested).
- **Log spam.** "Quest target hero 'Adram' has no map position" was logged on every bracket press; now once per hero.

**The approach review the user asked for: what 1.5.x changes for us, decisions pending with the user**:
- **(a) The game's prompt builder.** `Mission.Current.FocusableObjectInformationProvider.GetInteractionTexts(requester, focusable, isInteractable, out FocusableObjectInformation)` (TaleWorlds.MountAndBlade) returns the sighted two-line prompt exactly:
  - a person's name, plus "[F] Talk" only while the game's talk rule passes;
  - "Chair" plus "Sit";
  - "Door" plus the destination;
  - item pick-up and replace texts, with the refusal reasons from `GetInfoTextForBeingNotInteractable`;
  - mount texts ("riding skill not adequate to mount");
  - mission logics' own callbacks (prison break, corpse dragging, stealth).

  It existed in 1.4.8; 1.5.x threaded the requesting agent into `GetDescriptionText(entity, agent)`, and this provider passes the player. Recommendation: make it the single source for focus narration, the ring's lines and refusals, retiring our hand mirror of the 45-degree talk rule. The user's 6.1 question is answered by this: the change is positive, with no downside beyond round 88's signature fix.
- **(b) The clan screen** moved to select-then-act, with richer per-party controls (`PartyConfiguration`: raid, donate troops, join armies, fleet; member Recall). Recommendation: a drill layout, where browsing selects and Right opens the selected item's panel, instead of long inline rows.
- **(c) `MapTrackerManager`** (new in 1.5.x, `Campaign.Current.MapTrackerManager.GetAllTrackers()`) holds the sighted tracker markers: tracked parties and armies, manual trackers, and quest `MapMarker`s at plain positions (`CreateMapMarker`). It is a candidate "Tracked" travel category; our quest-target category would miss position-only markers.
- **(d) Panel keys in scenes, now field-proven.** In the tavern, P opened the party screen while our pickup also ran, and B and L drew "Can't access ... right now!". This is the long-pending key decision.
- **(e) F1-F4 in a tavern** said "No battle orders here." five times. Offer: speak the status readouts in missions that have no battle orders.


# 0.8.30 · First-time playtests

**Facilitator only.** Give players only the [short introduction](Start.md) and **Terms of Survival Demo v0.8.30**. Verify the version on the menu. Keep the guide and notes out of sight.

Use the [player handout](Start.pdf) for a printed introduction. Copy the [five fillable observation sheets](Session-sheets.pdf) outside the repository before typing. Each sheet covers one session. Use the matching ID when transferring observations to the trackers.

## Set up

1. Schedule at least five independent first-time players. Allow 45–90 minutes for play plus ten minutes for discussion. Include people with different levels of experience with grid crawlers. Let them choose their class.
2. Use a fresh local test profile for each session. Check the version, default settings and input device. Use the ordinary demo. The QA app drives itself. Keep personal saves out of the test profile.
3. Copy [sessions.csv](sessions.csv) and [findings.csv](findings.csv) outside the public repository. Use P01–P05 without names or email addresses. Ask permission to take notes. Keep recordings off unless separately agreed.
4. Have the player read the introduction. Start timing at the main menu. Give no route, class or control advice. If the player asks for help, first ask “What are you trying to do?” Log any help given and mark subsequent progress as assisted.

## Observe

Keep one row per player. Use elapsed minutes for milestones, including restarts. Leave unobserved fields empty. Record a zero only for an observed zero. Keep the clock running if they abandon the run and choose to start over.

| Moment | What to record |
|---|---|
| Two minutes | Ask “What’s happening, and what do you want to do next?” Quote the answer. Did they understand the bill and the immediate goal independently? |
| Finding the way | Note the first symbol or landmark they use, what they expect to find and where they go. Watch for confusion about facing, the field guide or the route when the map expires. |
| First fight | Note who they think is acting, the intended target and who goes next. Record the first unavailable action, how they close distance and whether they notice energy costs or Defend restoring energy. |
| First detour | Record the clue they noticed, the route they chose and any surprise on the return. Avoid pointing out missed routes. |
| Crew and spending | Note who joins, the first purchase or deliberate refusal, and what they gave up. Watch for an empty weapon, Medic refills and favor costs. |
| First equipment change | Record the intended wearer, what they expect to gain or lose and what actually changes. Watch for purchases mistaken for equipped items or an unexpected loss of the shield. |
| Both bosses | Record the warning they noticed and their next action. Watch for moving rows against OR-9, spending energy before seizure and repeated interrupts. Log retries and any workaround. |
| Rescue and return | Time the rescue and arrival in the city separately. Note whether they see how to continue, what they think was saved and any loss of progress. |
| Broadcast or stop | Record the time, last location and reason for stopping. A voluntary stop is useful evidence. |

Use the findings sheet for specific incidents. Log the player’s words and visible actions separately from your interpretation. Include build, input, area, last action, expected result, actual result and any workaround. Keep an anonymous save slot number if a reproduction depends on a checkpoint.

## Ask after play

- What was the first moment you knew what you wanted to do? Where were you unsure?
- Which decision changed what happened later? Which character do you remember, and why?
- How did you decide what to buy or leave behind?
- What told you an attack was coming? What did you do about it?
- What do you think happened at the end? Would you continue into another district? Why?

Only after those answers, try any missed tasks that are still reachable. Ask one at a time and leave the controls up to the player. Record these attempts under `prompted_followup`, separate from unaided discoveries.

- “Show me where you would go next. What helped you decide?”
- “Can you change targets? Who acts next? How could you recover energy?”
- “Before you equip this, what would change and for whom?”
- “Where would you look to see what you spent?”

For the separate 0.8.26 listening pass, repeat the same encounter at comfortable volume on speakers and headphones. Record positional direction, warning audibility, transitions into and out of combat and fatigue on each setup.

## Decide what to change

Count unassisted completions, two-minute premise recognition and requests to continue. Report denominators for each checkpoint and median time for finishers. Keep early exits visible. Review failures by class and party before changing damage. The paired simulator runs in the [roadmap](../ROADMAP.md#remaining-checks) provide questions to test.

For each UI task, count who encountered it, who succeeded unaided and who needed help. Keep unobserved tasks out of the denominator. Use the incident notes to separate repeated confusion from individual preferences.

Prioritize save loss, crashes and blocked progress. Reproduce each issue from its recorded step, record a fix and retest it on the affected input and build. Keep 0.8.30 open through five sessions, the balance review and blocker retests. No automatic reporting or distribution is involved.

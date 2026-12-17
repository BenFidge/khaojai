# Stage 5.8 · Adaptive invitations

In Debug, open **Learn → Daily practice → Build an invitation**. A challenge appears when construction is due, even with no vocabulary cards. Type from the short cue. Opening Translation, Hint, Source sentence or Use blocks marks this round as assisted even if you close the aid. The first nonempty check counts once. Retry freely. Going back before checking leaves progress unchanged.

**Home → Sample lesson → Build the sentence** keeps the [five guided tasks](Stage-5.7.md) and the edited source. The first starts with ordered glosses. Later hints are optional. After three unaided successes spanning two UTC dates since the last miss, the guided course opens with short cues and typing. A miss restores support for subsequent guided tasks. All aids remain available. The sample counts as assisted because the source was already visible.

## Selection and review

- Prefer whole Thai blocks matching active revision words last rated Good or Easy. Break substitution ties in the original cyclic order. Daily prompts rotate among the best matching plans. With no matches the bundled examples still work.
- Two misses of the same kind in the last eight checks focus the daily task on relative date placement, alternating before and after, or contrasting question endings. Most frequent wins, then most recent. These are heuristics for a finite draft pattern. Other Thai phrasing may be valid.
- For a due unaided first check, explicitly confirm Good or Again, or choose Practice only. Only confirmed ratings update the single invitation construction card through the existing FSRS scheduler. Again retries in ten minutes. Daily practice displays local due time and first-check accuracy separately for assisted and unaided work. A practice-only check contributes evidence without rescheduling. Vocabulary and saved sentence schedules are independent.
- The private history transaction stores an event ID, UTC time, assistance, error category if any and optional rating. **Delete history and reviews** removes these records by cascade. **Delete revision words** leaves construction progress intact. No typed text, audio or prompt history is saved by the builder. No network, shared cache or change to upload consent. Draft invitations remain Debug-only pending Thai review.

See [adaptive tests](../KhaoJai.Tests/AdaptiveConstructionTests.cs) and [device checks](Device-checks.md).

# Campaign — finite missions (1.46 domain foundation)

## Existing systems audited

- ExpeditionFlow (Pielgrzymka): 3 continuous acts, one boss/portal decision per act; existing mode 3, not campaign.
- Survival, Rush, Daily retain mode identifiers 0–2, ranking and reward contracts. No change to ModeCount, director or HUD in this patch.
- EmberProfile already uses public serializable fields with Repair() and SaveProfile()/backup, and spendable credits separate from lifetime XP. The new campaign field is additive and defaults to empty when absent.
- Existing enemies, maps, gems, perfect evades and combat bell supply objective telemetry. No new enemies, weapons, scene geometry or gameplay simulation are introduced.

## Campaign module

All nine distinct missions are specified by CampaignCatalog, partitioned into Cathedral (scene 0), Sunken (scene 2), Library (scene 1). Three boss missions demand the exact existing VeilBoss / TideLord / OracleBoss after gates. Objective types: hunt, physical pickups, hold, perfect evades, successful bells, boss. One star for completion, extra star for meeting par time, extra star for bounded accepted health lost. Unlock next mission only when previous is completed. First completion credit award 24–60 plus 8/12 for improved stars; rewards never repeat for already unlocked stars. Best time remains independent of max stars. Progress and rewards bank together via EmberProfile.BankCampaign, then existing save/backup. Failure, active mission, wrong boss and replay without improved stars cannot pay twice.

## Runtime integration — implemented in the separate runtime patch (native verification pending)

1. Add dedicated fifth mode and mission-selection screen separately; preserve numeric 0–3 and legacy rankings. A campaign session is created with CampaignSession.TryStart(Profile.campaign, index, out run) before starting gameplay. Existing scene selection uses run.Mission.Scene. Fresh attempt, not a save/load of a live actor.
2. Route campaign director separately: normal enemy spawn and bounded existing wave rules until Sample reports BossReady; only then queue the exact mission boss via existing boss dispatch (retry if pool unavailable; never let unrelated boss count complete objective). Avoid duplicate default boss queue and suppress Expedition portals/default Survival milestones for Campaign.
3. Maintain monotonic mission-local telemetry: game-time while playing, accepted kills, actual collected GemPickup instances (not starter gems, talent/skill grants), Dash.PerfectEvades delta, successful CombatBell activation returning true, health actually lost from RunVitality after mitigation. Reset at mission start. Do not count damage absorbed by ward or health restored. Call Sample after accepted events/ticks. UI exposes Seconds/Kills/Gems/Evades/BellsLeft and phase; contextual goal based on Mission.Objective. Death must call Fail before any same-frame completion check.
4. Only when correct boss dies **after** BossReady and after its real telemetry sample, call DefeatBoss(kind); prior or unrelated bosses must not count. On phase Complete stop spawning, freeze displayed result, run BankCampaign once, save profile only on success. Use existing RunRewards.Bank at most once if retaining normal XP/credits, independent of the one-time campaign bonus. Do not write campaign records into Survival or Expedition rankings.
5. Result shows earned stars vs best stars, best time, bonus, next unlocked mission; replay starts fresh. Add navigation in main menu and pause, retain Android safe area.
6. Native verification required: run all nine stages using real events, kill exact boss and wrong boss, exit/death/relaunch, old profile deserialization via Unity JsonUtility, backup restore, Android touch and Windows controls. C# domain regression does not establish a playable mode.

The runtime patch connects the nine missions to the existing safe arena and UI, with real event counters and a smoke fixture; it is not a native-verified build until that fixture runs. The new fifth mode is selectable, with fixed normal difficulty and mission selection in the second menu slot.
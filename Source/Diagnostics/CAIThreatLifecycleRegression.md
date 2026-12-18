# Cover-threat lifecycle regression — RimWorld 1.7

Baseline: feature/raid-penetration-ai @ 734c29256838edbcba264933d2962d0f57d9c93b.

Observed in RimWorld 1.7.5041 rev1065, CE 16.7.4.0: a mechanoid/caravan battle
produced a NullReferenceException in CoverPositionFinder.GetCanHitTargetFunc,
called from TryFindDuckPosition -> JobGiver_DuckOrRetreat. The original source
dereferenced thing.Map.Sight() without validating the attacker. Incoming
attackers were retained for 240 ticks even after despawn. The same predicate
builder was used by cover and retreat searches.

## Contract

- Ignore null, destroyed, dead, despawned or off-map attacker Things before
  asking for their attack verbs.
- Purge invalid targeters from the actual cache and preserve the original
  expiry windows (240 ticks on read, 90 ticks when adding).
- Ignore null, malformed, melee-only or detached ranged verbs. Do not add a
  fake always-false hit test for an invalid threat.
- Require a live caster and non-null sight/avoidance readers to start a search.
- For a live threat without a sight reader, retain direct range/CanHitTarget
  evaluation. For a live threat with a reader, retain original range, flag
  and hit-testing rules.
- With no accepted ranged threats, duck returns false/IntVec3.Invalid so
  the ordinary think tree can continue. Cover/retreat retain their existing
  metric-driven behavior when no ranged threats remain.
- Diagnostics are bounded to one message per process per code path; ordinary
  expiration is not an error. No new Harmony hooks, catch-and-ignore, save
  fields, or scoring weights. Source files are shared with the 1.6 project.

## Build and runtime acceptance (not executed in the editing environment)

From the repository root on the Windows RimWorld 1.7 installation:

    dotnet build Source/Rule56/CombatAI.RimWorld1_7.csproj -c Release -p:RimWorldDir="C:\Steam\steamapps\common\RimWorld"

If the project cannot discover Harmony, pass -p:HarmonyAssembly= with the
absolute path to the installed 0Harmony.dll. Ensure 1.7/Assemblies/CombatAI.dll
is rebuilt and only the intended CAI installation is active.

Use a backed-up save and the same CE/CAI/ALF stack.

1. Engage hostile ranged pawns and turrets; verify normal cover and retreat
   decisions remain available while all enemies are live.
2. During an active caravan/mechanoid shootout, kill/despawn the attackers
   while the target's defense job is due to change. Check that the ordinary
   think tree still progresses and no source exception is logged.
3. Exercise a mixed threat set (live and expired/dead/despawned) and an
   all-invalid set. A valid live threat must still be scored; a duck request
   with no valid ranged threat must not create a retreat job.
4. Exercise a map transfer (e.g. gravship/portal) with pending threat memory.
   Cross-map threats must be excluded from cover/retreat/duck searches.
5. Where possible, reproduce an unavailable sight reader and verify the
   live attacker's direct hit test remains usable. A missing caster reader
   should return no candidate, not an exception.
6. Verify normal raids/penetration behavior, melee combat and player pawn
   orders. Compare TPS and logs against a prior save.

A one-time message beginning [CAI-5000] Cover threat lifecycle is useful
positive evidence that the repair encountered its invalid-reference path.
Absence of the original error alone is not proof of reproduction.

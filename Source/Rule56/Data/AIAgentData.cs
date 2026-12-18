using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Verse;
namespace CombatAI
{
    public class AIAgentData : IExposable
    {
        private readonly List<Thing> _targetedBy = new List<Thing>(4);

        /* 
         * ---------------------------------------------------------   
         */

        public AIAgentData()
        {
            enemies    = new AIEnvThings();
            allies     = new AIEnvThings();
            targetedBy = new List<Pair<Thing, int>>();
        }

        public int AgroSig
        {
            get;
            set;
        }

        /*
         * ---------------------------------------------------------   
         */

        public void ExposeData()
        {
            if (Scribe.mode != LoadSaveMode.Saving)
            {
                List<Thing> things = BeingTargetedBy;
                Scribe_Collections.Look(ref things, "targetedBy.1", LookMode.Reference);
            }
            int sig = AgroSig;
            Scribe_Values.Look(ref sig, "aggro.sig");
            AgroSig = sig;
            Scribe_Deep.Look(ref enemies, "enemies.1");
            enemies ??= new AIEnvThings();
            Scribe_Deep.Look(ref allies, "allies.1");
            allies ??= new AIEnvThings();
        }
        /* Fields
         * ---------------------------------------------------------   
         */

        #region Fields

        private readonly List<Pair<Thing, int>> targetedBy;
        private          AIEnvThings            enemies;
        private          AIEnvThings            allies;

        #endregion

        /* Timestamps
         * ---------------------------------------------------------   
         */

        #region Timestamps

        public int LastSawEnemies
        {
            get;
            set;
        }
        public int LastTookDamage
        {
            get;
            set;
        }
        public int LastRetreated
        {
            get;
            set;
        }
        public int LastInterrupted
        {
            get;
            set;
        }
        public int LastScanned
        {
            get;
            set;
        }
        public int LastFailedSapping
        {
            get;
            set;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool RetreatedRecently(int ticks)
        {
            return GenTicks.TicksGame - LastRetreated <= ticks;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool FailedSappingRecently(int ticks)
        {
            return GenTicks.TicksGame - LastFailedSapping <= ticks;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TookDamageRecently(int ticks)
        {
            return GenTicks.TicksGame - LastTookDamage <= ticks;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool InterruptedRecently(int ticks)
        {
            return GenTicks.TicksGame - LastInterrupted <= ticks;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ScannedRecently(int ticks)
        {
            return GenTicks.TicksGame - LastScanned <= ticks;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool SawEnemiesRecently(int ticks)
        {
            return GenTicks.TicksGame - LastSawEnemies <= ticks;
        }

        #endregion

        /* Environment
         * ---------------------------------------------------------   
         */

        #region Spotting

        public List<Thing> BeingTargetedBy
        {
            get
            {
                _targetedBy.Clear();
                if (targetedBy.Count == 0)
                {
                    return _targetedBy;
                }
                int now = GenTicks.TicksGame;
                for (int i = 0; i < targetedBy.Count; i++)
                {
                    Pair<Thing, int> pair = targetedBy[i];
                    if (now - pair.Second > 240 || !IsLiveTargeter(pair.First))
                    {
                        // Remove the cached reference as well as excluding it from
                        // this query. The original order of live threats is preserved.
                        if (now - pair.Second <= 240 && !reportedInvalidTargeter)
                        {
                            reportedInvalidTargeter = true;
                            Log.Message("[CAI-5000] Cover threat lifecycle: pruned a stale incoming attacker.");
                        }
                        targetedBy.RemoveAt(i--);
                        continue;
                    }
                    _targetedBy.Add(pair.First);
                }
                return _targetedBy;
            }
        }
        public AIEnvThings AllEnemies
        {
	        [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => enemies;
        }
        public int NumEnemies
        {
            get;
            set;
        }
        public IEnumerator<AIEnvAgentInfo> EnemiesVisible()
        {
            return enemies.GetEnumerator(AIEnvAgentState.visible);
        }
        public IEnumerator<AIEnvAgentInfo> EnemiesNearBy()
        {
            return enemies.GetEnumerator(AIEnvAgentState.visible);
        }
        public IEnumerator<AIEnvAgentInfo> Enemies()
        {
            return enemies.GetEnumerator(AIEnvAgentState.unknown);
        }
        public IEnumerator<AIEnvAgentInfo> MeleeEnemiesNearBy()
        {
            return enemies.GetEnumerator(AIEnvAgentState.melee & AIEnvAgentState.melee);
        }
        public IEnumerator<AIEnvAgentInfo> EnemiesWhere(AIEnvAgentState customState)
        {
            return enemies.GetEnumerator(customState);
        }
        public void ReSetEnemies(HashSet<AIEnvAgentInfo> items)
        {
            enemies.ClearAndAddRange(items);
            NumEnemies = enemies.Count;
        }
        public void ReSetEnemies(Dictionary<Thing, AIEnvAgentInfo> dict)
        {
            enemies.ClearAndAddRange(dict);
            NumEnemies = enemies.Count;
        }
        public void ReSetEnemies()
        {
            enemies.Clear();
            NumEnemies = 0;
        }

        public AIEnvThings AllAllies
        {
	        [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => allies;
        }
        public int NumAllies
        {
            get;
            set;
        }
        public IEnumerator<AIEnvAgentInfo> AlliesNearBy()
        {
            return allies.GetEnumerator(AIEnvAgentState.nearby);
        }
        public IEnumerator<AIEnvAgentInfo> Allies()
        {
            return allies.GetEnumerator(AIEnvAgentState.unknown);
        }
        public IEnumerator<AIEnvAgentInfo> AlliesWhere(AIEnvAgentState customState)
        {
            return allies.GetEnumerator(customState);
        }
        public void ReSetAllies(HashSet<AIEnvAgentInfo> items)
        {
            allies.ClearAndAddRange(items);
            NumAllies = allies.Count;
        }
        public void ReSetAllies(Dictionary<Thing, AIEnvAgentInfo> dict)
        {
            allies.ClearAndAddRange(dict);
            NumAllies = allies.Count;
        }
        public void ReSetAllies()
        {
            allies.Clear();
            NumAllies = 0;
        }

        private static bool reportedInvalidTargeter;

        private static bool IsLiveTargeter(Thing thing)
        {
            return thing != null && !thing.Destroyed && thing.Spawned && thing.Map != null &&
                   !(thing is Pawn pawn && pawn.Dead);
        }

        public void BeingTargeted(Thing targeter)
        {
            if (!IsLiveTargeter(targeter))
            {
                return;
            }
            int now = GenTicks.TicksGame;
            targetedBy.RemoveAll(t => now - t.Second > 90 || t.First == targeter || !IsLiveTargeter(t.First));
            targetedBy.Add(new Pair<Thing, int>(targeter, now));
        }

        #endregion


        public void PostDeSpawn()
        {
	        enemies?.Clear();
	        allies?.Clear();
	        targetedBy?.Clear();
        }
    }
}

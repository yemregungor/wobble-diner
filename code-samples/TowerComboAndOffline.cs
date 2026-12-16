// Wobble Diner — code samples (excerpts from TowerCombo.cs and OfflineEarnings.cs)

using System;
using UnityEngine;

namespace WobbleDiner
{
    /// <summary>
    /// Trip combo: the risk/reward core of the game. Each new table served in one trip raises the payout
    /// (1st ×1, 2nd ×1.5, 3rd ×2, 4th+ ×2.5), so carrying a taller, wobblier tower pays more.
    /// A trip starts when the player picks up from a station and ends when the tray is empty.
    /// A collapse resets the multiplier to ×1. Helpers are not affected.
    /// </summary>
    public partial class TowerCombo : MonoBehaviour
    {
        public static readonly float[] Steps = { 1f, 1.5f, 2f, 2.5f };

        public static int Tables { get; private set; }
        public static float MultFor(int tables) => Steps[Mathf.Clamp(tables, 0, Steps.Length - 1)];
        public static float CurrentMult => Enabled ? MultFor(Tables) : 1f;

        // measurement: how many tables per trip (1, 2, 3, 4, 5+) — used to tune the curve
        public static readonly int[] TripHistogram = new int[6];

        // statics survive domain-reload-free play mode, so they are reset explicitly
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Tables = 0;
            for (int i = 0; i < TripHistogram.Length; i++) TripHistogram[i] = 0;
        }

        /// <summary>Picking up from a station starts a new trip.</summary>
        public static void OnPickup() => ResetTables();

        /// <summary>A table's order was completed (payout already multiplied by CurrentMult).</summary>
        public static void OnTableServed(Vector3 tablePos, float appliedMult)
        {
            if (!Enabled) return;
            Tables++;
            if (appliedMult > 1.01f) ShowFloatingText(tablePos, appliedMult);
        }

        void OnCollapsed(StackController s, CollapseInfo info) => ResetTables();

        static void ResetTables()
        {
            if (Tables <= 0) return;
            TripHistogram[Mathf.Min(Tables, TripHistogram.Length - 1)]++;
            Tables = 0;
        }
    }

    /// <summary>
    /// Offline earnings without guesswork: the game measures what the hired helpers actually earn per minute
    /// over the venue's lifetime and uses that rate while the player is away (with an efficiency factor and
    /// a cap in hours). The money is not auto-added: it collects in a tip jar in the café that the player walks to.
    /// </summary>
    public partial class OfflineEarnings : MonoBehaviour
    {
        [NonSerialized] public long helperEarnedTotal;
        [NonSerialized] public float helperSecondsTotal;
        public int Pending { get; private set; }

        /// <summary>Measured helper income (cash/min); a placeholder rate until there is at least one minute of data.</summary>
        public float RatePerMin
        {
            get
            {
                int helpers = HelperService.HiredCount;
                if (helpers <= 0 || config == null) return 0f;
                if (helperSecondsTotal >= 60f && helperEarnedTotal > 0) return helperEarnedTotal / (helperSecondsTotal / 60f);
                return config.offlineFallbackPerHelperPerMin * helpers;
            }
        }

        /// <summary>The jar never holds more than offlineCapHours of income.</summary>
        public int CapAmount(float rate) =>
            config == null ? 0 : Mathf.RoundToInt(rate * config.offlineCapHours * 60f * config.offlineEfficiency);

        /// <summary>Called by SaveService after loading: adds the time away to the jar.</summary>
        public void OnLoaded(SaveData d, VenueSave v)
        {
            helperEarnedTotal = v != null ? v.helperEarnedTotal : 0;
            helperSecondsTotal = v != null ? v.helperSecondsTotal : 0f;
            Pending = v != null ? Mathf.Max(0, v.offlinePending) : 0;
            if (config == null || d.savedAtUtcTicks <= 0) return;

            double away = (DateTime.UtcNow - new DateTime(d.savedAtUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            if (away < config.offlineMinAwaySeconds) return;
            float minutes = (float)(Math.Min(away, config.offlineCapHours * 3600.0) / 60.0);
            float rate = RatePerMin;
            if (rate <= 0f) return;

            int add = Mathf.RoundToInt(rate * minutes * config.offlineEfficiency);
            int before = Pending;
            Pending = Mathf.Min(Pending + add, Mathf.Max(Pending, CapAmount(rate)));
            if (Pending > before) _needSave = true;   // save the new timestamp now so the same absence is never counted twice
        }
    }
}

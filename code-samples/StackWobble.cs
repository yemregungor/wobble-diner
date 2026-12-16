// Wobble Diner — code sample (excerpt from StackController.cs)
// The tray tower is NOT a pile of rigidbodies while it is carried: physics stacks jitter, explode and
// are expensive on low-end phones. Instead each item is one link of an angular spring chain, simulated
// in tray space, and only turns into rigidbodies when it falls (CollapseService).
//
// Model (x = right, z = forward, per link i):
//   θ_i  : tilt of link i (2D, radians)          ω_i : its angular velocity
//   ω̇_i = −k_i·θ_i − c·ω_i + g·load_i·θ_i       (spring back, damping, gravity pulls a tall load over)
//   k_i  = K · grip / (1 + loadFactor · load_i)   (load_i = weight of item i and everything above it)
//   Each frame the tray's change of velocity Δv kicks every link:
//   ω_i −= inertiaGain · heightGrowth^level · f_i · Δv
//   f_i  = 1 / (support_i · weightRatio_i)  → a light or unstable item under a heavy one shakes more
// Item i's total lean is Σθ_j (j ≤ i). The Balance Meter = max lean / maxLeanDeg × 100; above 100 it falls.
//
// This is an excerpt: item bookkeeping, visuals pooling, melting ice cream and FX were removed.

using UnityEngine;

namespace WobbleDiner
{
    public partial class StackController : MonoBehaviour
    {
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            // tray velocity change this frame (only part of the turning sway reaches the stack)
            Vector3 dv = Vector3.zero;
            if (_hasPrev && dt > 0f)
            {
                Vector3 v = (p - _prevPos) / dt;
                v.y = 0f;
                if ((p - _prevPos).sqrMagnitude > 1f) { v = Vector3.zero; _prevVel = Vector3.zero; }   // teleport
                else if (mover != null)
                {
                    Vector3 bodyV = mover.Velocity; bodyV.y = 0f;
                    v = bodyV + config.turnSwayFactor * (v - bodyV);
                }
                dv = v - _prevVel;
                _prevVel = v;
            }
            _prevPos = p;
            _hasPrev = true;

            // bumping into something: a velocity change bigger than normal acceleration is amplified
            Vector3 impact = Vector3.zero;
            if (mover != null && dt > 0f)
            {
                Vector3 bv = mover.Velocity;
                Vector3 bdv = _hasBodyPrev ? bv - _prevBodyVel : Vector3.zero;
                _prevBodyVel = bv;
                _hasBodyPrev = true;
                float normalMax = Mathf.Max(mover.config.acceleration, mover.config.deceleration) * dt * 1.5f;
                float m = bdv.magnitude;
                if (m > normalMax && m < 20f) impact = bdv / m * (m - normalMax) * (config.impactBoost - 1f);
            }

            float spillK = SpillService.WobbleAt(p);                                // a spill on the floor makes it worse
            if (isPlayer) dv += WindService.PlayerDv(dt) * WindSensitivity;         // sea breeze at the Beach Bar

            if (dt > 0f && _items.Count > 0) Simulate(dt, Quaternion.Inverse(rot) * ((dv + impact) * spillK));
            Pose(p, rot);

            if (autoCollapse && Meter > 100f && _items.Count > 0 && Time.unscaledTime >= _immuneUntil)
                DoCollapse();   // the top part becomes real rigidbodies and falls
        }

        void Simulate(float dt, Vector3 dvLocal)
        {
            int n = _items.Count;
            Vector2 impulse = new Vector2(dvLocal.x, dvLocal.z);
            if (_k.Length < n) { _k = new float[n * 2]; _f = new float[n * 2]; _loads = new float[n * 2]; }

            // load carried by each link, stiffness and shake factor
            float load = 0f;
            for (int i = n - 1; i >= 0; i--) { load += _items[i].item.weight; _loads[i] = load; }
            for (int i = 0; i < n; i++)
            {
                float below = i == 0 ? 1f : _items[i - 1].item.stability;
                float support = below * (0.5f + 0.5f * _items[i].item.stability);
                float ratio = i == 0 ? 1f : Mathf.Clamp(_items[i - 1].item.weight / Mathf.Max(0.01f, _items[i].item.weight),
                                                        config.weightRatioMin, config.weightRatioMax);
                _k[i] = config.baseStiffness * config.grip * GripMultiplier / (1f + config.loadFactor * _loads[i]);
                _f[i] = 1f / Mathf.Max(0.05f, support * ratio);
            }

            // impulse: higher links get more (tall items count as several levels), growth is soft-capped
            float lv = 0f, soft = Mathf.Max(0, config.heightGrowthSoftCap - 1);
            for (int i = 0; i < n; i++)
            {
                float hf = Mathf.Pow(config.heightGrowth, Mathf.Min(lv, soft))
                         * Mathf.Pow(config.heightGrowthAbove, Mathf.Max(0f, lv - soft));
                _items[i].omega -= config.inertiaGain * hf * _f[i] * impulse;
                lv += Mathf.Max(0.5f, _items[i].item.levels);
            }

            // spring + damping with fixed sub-steps (~240 Hz, semi-implicit Euler) for stability at any frame rate
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / (1f / 240f)), 1, 16);
            float h = dt / steps;
            float linkMax = config.linkMaxDeg * Mathf.Deg2Rad;
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < n; i++)
                {
                    var e = _items[i];
                    Vector2 acc = -_k[i] * e.theta - config.damping * e.omega + config.gravityTipping * _loads[i] * e.theta;
                    e.omega += acc * h;
                    e.theta += e.omega * h;
                    if (e.theta.magnitude > linkMax) { e.theta = e.theta.normalized * linkMax; e.omega *= 0.5f; }
                }
            }
        }

        /// <summary>Places each item on top of the previous one using the accumulated tilt; also computes the meter.</summary>
        void Pose(Vector3 basePos, Quaternion rot)
        {
            Vector2 cum = Vector2.zero;
            float maxLean = 0f;
            Vector3 b = basePos;
            for (int i = 0; i < _items.Count; i++)
            {
                var e = _items[i];
                cum += e.theta;
                maxLean = Mathf.Max(maxLean, cum.magnitude);
                Quaternion r = rot * Quaternion.Euler(cum.y * Mathf.Rad2Deg, 0f, -cum.x * Mathf.Rad2Deg);
                Vector3 up = r * Vector3.up;
                float hgt = e.item.height;
                e.worldPos = b + up * (hgt * 0.5f);
                e.worldRot = r;
                if (e.visual != null) e.visual.SetPositionAndRotation(e.worldPos, e.worldRot);
                b += up * hgt;
            }
            Meter = _items.Count == 0 ? 0f : maxLean * Mathf.Rad2Deg / Mathf.Max(1f, config.maxLeanDeg) * 100f;
        }
    }
}

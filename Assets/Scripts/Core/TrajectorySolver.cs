using System;
using UnityEngine;

namespace ProjectileLab33.Core
{
    /// <summary>
    /// Решатель траекторий: аналитическая модель (без сопротивления воздуха)
    /// и численная модель (RK4 с линейным сопротивлением F = -k*v).
    /// </summary>
    public static class TrajectorySolver
    {
        public const float DefaultTimeStep = 0.01f;
        public const float MaxSimulationTime = 120f;

        public static TrajectoryResult Solve(LaunchParameters parameters, Color color, string label = null, float dt = DefaultTimeStep)
        {
            dt = Mathf.Clamp(dt, 0.001f, 0.05f);

            TrajectoryResult result = parameters.modelType == PhysicsModelType.AnalyticalNoDrag
                ? SolveAnalytical(parameters, dt)
                : SolveNumericalRK4(parameters, dt);

            result.id = Guid.NewGuid().ToString("N");
            result.color = color;
            result.label = string.IsNullOrWhiteSpace(label) ? parameters.ToShortSummary() : label;
            return result;
        }

        public static TrajectoryResult SolveAnalytical(LaunchParameters p, float dt = DefaultTimeStep)
        {
            float rad = p.launchAngleDeg * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(rad);
            float sinA = Mathf.Sin(rad);

            float vx0 = p.initialSpeed * cosA;
            float vy0 = p.initialSpeed * sinA;
            float g = p.gravity;
            float h0 = p.initialHeight;

            float tPeak = vy0 > 0f ? vy0 / g : 0f;
            float yPeak = vy0 > 0f ? h0 + vy0 * tPeak - 0.5f * g * tPeak * tPeak : h0;
            float xPeak = vx0 * tPeak;

            float discriminant = vy0 * vy0 + 2f * g * h0;
            float tFlight = (vy0 + Mathf.Sqrt(Mathf.Max(0f, discriminant))) / g;
            tFlight = Mathf.Max(0f, tFlight);

            float xImpact = vx0 * tFlight;
            float vyImpact = vy0 - g * tFlight;
            float vImpact = Mathf.Sqrt(vx0 * vx0 + vyImpact * vyImpact);

            TrajectoryResult result = new TrajectoryResult
            {
                parameters = p,
                startPoint = new Vector2(0f, h0),
                peakPoint = new Vector2(xPeak, yPeak),
                peakTime = tPeak,
                impactPoint = new Vector2(xImpact, 0f),
                flightTime = tFlight,
                rangeX = Mathf.Max(0f, xImpact),
                maxHeightY = Mathf.Max(h0, yPeak),
                impactSpeed = vImpact
            };

            if (tFlight <= 1e-5f)
            {
                result.samples.Add(new TrajectorySample
                {
                    time = 0f,
                    position = new Vector2(0f, h0),
                    velocity = new Vector2(vx0, vy0)
                });
                return result;
            }

            int steps = Mathf.Max(1, Mathf.CeilToInt(tFlight / dt));
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Min(i * dt, tFlight);
                float x = vx0 * t;
                float y = Mathf.Max(0f, h0 + vy0 * t - 0.5f * g * t * t);
                float vx = vx0;
                float vy = vy0 - g * t;

                result.samples.Add(new TrajectorySample
                {
                    time = t,
                    position = new Vector2(x, y),
                    velocity = new Vector2(vx, vy)
                });
            }

            TrajectorySample last = result.samples[result.samples.Count - 1];
            last.time = tFlight;
            last.position = new Vector2(xImpact, 0f);
            last.velocity = new Vector2(vx0, vyImpact);
            result.samples[result.samples.Count - 1] = last;

            return result;
        }

        public static TrajectoryResult SolveNumericalRK4(LaunchParameters p, float dt = DefaultTimeStep)
        {
            float rad = p.launchAngleDeg * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(0f, p.initialHeight);
            Vector2 vel = new Vector2(p.initialSpeed * Mathf.Cos(rad), p.initialSpeed * Mathf.Sin(rad));
            float t = 0f;
            float k = p.dragCoefficient;
            float g = p.gravity;

            TrajectoryResult result = new TrajectoryResult
            {
                parameters = p,
                startPoint = pos,
                peakPoint = pos,
                peakTime = 0f
            };

            result.samples.Add(new TrajectorySample
            {
                time = 0f,
                position = pos,
                velocity = vel
            });

            while (t < MaxSimulationTime)
            {
                float step = Mathf.Min(dt, MaxSimulationTime - t);
                Vector2 prevPos = pos;
                Vector2 prevVel = vel;
                float prevT = t;

                RK4Step(prevPos, prevVel, k, g, step, out Vector2 nextPos, out Vector2 nextVel);
                float nextT = prevT + step;

                if (nextVel.y > 0f && nextPos.y > result.peakPoint.y)
                {
                    result.peakPoint = nextPos;
                    result.peakTime = nextT;
                }
                else if (prevVel.y >= 0f && nextVel.y < 0f && prevPos.y > result.peakPoint.y)
                {
                    result.peakPoint = prevPos;
                    result.peakTime = prevT;
                }

                if (nextPos.y <= 0f && nextT > 0f)
                {
                    float dy = nextPos.y - prevPos.y;
                    float frac = Mathf.Abs(dy) > 1e-6f ? Mathf.Clamp01(-prevPos.y / dy) : 0f;

                    Vector2 hitPos = new Vector2(Mathf.Lerp(prevPos.x, nextPos.x, frac), 0f);
                    Vector2 hitVel = Vector2.Lerp(prevVel, nextVel, frac);
                    float hitTime = Mathf.Lerp(prevT, nextT, frac);

                    result.samples.Add(new TrajectorySample
                    {
                        time = hitTime,
                        position = hitPos,
                        velocity = hitVel
                    });

                    result.impactPoint = hitPos;
                    result.flightTime = hitTime;
                    result.rangeX = Mathf.Max(0f, hitPos.x);
                    result.maxHeightY = Mathf.Max(p.initialHeight, result.peakPoint.y);
                    result.impactSpeed = hitVel.magnitude;
                    return result;
                }

                pos = nextPos;
                vel = nextVel;
                t = nextT;

                result.samples.Add(new TrajectorySample
                {
                    time = t,
                    position = pos,
                    velocity = vel
                });
            }

            result.impactPoint = pos;
            result.flightTime = t;
            result.rangeX = Mathf.Max(0f, pos.x);
            result.maxHeightY = Mathf.Max(p.initialHeight, result.peakPoint.y);
            result.impactSpeed = vel.magnitude;
            return result;
        }

        private static void RK4Step(Vector2 p0, Vector2 v0, float k, float g, float h, out Vector2 pOut, out Vector2 vOut)
        {
            Vector2 k1v = Acceleration(v0, k, g);
            Vector2 k1p = v0;

            Vector2 v2 = v0 + 0.5f * h * k1v;
            Vector2 k2v = Acceleration(v2, k, g);
            Vector2 k2p = v2;

            Vector2 v3 = v0 + 0.5f * h * k2v;
            Vector2 k3v = Acceleration(v3, k, g);
            Vector2 k3p = v3;

            Vector2 v4 = v0 + h * k3v;
            Vector2 k4v = Acceleration(v4, k, g);
            Vector2 k4p = v4;

            pOut = p0 + (h / 6f) * (k1p + 2f * k2p + 2f * k3p + k4p);
            vOut = v0 + (h / 6f) * (k1v + 2f * k2v + 2f * k3v + k4v);
        }

        private static Vector2 Acceleration(Vector2 v, float k, float g)
        {
            return new Vector2(-k * v.x, -g - k * v.y);
        }
    }
}

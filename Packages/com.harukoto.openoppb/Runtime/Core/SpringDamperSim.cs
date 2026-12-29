using System;

namespace Harukoto.OpenOPPB
{
    public static class SpringDamperSim
    {
        public static float PeakAbsDisplacement(
            float omega0Hz,
            float zeta,
            float driveHz,
            float driveAmplitude,
            float driveSeconds,
            float totalSeconds,
            int stepsPerSecond
        )
        {
            var omega = SpringDamperMapping.OmegaRad(omega0Hz);
            var dt = 1f / Math.Max(60, stepsPerSecond);
            var steps = (int)Math.Ceiling(totalSeconds / dt);
            var x = 0f;
            var v = 0f;
            var peak = 0f;
            for (var i = 0; i < steps; i++)
            {
                var t = i * dt;
                var yAcc = DriveAcceleration(t, driveHz, driveAmplitude, driveSeconds);
                Integrate(ref x, ref v, yAcc, omega, zeta, dt);
                var abs = Math.Abs(x);
                if (abs > peak)
                {
                    peak = abs;
                }
            }

            return peak;
        }

        public static float DriveAcceleration(
            float t,
            float driveHz,
            float driveAmplitude,
            float driveSeconds
        )
        {
            if (t < 0f || t > driveSeconds)
            {
                return 0f;
            }

            var omega = SpringDamperMapping.OmegaRad(driveHz);
            return driveAmplitude * omega * omega * (float)Math.Cos(omega * t);
        }

        static void Integrate(
            ref float x,
            ref float v,
            float yAcc,
            float omega,
            float zeta,
            float dt
        )
        {
            float Accel(float px, float pv)
            {
                return -2f * zeta * omega * pv - omega * omega * px - yAcc;
            }

            var k1x = v;
            var k1v = Accel(x, v);
            var k2x = v + 0.5f * dt * k1v;
            var k2v = Accel(x + 0.5f * dt * k1x, v + 0.5f * dt * k1v);
            var k3x = v + 0.5f * dt * k2v;
            var k3v = Accel(x + 0.5f * dt * k2x, v + 0.5f * dt * k2v);
            var k4x = v + dt * k3v;
            var k4v = Accel(x + dt * k3x, v + dt * k3v);
            x += dt * (k1x + 2f * k2x + 2f * k3x + k4x) / 6f;
            v += dt * (k1v + 2f * k2v + 2f * k3v + k4v) / 6f;
        }
    }
}

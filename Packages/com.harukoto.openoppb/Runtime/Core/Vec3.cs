using System;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public struct Vec3
    {
        public float X;
        public float Y;
        public float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec3 Zero
        {
            get { return new Vec3(0f, 0f, 0f); }
        }

        public static Vec3 One
        {
            get { return new Vec3(1f, 1f, 1f); }
        }

        public float Magnitude
        {
            get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); }
        }

        public Vec3 Normalized
        {
            get
            {
                var mag = Magnitude;
                if (mag < 1e-8f)
                {
                    return new Vec3(0f, 0f, 1f);
                }

                return new Vec3(X / mag, Y / mag, Z / mag);
            }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b)
        {
            return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }

        public static Vec3 operator -(Vec3 a, Vec3 b)
        {
            return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }

        public static Vec3 operator *(Vec3 a, float s)
        {
            return new Vec3(a.X * s, a.Y * s, a.Z * s);
        }
    }
}

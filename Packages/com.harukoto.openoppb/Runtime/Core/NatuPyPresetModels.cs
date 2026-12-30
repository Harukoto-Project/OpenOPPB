using System;
using System.Collections.Generic;
using System.Globalization;

namespace Harukoto.OpenOPPB
{
    [Serializable]
    public sealed class NatuPyPresetFile
    {
        public NatuPyStandardPreset[] Presets;
    }

    [Serializable]
    public sealed class NatuPyStandardPreset
    {
        public float VolumeMl;
        public string Condition;
        public bool LowReliability;
        public string ReliabilityNote;
        public float Omega0Hz;
        public float Zeta;
        public float Gain;
        public float Pull;
        public float Spring;
        public float Momentum;
        public float Stiffness;
        public float Immobile;
        public float Gravity;
        public float GravityFalloff;
        public float MaxAngle;
        public float StretchMotion;
        public float MaxStretch;
        public float MaxSquish;
        public WaterBalloonSettings WaterBalloon;
        public float WalkPeak;
        public float RunPeak;
        public float JumpPeak;
        public float StopAfterglowSeconds;
    }

    public static class NatuPyPresetJson
    {
        public static NatuPyPresetFile Deserialize(string json)
        {
            var parser = new Parser(json ?? "");
            var root = parser.ReadValue() as Dictionary<string, object>;
            var list =
                root != null && root.ContainsKey("Presets")
                    ? root["Presets"] as List<object>
                    : null;
            var result = new NatuPyPresetFile();
            if (list == null)
                return result;
            result.Presets = new NatuPyStandardPreset[list.Count];
            for (var i = 0; i < list.Count; i++)
                result.Presets[i] = ReadPreset(list[i] as Dictionary<string, object>);
            return result;
        }

        static NatuPyStandardPreset ReadPreset(Dictionary<string, object> d)
        {
            var p = new NatuPyStandardPreset();
            p.VolumeMl = Number(d, "VolumeMl");
            p.Condition = String(d, "Condition");
            p.LowReliability = Boolean(d, "LowReliability");
            p.ReliabilityNote = String(d, "ReliabilityNote");
            p.Omega0Hz = Number(d, "Omega0Hz");
            p.Zeta = Number(d, "Zeta");
            p.Gain = Number(d, "Gain");
            p.Pull = Number(d, "Pull");
            p.Spring = Number(d, "Spring");
            p.Momentum = Number(d, "Momentum");
            p.Stiffness = Number(d, "Stiffness");
            p.Immobile = Number(d, "Immobile");
            p.Gravity = Number(d, "Gravity");
            p.GravityFalloff = Number(d, "GravityFalloff");
            p.MaxAngle = Number(d, "MaxAngle");
            p.StretchMotion = Number(d, "StretchMotion");
            p.MaxStretch = Number(d, "MaxStretch");
            p.MaxSquish = Number(d, "MaxSquish");
            p.WalkPeak = Number(d, "WalkPeak");
            p.RunPeak = Number(d, "RunPeak");
            p.JumpPeak = Number(d, "JumpPeak");
            p.StopAfterglowSeconds = Number(d, "StopAfterglowSeconds");
            var w = d.ContainsKey("WaterBalloon")
                ? d["WaterBalloon"] as Dictionary<string, object>
                : null;
            p.WaterBalloon = new WaterBalloonSettings();
            if (w != null)
            {
                p.WaterBalloon.Enabled = Boolean(w, "Enabled");
                p.WaterBalloon.SecondaryBlendWeight = Number(w, "SecondaryBlendWeight");
                p.WaterBalloon.SecondaryOmegaRatio = Number(w, "SecondaryOmegaRatio");
                p.WaterBalloon.SecondaryZetaRatio = Number(w, "SecondaryZetaRatio");
                p.WaterBalloon.VolumePreserveStrength = Number(w, "VolumePreserveStrength");
                p.WaterBalloon.AfterglowBoost = Number(w, "AfterglowBoost");
                var f = w.ContainsKey("SecondaryForces")
                    ? w["SecondaryForces"] as Dictionary<string, object>
                    : null;
                if (f != null)
                    p.WaterBalloon.SecondaryForces = ReadForces(f);
            }
            return p;
        }

        internal static PhysBoneForces ReadForces(Dictionary<string, object> d)
        {
            var f = new PhysBoneForces();
            f.Pull = Number(d, "Pull");
            f.Spring = Number(d, "Spring");
            f.Momentum = Number(d, "Momentum");
            f.Stiffness = Number(d, "Stiffness");
            f.Immobile = Number(d, "Immobile");
            f.Gravity = Number(d, "Gravity");
            f.GravityFalloff = Number(d, "GravityFalloff");
            f.MaxAngle = Number(d, "MaxAngle");
            f.StretchMotion = Number(d, "StretchMotion");
            f.MaxStretch = Number(d, "MaxStretch");
            f.MaxSquish = Number(d, "MaxSquish");
            f.Omega0Hz = Number(d, "Omega0Hz");
            f.Zeta = Number(d, "Zeta");
            return f;
        }

        static float Number(Dictionary<string, object> d, string k)
        {
            return d.ContainsKey(k) ? Convert.ToSingle(d[k], CultureInfo.InvariantCulture) : 0f;
        }

        static string String(Dictionary<string, object> d, string k)
        {
            return d.ContainsKey(k) ? d[k] as string : "";
        }

        static bool Boolean(Dictionary<string, object> d, string k)
        {
            return d.ContainsKey(k) && d[k] is bool && (bool)d[k];
        }

        sealed class Parser
        {
            readonly string s;
            int i;

            public Parser(string value)
            {
                s = value;
            }

            public object ReadValue()
            {
                Space();
                if (i >= s.Length)
                    return null;
                if (s[i] == '{')
                    return Object();
                if (s[i] == '[')
                    return Array();
                if (s[i] == '"')
                    return Text();
                if (s[i] == 't')
                {
                    i += 4;
                    return true;
                }
                if (s[i] == 'f')
                {
                    i += 5;
                    return false;
                }
                if (s[i] == 'n')
                {
                    i += 4;
                    return null;
                }
                var start = i;
                while (i < s.Length && "-+0123456789.eE".IndexOf(s[i]) >= 0)
                    i++;
                return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
            }

            Dictionary<string, object> Object()
            {
                var d = new Dictionary<string, object>();
                i++;
                Space();
                while (i < s.Length && s[i] != '}')
                {
                    var k = Text();
                    Space();
                    i++;
                    d[k] = ReadValue();
                    Space();
                    if (s[i] == ',')
                    {
                        i++;
                        Space();
                    }
                }
                i++;
                return d;
            }

            List<object> Array()
            {
                var a = new List<object>();
                i++;
                Space();
                while (i < s.Length && s[i] != ']')
                {
                    a.Add(ReadValue());
                    Space();
                    if (s[i] == ',')
                    {
                        i++;
                        Space();
                    }
                }
                i++;
                return a;
            }

            string Text()
            {
                i++;
                var b = new System.Text.StringBuilder();
                while (i < s.Length && s[i] != '"')
                {
                    if (s[i] == '\\')
                    {
                        i++;
                        var c = s[i++];
                        b.Append(
                            c == 'n' ? '\n'
                            : c == 'r' ? '\r'
                            : c == 't' ? '\t'
                            : c
                        );
                    }
                    else
                        b.Append(s[i++]);
                }
                i++;
                return b.ToString();
            }

            void Space()
            {
                while (i < s.Length && char.IsWhiteSpace(s[i]))
                    i++;
            }
        }
    }
}

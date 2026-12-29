using System;
using System.Collections.Generic;
using System.Text;

namespace Harukoto.OpenOPPB
{
    public static class BoneNameMatcher
    {
        static readonly string[] BreastTokens =
        {
            "breast",
            "bust",
            "oppai",
            "mune",
            "boob",
            "tit",
            "pai",
            "胸",
            "むね",
            "おっぱい",
        };

        public static BoneMatch Match(IReadOnlyList<string> names)
        {
            var result = new BoneMatch();
            if (names == null || names.Count == 0)
            {
                return result;
            }

            var bestLeft = -1;
            var bestRight = -1;
            var bestLeftScore = int.MinValue;
            var bestRightScore = int.MinValue;

            for (var i = 0; i < names.Count; i++)
            {
                var name = names[i] ?? string.Empty;
                if (!IsBreastCandidate(name))
                {
                    continue;
                }

                var side = DetectSide(name);
                var score = Score(name);
                if (side == BoneSide.Left && score > bestLeftScore)
                {
                    bestLeftScore = score;
                    bestLeft = i;
                }
                else if (side == BoneSide.Right && score > bestRightScore)
                {
                    bestRightScore = score;
                    bestRight = i;
                }
            }

            if (bestLeft >= 0)
            {
                result.LeftIndex = bestLeft;
                result.LeftName = names[bestLeft];
            }

            if (bestRight >= 0)
            {
                result.RightIndex = bestRight;
                result.RightName = names[bestRight];
            }

            result.FoundBoth = bestLeft >= 0 && bestRight >= 0;
            return result;
        }

        public static bool IsBreastCandidate(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            var normalized = Normalize(name);
            for (var i = 0; i < BreastTokens.Length; i++)
            {
                if (normalized.IndexOf(BreastTokens[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static BoneSide DetectSide(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return BoneSide.None;
            }

            var raw = name.Trim();
            var lower = raw.ToLowerInvariant();
            var compact = Normalize(raw);

            if (ContainsSideToken(lower, compact, true))
            {
                return BoneSide.Left;
            }

            if (ContainsSideToken(lower, compact, false))
            {
                return BoneSide.Right;
            }

            return BoneSide.None;
        }

        static bool ContainsSideToken(string lower, string compact, bool left)
        {
            if (left)
            {
                if (
                    lower.Contains("left")
                    || lower.Contains("左")
                    || compact.Contains("hidari")
                    || HasBoundedLetter(lower, 'l')
                )
                {
                    return true;
                }
            }
            else
            {
                if (
                    lower.Contains("right")
                    || lower.Contains("右")
                    || compact.Contains("migi")
                    || HasBoundedLetter(lower, 'r')
                )
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasBoundedLetter(string lower, char letter)
        {
            for (var i = 0; i < lower.Length; i++)
            {
                if (lower[i] != letter)
                {
                    continue;
                }

                var prevOk = i == 0 || !char.IsLetterOrDigit(lower[i - 1]);
                var nextOk = i == lower.Length - 1 || !char.IsLetterOrDigit(lower[i + 1]);
                if (prevOk && nextOk)
                {
                    return true;
                }

                if (i == 0 && lower.Length > 1 && char.IsLetter(lower[1]))
                {
                    var rest = lower.Substring(1);
                    if (StartsWithBreastToken(rest))
                    {
                        return true;
                    }
                }

                if (i == lower.Length - 1 && i > 0)
                {
                    var head = lower.Substring(0, i);
                    if (EndsWithBreastToken(head))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool StartsWithBreastToken(string text)
        {
            var compact = Normalize(text);
            for (var i = 0; i < BreastTokens.Length; i++)
            {
                if (compact.StartsWith(BreastTokens[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static bool EndsWithBreastToken(string text)
        {
            var compact = Normalize(text);
            for (var i = 0; i < BreastTokens.Length; i++)
            {
                if (compact.EndsWith(BreastTokens[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static int Score(string name)
        {
            var compact = Normalize(name);
            var score = 0;
            if (compact.Contains("breast") || compact.Contains("bust") || compact.Contains("oppai"))
            {
                score += 8;
            }

            if (compact.Contains("mune") || compact.Contains("胸"))
            {
                score += 6;
            }

            if (compact.Contains("end") || compact.Contains("tip") || compact.Contains("先"))
            {
                score -= 4;
            }

            score -= compact.Length / 8;
            return score;
        }

        public static string Normalize(string name)
        {
            var builder = new StringBuilder(name.Length);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (char.IsLetterOrDigit(c) || c > 127)
                {
                    builder.Append(char.ToLowerInvariant(c));
                }
            }

            return builder.ToString();
        }
    }
}

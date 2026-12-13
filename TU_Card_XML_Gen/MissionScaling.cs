using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TU_Card_XML_Gen
{
    /// <summary>
    /// "// MISSION: CAP 5" (optionally "STEP 0.5"): buffs of existing cards used as mission (NPC) cards, built with
    /// CardBuilder's mission-mode rules so the game levels get exactly the values MissionTuner and the campaign sim
    /// tested.
    ///
    /// The values typed are the tuned 6-level design (its level 6), the same numbers as in MissionTuner's
    /// tuned_prototype.txt.  CAP is the highest mission level the campaign uses the card at; it becomes the card's
    /// top game level.  Game level j of an N-level card is mission level  L = CAP - (N - j) x STEP  (STEP 1 by default,
    /// so a 6-level card capped at 5 has game levels 2..6 = mission levels 1..5).  At mission level L:
    ///   - attack, health and skill values: typed x (0.5 + 0.5 (L - 1) / 5), rounded UP (0 stays 0, minimum 1)
    ///   - n and all: as typed on every level (no n-3 ladder), except Jam n: 1 at L1 up to the typed n at L6
    ///   - Jam c: typed c + (6 - L) ("every 1" is no c, as CardBuilder);  Flurry c: typed c + 4 at L1 down to the typed c at L6;  Flurry x stays as typed
    ///   - rarity: line 2's rarity word (Common .. Mythic) is written to the card (line 2 is otherwise ignored)
    /// Mission levels below 1 (game levels under the lowest one used) carry on down the same line.
    /// "// MISSION: OFF" goes back to normal buffs.  Single cards only (no fusion chains).
    /// </summary>
    internal class MissionScaling
    {
        public double Cap;
        public double Step = 1.0;
        public const double MinRatio = 0.5;
        public const int DesignLevels = 6;

        private static readonly Regex Directive = new Regex(@"^\s*mission\s*:\s*(?<rest>.*)$", RegexOptions.IgnoreCase);
        private static readonly Regex CapStep = new Regex(@"^(?:cap\s*)?(?<cap>\d+(?:\.\d+)?)(?:\s*,?\s*step\s*(?<step>\d+(?:\.\d+)?))?\s*$", RegexOptions.IgnoreCase);

        /// <summary>True if the comment is a MISSION directive; spec is the new setting (null = off).</summary>
        public static bool TryParseDirective(string commentText, out MissionScaling? spec)
        {
            spec = null;
            Match m = Directive.Match(commentText);
            if (!m.Success)
            {
                return false;
            }

            string rest = m.Groups["rest"].Value.Trim();
            if (rest.Equals("off", StringComparison.OrdinalIgnoreCase) || rest.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            Match cs = CapStep.Match(rest);
            if (!cs.Success)
            {
                throw new FormatException($"\"MISSION: {rest}\" isn't a mission setting - write it like \"MISSION: CAP 5\", \"MISSION: CAP 6 STEP 0.5\" or \"MISSION: OFF\".");
            }

            spec = new MissionScaling { Cap = double.Parse(cs.Groups["cap"].Value, CultureInfo.InvariantCulture) };
            if (cs.Groups["step"].Success)
            {
                spec.Step = double.Parse(cs.Groups["step"].Value, CultureInfo.InvariantCulture);
            }

            if (spec.Cap < 1 || spec.Cap > DesignLevels || spec.Step <= 0)
            {
                throw new FormatException($"\"MISSION: {rest}\": CAP must be 1 to {DesignLevels} and STEP above 0.");
            }

            return true;
        }

        public override string ToString() => $"cap {Cap.ToString(CultureInfo.InvariantCulture)}" + (Step != 1.0 ? $", step {Step.ToString(CultureInfo.InvariantCulture)}" : string.Empty);

        /// <summary>Mission level of game level j (1-based) of a card with levelCount levels.</summary>
        public double MissionLevel(int level, int levelCount) => Cap - (levelCount - level) * Step;

        /// <summary>CardBuilder's mission level curve, carried on below level 1.</summary>
        public static double Factor(double missionLevel) => MinRatio + (1.0 - MinRatio) * (missionLevel - 1.0) / (DesignLevels - 1);

        /// <summary>CardBuilder's mission rounding: up, after rounding to 9 decimals; 0 stays 0; never below 1.</summary>
        public static int Scale(int typed, double factor)
        {
            if (typed == 0)
            {
                return 0;
            }

            int v = (int)Math.Ceiling(Math.Round(typed * factor, 9));
            return Math.Max(v, 1);
        }

        /// <summary>CardBuilder's Get-LinearScaled: start at L1, end at L6, banker's rounding (PowerShell [Math]::Round).</summary>
        private static int Linear(double start, double end, double missionLevel)
        {
            double t = (DesignLevels - missionLevel) / (DesignLevels - 1);
            return (int)Math.Round(end + (start - end) * t);
        }

        /// <summary>
        /// Sets n, all and c on one level's skills from the typed skills (same order), by the mission rules.
        /// x was already scaled by the caller (with Factor); Flurry x is put back to the typed value.
        /// </summary>
        public static void ApplyCountAndCooldown(List<XElement> skills, List<XElement> typed, double missionLevel)
        {
            for (int i = 0; i < skills.Count && i < typed.Count; i++)
            {
                XElement s = skills[i];
                XElement t = typed[i];
                string id = (string?)t.Attribute("id") ?? string.Empty;

                s.SetAttributeValue("n", null);
                s.SetAttributeValue("all", null);
                s.SetAttributeValue("c", null);

                bool all = ((string?)t.Attribute("all")) == "1";
                int? n = int.TryParse((string?)t.Attribute("n"), out int nv) ? nv : null;
                int? c = int.TryParse((string?)t.Attribute("c"), out int cv) ? cv : null;

                if (all)
                {
                    s.SetAttributeValue("all", "1");
                }

                if (n != null)
                {
                    if (id == "jam" && !all)
                    {
                        int jn = Linear(1, n.Value, missionLevel);
                        if (jn > 1)
                        {
                            s.SetAttributeValue("n", jn);
                        }
                    }
                    else
                    {
                        s.SetAttributeValue("n", n.Value);
                    }
                }

                // CardBuilder drops "every 1" (a c of 1 is no c at all), so it never counts down.
                if (c != null && c.Value > 1)
                {
                    int cOut = id == "jam"
                        ? (int)Math.Round(c.Value + (DesignLevels - missionLevel), MidpointRounding.AwayFromZero)
                        : id == "flurry" ? Linear(c.Value + 4, c.Value, missionLevel) : c.Value;
                    s.SetAttributeValue("c", Math.Max(cOut, 1));
                }

                if (id == "flurry" && t.Attribute("x") != null)
                {
                    s.SetAttributeValue("x", (string?)t.Attribute("x"));
                }
            }
        }

        /// <summary>Rarity number for line 2's rarity word, or null if it has none.</summary>
        public static int? RarityFromLine(string line)
        {
            string[] names = { "common", "rare", "epic", "legendary", "vindicator", "mythic" };
            foreach (string word in Regex.Split(line, @"\s+"))
            {
                int k = Array.IndexOf(names, word.Trim().ToLowerInvariant());
                if (k >= 0)
                {
                    return k + 1;
                }
            }

            return null;
        }
    }
}

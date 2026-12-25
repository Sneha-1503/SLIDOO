using System;
using System.Collections.Generic;

namespace Slidoo
{
    public static class IndianLanguageCatalog
    {
        // English | Hinglish (Latin script).
        private const string Rows = @"Are you sure you want to quit?|Game band karna hai?
World|Duniya
Sliding World|Sliding World
Rewards ready|Rewards taiyaar
Unique levels completed|Alag levels complete
Island complete|Island complete
Visit|Dekho
Play Puzzle|Puzzle khelo
Reward ready|Reward taiyaar
Next reward|Agla reward
Claim reward|Reward lo
Place garden here|Garden yahan lagao
Empty|Khaali
Source|Shuruaat
Connect|Jodo
Destination|Manzil
Slide tiles to connect source and destination|Tiles slide karke shuruaat ko manzil se jodo
Reset task|Task phir se
Your world is alive!|Tumhari duniya jee uthi!
Island restored!|Island taiyaar!
Celebrate again|Phir celebrate karo
Level 120 complete|Level 120 complete
All nine tiles restored|Saari nau tiles taiyaar
Tap the empty slot to place your garden|Garden lagane ke liye khaali slot par tap karo
Drag final tile into empty slot|Aakhri tile ko khaali slot mein drag karo
Effects: reduced|Effects: kam
Effects: full|Effects: poore
Select the final garden tile first|Pehle final garden tile select karo
Choose a tile beside the empty slot|Khaali slot ke paas wali tile chuno
Drop inside the empty slot, or tap it|Khaali slot mein chhodo, ya uspe tap karo
Finding a route...|Raasta dhoondh rahe hain...
Slide the highlighted tile into the empty slot|Highlight wali tile khaali jagah mein slide karo
Reset this task for a shorter route|Chhote raaste ke liye task phir se shuru karo
Frames & Backgrounds|Frames aur backgrounds
Privacy Policy|Privacy policy
Online Rankings|Online ranking
Free daily spin|Roz free spin
One free spin daily|Roz ek free spin
Time Rush|Time rush
Move Master|Move master
Memory Master|Memory master
Puzzle Marathon|Puzzle marathon
Welcome to SLIDOO|SLIDOO mein swagat hai
Language|Bhasha
Settings|Settings
Sound|Awaaz
Music|Sangeet
Vibration|Vibration
Controls|Controls
Control Settings|Control settings
Play|Khelo
Back|Wapas
Cancel|Cancel karo
Save|Save karo
Close|Band karo
Menu|Menu
Paused|Ruka hua
Resume|Jaari rakho
Retry|Phir try karo
Next|Agla
Quit Game?|Game band karein?
How to play|Kaise khelein
Image Collection|Tasveer collection
Colored|Rangeen
Unlocked|Unlocked
Locked|Locked
Easy|Aasaan
Medium|Medium
Hard|Mushkil
Master|Master
Shop|Dukaan
Powerups|Powerups
Boards|Boards
Backgrounds|Backgrounds
Player Profile|Player profile
Choose avatar|Avatar chuno
Your name|Aapka naam
Guest|Guest
Continue as Guest|Guest banke khelo
Sign in with Google|Google se sign in karo
Sign Out|Sign out
Sign Out?|Sign out karein?
Got it|Samajh gaya
Leaderboard|Leaderboard
Your scores|Aapke scores
Refresh|Refresh
Achievements|Achievements
Challenges|Challenges
Daily missions|Daily missions
Weekly missions|Weekly missions
Daily Streak|Daily streak
Level {0}|Level {0}
Level {0} / {1}|Level {0} / {1}
Image {0}   {1}/4|Tasveer {0}   {1}/4
Colored {0}/30|Rangeen {0}/30
Unlocked {0}/30|Unlocked {0}/30
Day {0}|Din {0}
{0} coins|{0} sikke
{0} stars|{0} sitaare
{0} Moves|{0} moves
Moves    {0}|Moves    {0}";

        private static readonly string[] Codes = { "hi-Latn" };
        private static readonly Dictionary<string, string[]> Entries = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        static IndianLanguageCatalog()
        {
            foreach (string row in Rows.Split('\n'))
            {
                string[] values = row.Trim().Split('|');
                if (values.Length != 2) throw new InvalidOperationException("Invalid Indian translation: " + row);
                Entries.Add(values[0], values);
            }
        }
        public static string Translate(string source, string code)
        {
            int index = Array.IndexOf(Codes, code);
            return index >= 0 && Entries.TryGetValue(source, out string[] values) ? values[index + 1] : source;
        }
    }
}

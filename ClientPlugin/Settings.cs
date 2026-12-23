using System;
using System.IO;
using VRage.Input;

namespace HologramAligner
{
    /// <summary>The toggle key, stored in a small text file that the player can edit.</summary>
    public static class Settings
    {
        // One of the few keys the game doesn't use by default: "\" on US keyboards, "^" on German ones.
        public const MyKeys DefaultToggleKey = MyKeys.OemPipe;

        private const string Name = "ToggleKey";

        /// <summary>Reads the key and creates the file on the first start. Never throws.</summary>
        public static MyKeys LoadToggleKey(string path, Action<string> log)
        {
            try
            {
                if (File.Exists(path))
                    return ParseToggleKey(File.ReadAllLines(path), log);

                File.WriteAllLines(path, new[]
                {
                    "# Hologram Aligner: key to start and finish the alignment. Restart the game after a change.",
                    "# Examples: OemPipe (default, \\ on US and ^ on German keyboards), NumPad5, OemQuotes",
                    "# More key names are in the README. A key that the game uses, too, does both.",
                    Name + "=" + DefaultToggleKey
                });
            }
            catch (Exception e)
            {
                log("Settings not available, using the default key: " + e.Message);
            }
            return DefaultToggleKey;
        }

        public static MyKeys ParseToggleKey(string[] lines, Action<string> log)
        {
            foreach (string line in lines)
            {
                int separator = line.IndexOf('=');
                if (line.TrimStart().StartsWith("#") || separator < 0 ||
                    !line.Substring(0, separator).Trim().Equals(Name, StringComparison.OrdinalIgnoreCase))
                    continue;

                string value = line.Substring(separator + 1).Trim();
                // One name only: TryParse would also accept numbers and lists.
                if (value.Length > 0 && char.IsLetter(value[0]) && !value.Contains(",") &&
                    Enum.TryParse(value, true, out MyKeys key) && Enum.IsDefined(typeof(MyKeys), key) && IsUsable(key))
                    return key;

                log("Unknown or unusable key \"" + value + "\", using the default key");
                return DefaultToggleKey;
            }

            log("No " + Name + " in the settings, using the default key");
            return DefaultToggleKey;
        }

        /// <summary>No mouse buttons, and no modifiers, because the key only counts without them.</summary>
        private static bool IsUsable(MyKeys key)
        {
            switch (key)
            {
                case MyKeys.None:
                case MyKeys.LeftButton:
                case MyKeys.RightButton:
                case MyKeys.MiddleButton:
                case MyKeys.ExtraButton1:
                case MyKeys.ExtraButton2:
                case MyKeys.Escape:
                case MyKeys.Shift:
                case MyKeys.LeftShift:
                case MyKeys.RightShift:
                case MyKeys.Control:
                case MyKeys.LeftControl:
                case MyKeys.RightControl:
                case MyKeys.Alt:
                case MyKeys.LeftAlt:
                case MyKeys.RightAlt:
                    return false;
                default:
                    return true;
            }
        }
    }
}

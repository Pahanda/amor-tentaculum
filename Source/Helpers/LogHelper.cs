using LudeonTK;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;

namespace AmorTentaculum
{
    public static class LogHelper
    {
        public static void DebugLogMessage(string message, string logLevel = "info")
        {
            if (AmorTentaculumModSettings.enableLogging)
            {
                int settingsLevel = AmorTentaculumModSettings.debugLogLevel;

                switch (logLevel.ToLower())
                {
                    case "debug":
                        if (settingsLevel <= 0)
                            Log.Message("[<color='#CB78E3'>Amor Tentaculum</color> <color='#AAAAAA'>Debug</color>] " + message);
                        break;
                    case "info":
                        if (settingsLevel <= 1)
                            Log.Message("[<color='#CB78E3'>Amor Tentaculum</color> <color='#33AAAA'>Info</color>] " + message);
                        break;
                    case "warning":
                        if (settingsLevel <= 2)
                            Log.Warning("[<color='#CB78E3'>Amor Tentaculum</color> <color='#CCCC00'>Warning</color>] " + message);
                        break;
                    case "error":
                        if (settingsLevel <= 3)
                            Log.Error("[<color='#CB78E3'>Amor Tentaculum</color> <color='#CC0000'>Error</color>] " + message);
                        break;
                    default:
                        break;
                }
            }
        }
    }
}

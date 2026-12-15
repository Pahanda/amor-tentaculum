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

        public enum LogLevel : int
        {
            Trace = 0,
            Debug = 1,
            Info = 2,
            Warning = 3,
            Error = 4
        }
        public static void DebugLogMessage(string message, LogLevel severity = LogLevel.Debug)
        {
            if (AmorTentaculumModSettings.enableLogging)
            {
                int settingsLevel = AmorTentaculumModSettings.debugLogLevel;
                
                switch (severity)
                {
                    case LogLevel.Trace:
                        if (settingsLevel <= 0)
                            Log.Message("[<color='#CB78E3'>Amor Tentaculum</color> <color='#999999'>Trace</color>] " + message);
                        break;
                    case LogLevel.Debug:
                        if (settingsLevel <= 1)
                            Log.Message("[<color='#CB78E3'>Amor Tentaculum</color> <color='#AAAAAA'>Debug</color>] " + message);
                        break;
                    case LogLevel.Info:
                        if (settingsLevel <= 2)
                            Log.Message("[<color='#CB78E3'>Amor Tentaculum</color> <color='#33AAAA'>Info</color>] " + message);
                        break;
                    case LogLevel.Warning:
                        if (settingsLevel <= 3)
                            Log.Warning("[<color='#CB78E3'>Amor Tentaculum</color> <color='#CCCC00'>Warning</color>] " + message);
                        break;
                    case LogLevel.Error:
                        if (settingsLevel <= 4)
                            Log.Error("[<color='#CB78E3'>Amor Tentaculum</color> <color='#CC0000'>Error</color>] " + message);
                        break;
                    default:
                        break;
                }
            }
        }
    }
}

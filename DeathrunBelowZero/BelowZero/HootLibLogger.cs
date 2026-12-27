namespace HootLib
{
    // Hootils uses Subnautica's parameterless Logger in its exception path.
    internal sealed class Logger
    {
        // This namespace also takes precedence over HootLogger's Logger alias.
        public static BepInEx.Logging.ManualLogSource CreateLogSource(string name) =>
            BepInEx.Logging.Logger.CreateLogSource(name);

        public void LogException(System.Exception exception) => UnityEngine.Debug.LogException(exception);
    }
}

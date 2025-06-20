using System;

namespace Engine
{
    /// <summary>
    /// GUI Manager for dynamic control of GUI rendering
    /// Replaces compile-time #if NOGUI preprocessor directives with runtime control
    /// </summary>
    public static class GUIManager
    {
        /// <summary>
        /// Gets or sets whether the application is running in No-GUI mode
        /// When true, all GUI rendering operations are disabled
        /// </summary>
        public static bool IsNoGUIMode = false;
    }
}

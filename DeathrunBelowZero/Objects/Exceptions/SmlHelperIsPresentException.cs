using System;

namespace DeathrunBelowZero.Objects.Exceptions
{
    /// <summary>
    /// Thrown if the user tries to load this mod while SMLHelper is installed.
    /// </summary>
    public class SmlHelperIsPresentException : Exception
    {
    }
}

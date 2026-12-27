using System;

namespace DeathrunBelowZero.Objects.Exceptions
{
    public class DeathrunException : Exception
    {
        public DeathrunException(){}
        public DeathrunException(string message) : base(message){}
    }
}

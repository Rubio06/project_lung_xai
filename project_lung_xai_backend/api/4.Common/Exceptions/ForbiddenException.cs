namespace _4.Common.Exceptions
{
    /// <summary>El usuario puede ver la pantalla, pero su rol no permite esta accion (HTTP 403).</summary>
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message) { }
    }
}

namespace _4.Common.Exceptions
{
    /// <summary>El dato ya existe, por ejemplo username o email repetido (HTTP 409).</summary>
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }
    }
}

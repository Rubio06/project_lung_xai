namespace _4.Common.Exceptions
{
    /// <summary>Regla de negocio o validacion incumplida (HTTP 400).</summary>
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }
}

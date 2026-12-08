namespace _4.Common.Exceptions
{
    /// <summary>La cuenta esta bloqueada temporalmente por intentos fallidos (HTTP 423).</summary>
    public class AccountLockedException : Exception
    {
        public int MinutesLeft { get; }

        public AccountLockedException(int minutesLeft)
            : base($"Cuenta bloqueada por demasiados intentos fallidos. Inténtalo de nuevo en {minutesLeft} {(minutesLeft == 1 ? "minuto" : "minutos")} o contacta al administrador.")
        {
            MinutesLeft = minutesLeft;
        }
    }
}

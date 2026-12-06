namespace _1.PresentationLayer.DTOs
{
    public class AuthDto
    {
        public string? username { get; set; }
        public string? password { get; set; }
    }

    public class RecoverPasswordDto
    {
        public string? email { get; set; }
    }

    public class ResetPasswordDto
    {
        public string? token { get; set; }
        public string? newPassword { get; set; }
    }
}
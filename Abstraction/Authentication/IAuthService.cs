using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using munpath.DTOs.Auth;
using MunPath.DTOs.Auth;
using MunPathProject.DTOs.Auth;

namespace MunPath.Services.Auth
{
    public interface IAuthService
    {
        Task<SignUpResponseDto> RegisterAsync(SignUpRequestDto request);

        Task<bool> VerifyEmailAsync(VerifyEmailRequestDto request);

        Task<AuthResponseDto> LoginAsync(LoginRequestDto requestDto);

        Task<bool> ForgotPasswordAsync(ForgotPasswordRequestDto request, string resetUrl);

        Task<bool> ResetPasswordAsync(ResetPasswordRequestDto request);

     

        
    }
}
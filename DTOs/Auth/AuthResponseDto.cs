using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MunPath.DTOs.Auth;

namespace MunPathProject.DTOs.Auth
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public UserResponseDto User { get; set; } = new ();
     
    }
}
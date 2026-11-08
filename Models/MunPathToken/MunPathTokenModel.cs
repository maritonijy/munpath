using System;

namespace munpath.Models
{
    public class MunPathToken
    {
        public int Id { get; set; }
        public string TokenHash { get; set; }
        public DateTimeOffset Expiration { get; set; }
        public bool IsUsed { get; set; }
        public int UserId { get; set; } 

        public MunPathToken(string tokenHash, DateTimeOffset expiration, int userId)
        {
            TokenHash = tokenHash;
            Expiration = expiration;
            UserId = userId;
        }

        public bool IsExpired => DateTimeOffset.UtcNow >= Expiration;

        public bool IsValid => !IsUsed && !IsExpired;
    }
}
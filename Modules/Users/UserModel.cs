using System.ComponentModel.DataAnnotations;
using ApiEscala.Database;
using ApiEscala.Modules.Member;
using ApiEscala.Utils;

namespace ApiEscala.Modules.Users
{
    public class UserModel : BaseModel
    {
        [Required]
        [Unique]
        public required string Name { get; set; }

        [Required]
        [Unique]
        public required string UserName { get; set; }

        [Required]
        [MinLength(8)]
        public required string Password { get; set; }

        [Required]
        [MaxLength(10)]
        public string Role { get; set; } = "member";

        /// <summary>Membro escalável vinculado a este login (quando houver).</summary>
        public Guid? MemberId { get; set; }
        public MemberModel? Member { get; set; }
    }
}

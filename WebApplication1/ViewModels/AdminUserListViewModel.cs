using WebApplication1.Models;

namespace WebApplication1.ViewModels
{
    public class AdminUserListViewModel
    {
        public List<UserInfo> Users { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string? FilterRole { get; set; }
        public string? FilterStatus { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalUsers { get; set; }
    }

    public class UserInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? NomeCompleto { get; set; }
        public string Role { get; set; } = string.Empty;
        public string EstadoConta { get; set; } = string.Empty;
        public DateTime? DataRegisto { get; set; }
        public DateTime? UltimoLogin { get; set; }
        public int? OldAuthId { get; set; }
        public int TotalAnuncios { get; set; }
        public int TotalPropostas { get; set; }
    }
}


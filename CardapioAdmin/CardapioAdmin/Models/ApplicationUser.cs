using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CardapioAdmin.Models;

public class ApplicationUser : IdentityUser<int>
{
    [Required]
    [StringLength(120)]
    public string Nome { get; set; } = string.Empty;

    public int LojaId { get; set; }

    public Loja Loja { get; set; } = null!;
}

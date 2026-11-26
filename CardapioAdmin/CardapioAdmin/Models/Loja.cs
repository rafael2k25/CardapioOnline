using System.ComponentModel.DataAnnotations;

namespace CardapioAdmin.Models;

public class Loja
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LogoUrl { get; set; }

    public bool Ativa { get; set; } = true;

    public DateTime CriadaEmUtc { get; set; }

    public ICollection<ApplicationUser> Usuarios { get; set; } = new List<ApplicationUser>();
}

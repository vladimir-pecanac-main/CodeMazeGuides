using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Shop.Entities;

public class Product
{
    [Column("ProductId")]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string? Name { get; set; }

    public int? Stock { get; set; }

    public bool IsActive { get; set; }
}

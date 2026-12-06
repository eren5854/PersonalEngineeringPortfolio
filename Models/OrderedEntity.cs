using System.ComponentModel.DataAnnotations;

namespace PersonalEngineeringPortfolio.Models;

public abstract class OrderedEntity : Entity
{
    [Range(0, 9999)]
    [Display(Name = "Sıra")]
    public int DisplayOrder { get; set; }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace CorporateWebsite.Models.Model
{
    [Table("Hakkimizda")]
    public class Hakkimizda
    {
        [Key]
        public int HakkimizdaId { get; set; }

        [Required(ErrorMessage = "Hakkımızda metni zorunludur")]
        [DisplayName("Hakkımızda Açıklama")]
        public string Aciklama { get; set; }

 
    }
}
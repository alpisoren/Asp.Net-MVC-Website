using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace CorporateWebsite.Models.Model
{
    [Table("Kimlik")]
    public class Kimlik
    {
        // Veritabanındaki kolon adı tarihsel olarak "Kimlikd"; şemayı değiştirmeden C# tarafında düzeltildi.
        [Key]
        [Column("Kimlikd")]
        public int KimlikId { get; set; }

        [DisplayName("Site Başlık")]
        [Required, StringLength(100, ErrorMessage = "100 Karakter olmalıdır")]
        public string Title { get; set; }

        [DisplayName("Anahtar Kelimeler")]
        [Required, StringLength(200, ErrorMessage = "200 Karakter olmalıdır")]
        public string Keywords { get; set; }


        [DisplayName("Site Açıklama")]
        [Required, StringLength(300, ErrorMessage = "300 Karakter olmalıdır")]
        public string Description { get; set; }


        [DisplayName("Site Logo")]
        public string LogoUrl { get; set; }


        [DisplayName("Site Ünvan")]
        public string Unvan { get; set; }

        /// <summary>Hazır site temasının kodu (Helper.SiteTemalari). Boşsa varsayılan tema kullanılır.</summary>
        [DisplayName("Site Teması")]
        [StringLength(30)]
        public string SiteTemasi { get; set; }

    }
}
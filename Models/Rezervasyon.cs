using System.ComponentModel.DataAnnotations;

namespace ChatBotProject.Models
{
    public class Rezervasyon
    {
        public int Id { get; set; }

        [Required]
        public string AdSoyad { get; set; } = string.Empty;

        [Required]
        public string Telefon { get; set; } = string.Empty;

        [Required]
        public string Eposta { get; set; } = string.Empty;

        [Required]
        public DateTime TarihSaat { get; set; }

        [Required]
        public int KisiSayisi { get; set; }
    }
}
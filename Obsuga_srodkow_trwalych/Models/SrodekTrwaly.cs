using System;

namespace SrodkiTrwaleApp.Models
{
    
    public class SrodekTrwaly
    {
        public int SrodekTrwalyID { get; set; }
        public string NrInwentarzowy { get; set; }
        public string Nazwa { get; set; }
        public string Kategoria { get; set; }
        public string Status { get; set; }
        public DateTime DataZakupu { get; set; }
        public decimal Wartosc { get; set; }
    }
}
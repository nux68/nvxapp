namespace nvxapp.server.data.Entities.Public
{
    /*
     Domande alla chat AI fatte da un'azienda in un mese (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2): una riga per azienda e mese.
     Il contatore si incrementa con una sola istruzione atomica solo se il limite del piano non e' raggiunto.
     Sparisce con l'azienda.
    */
    public class AiConsumoMensile : BaseEntity
    {
        public int IdCompany { get; set; }

        public int Anno { get; set; }

        public int Mese { get; set; }

        public int Domande { get; set; }
    }
}

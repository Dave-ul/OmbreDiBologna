namespace OmbreDiBologna
{
    /// <summary>
    /// Il menu principale: Continua si può scegliere solo se il salvataggio si legge, e una nuova partita sopra un salvataggio
    /// chiede prima conferma dentro la pagina.
    /// </summary>
    public sealed class StatoMenu
    {
        public bool ContinuaAttiva { get; private set; }
        public bool ChiedeConferma { get; private set; }

        /// <summary>Dice se il salvataggio si è letto (Ok o Migrato): solo allora Continua si accende.</summary>
        public void Aggiorna(bool salvataggioValido) => ContinuaAttiva = salvataggioValido;

        /// <summary>Vero se si può partire subito; con un salvataggio da parte si chiede prima conferma.</summary>
        public bool NuovaPartita(bool salvataggioPresente)
        {
            if (!salvataggioPresente)
            {
                ChiedeConferma = false;
                return true;
            }
            ChiedeConferma = true;
            return false;
        }

        /// <summary>Risponde alla domanda: vero se si parte (e la domanda si chiude).</summary>
        public bool Conferma()
        {
            if (!ChiedeConferma) return false;
            ChiedeConferma = false;
            return true;
        }

        public void Annulla() => ChiedeConferma = false;
    }
}

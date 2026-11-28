namespace OmbreDiBologna
{
    /// <summary>I soldi di Lucio, in soldi bolognesi.</summary>
    public sealed class Borsa
    {
        public Borsa(int soldi) => Soldi = soldi < 0 ? 0 : soldi;

        public int Soldi { get; private set; }

        /// <summary>Toglie i soldi se ci sono; una spesa negativa non vale.</summary>
        public bool Spendi(int soldi)
        {
            if (soldi < 0 || soldi > Soldi) return false;
            Soldi -= soldi;
            return true;
        }

        public void Aggiungi(int soldi)
        {
            if (soldi > 0) Soldi += soldi;
        }
    }
}
